using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MarsDiner
{
    /// <summary>
    /// 主流程：主選單（新遊戲／讀檔）→ 早上農場（自動存檔；補給站在殖民地裡）→ 白天探勘 → 探勘結算 → 備菜 → 晚上餐館 → 營業結算 → 回家睡覺 → 下一個火星日。
    /// 場景裡只需要一個掛著 GameManager 的物件；鏡頭、燈光、後處理、UI 都由程式建立。
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    // 靜態資料都是唯讀或在標題畫面手動重設，不需要 Unity 6.5+ 的自動清除
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        /// <summary>正在遊戲中（不是主選單）。</summary>
        public static bool InGame;
        /// <summary>暫停選單開著：各階段的 Update 會直接 return。</summary>
        public static bool Paused;
        /// <summary>遊戲操作要被擋住：暫停、對話中，或對話剛關掉的那一幀。</summary>
        public static bool Blocked { get { return Paused || DialogueBox.Active || DialogueBox.ClosedFrame == Time.frameCount || Dialog.OpenCount > 0; } }
        Bloom bloom;

        public Camera Cam;
        public Light Sun;
        GameObject current;

        void Awake()
        {
            I = this;
            InGame = false;
            Paused = false;
            Time.timeScale = 1f;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Cam = camGo.AddComponent<Camera>();
            Cam.fieldOfView = 35f;
            Cam.nearClipPlane = 0.3f;
            Cam.farClipPlane = 200f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = GameState.Hex("#0b0d14");
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var sunGo = new GameObject("Sun");
            Sun = sunGo.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.color = GameState.Hex("#ffd9b8");
            Sun.intensity = 1.2f;
            sunGo.transform.rotation = Quaternion.Euler(38f, -28f, 0f);

            // 後處理：Bloom 讓霓虹、雷射、發光微生物發光
            var volGo = new GameObject("PostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.65f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.Override(12f);
            ca.contrast.Override(8f);
            vol.profile = profile;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        void Start()
        {
            Settings.Load();
            Keys.Load();
            gameObject.AddComponent<Pad>();
            Settings.Apply(false);
            gameObject.AddComponent<PauseMenu>();
            gameObject.AddComponent<QuestTracker>();
            gameObject.AddComponent<DialogueBox>();
            ShowTitle();
        }

        void Update()
        {
            if (!InGame || Paused) return;
            GameState.PlayTime += Time.unscaledDeltaTime;
            if (current != null) PlayLog.Tick(current.name, Time.unscaledDeltaTime); // v0.68 遊玩計時
        }

        public void SetBloom(bool on)
        {
            if (bloom != null) bloom.active = on;
        }

        T Switch<T>(string name) where T : Component
        {
            if (current != null) Destroy(current);
            current = new GameObject(name);
            // v0.39 背景音樂：每個畫面一首
            switch (name)
            {
                case "Title": Sfx.Music("title"); break;
                case "World": Sfx.Music("farm"); break;
                case "Village": Sfx.Music("village"); break;
                case "Dive": Sfx.Music("dive"); break;
                case "Prep": case "Night": Sfx.Music("night"); break;
            }
            return current.AddComponent<T>();
        }

        /// <summary>設定環境光（探勘時隨深度變暗）。</summary>
        public void SetAmbient(Color c)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = c;
        }

        public void ShowTitle()
        {
            InGame = false;
            Paused = false;
            Time.timeScale = 1f;
            GameState.Reset();
            QuestTracker.Show = false;
            var d = Switch<DivePhase>("Title");
            d.Demo = true;
            var menu = current.AddComponent<MainMenu>();
            menu.NewGame = slot =>
            {
                GameState.Reset();
                GameState.Slot = slot;
                InGame = true;
                StartFarm();
            };
            menu.LoadGame = slot =>
            {
                if (!SaveSystem.Load(slot)) return;
                InGame = true;
                StartFarm();
            };
        }

        /// <summary>每天早上先到農場（種田），再出發探勘。一天開始時自動存檔。</summary>
        void StartFarm()
        {
            Kitchen.EnsureInit();
            Village.Evening = Village.GoEvening = Village.Inside = false; // v0.67
            Story.Migrate(); // v0.64：第 1～4 章插入 Boss 任務，舊存檔換算任務位置
            if (GameState.Flag("trend") == 0) Kitchen.RollTrend();
            // v0.37 介紹：先記下來再存檔，玩家同一天離開遊戲也不會再播一次
            Goals.Morning(); // v0.38：週評鑑結算＋今天的 3 個目標
            Calendar.Morning(); // v0.44：節慶禮物
            Skills.Migrate();   // v0.58：舊存檔的專精換成徽章
            Elevator.Migrate(); // v0.61：舊存檔的固定中繼站換成信標
            var wx = Weather.Today; // v0.51：先抽好今天的天氣（可能順便颳起沙塵暴事件）
            Aftermath.Morning(); // v0.71 下雨天不用澆水
            if (GameState.Flag("growth_v40") == 0) { GameState.Flags["growth_v40"] = 1; GameState.Flags["stage_seen"] = Goals.Stage; } // 舊存檔不補播升階演出
            if (GameState.Flag("tip_v38") == 0 && GameState.Day >= 2 && GameState.Flag("opening") > 0) { GameState.Flags["tip_v38"] = 1; Goals.PendingTip = true; }
            if (GameState.Flag("tip_v41") == 0 && GameState.Day >= 4 && GameState.Flag("opening") > 0) { GameState.Flags["tip_v41"] = 1; Bestiary.PendingTip = true; }
            if ((GameState.Has("diner") || Colony.Legacy) && GameState.Flag("tip_v37") == 0 && GameState.Day >= 3 && GameState.Flag("opening") > 0)
            {
                GameState.Flags["tip_v37"] = 1;
                Kitchen.PendingTip = true;
            }
            SaveSystem.Save(GameState.Slot);
            var f = Switch<WorldPhase>("World");
            f.Finished = StartDive;
            QuestTracker.Show = true;
            // 新遊戲的第一天早上播開場；之後的劇情都要走去找 NPC 說話
            if (GameState.Flag("opening") == 0) Story.RunPending(() => SaveSystem.Save(GameState.Slot));
        }

        /// <summary>測試用：重新開始今天早上（不存檔外的東西都不變）。</summary>
        public void DebugRestartMorning() { if (InGame) StartFarm(); }
        public void DebugStartDive() { if (InGame) StartDive(); }
        /// <summary>測試用：直接從石門走進村子（傍晚版）。</summary>
        public void DebugVillage()
        {
            if (!InGame) return;
            Village.GoEvening = true;
            OnDiveFinished(new Dictionary<string, int>(), false, 104);
        }

        void StartDive()
        {
            var d = Switch<DivePhase>("Dive");
            d.Finished = OnDiveFinished;
            QuestTracker.Show = true;
        }

        void OnDiveFinished(Dictionary<string, int> bag, bool blackout, int depth)
        {
            QuestTracker.Show = false;
            Story.MaxStat("maxdepth", depth);
            Story.MaxStat("depth_" + DiveSite.Current.Id, depth); // v0.63 各潛點的最深紀錄
            string siteName = DiveSite.Main ? null : DiveSite.Current.Name;
            DiveSite.Current = null;
            foreach (var kv in bag) Story.AddStat("got_" + kv.Key, kv.Value);
            // v0.38 每日目標用的統計
            GameState.Flags["today_depth"] = Mathf.Max(GameState.Flag("today_depth"), depth);
            Story.AddStat("ore", bag.Where(kv => GameState.IsMineral(kv.Key)).Sum(kv => kv.Value));
            Story.Tick();
            var lines = new List<string>();
            // v0.61：氧氣耗盡 → 救援費（看深度）＋隔天早上體力 -30，背包的東西保留
            if (blackout)
            {
                if (GameState.Grace)
                    lines.Add("<color=#ffd24a>氧氣耗盡！救援無人機把你拖回基地。新手保護期（前 " + GameState.GraceDays + " 天）免費救援；之後要付救援費，隔天也會比較累，記得提早回氣閘。</color>");
                else
                {
                    int fee = Mathf.Min(GameState.Money, 40 + depth * 2);
                    GameState.Money -= fee;
                    GameState.Flags["rescued_day"] = GameState.Day;
                    lines.Add("<color=#ff6a5a>【警告】氧氣耗盡！救援無人機把你拖回基地。救援費 $" + fee + "，明天早上體力 -30。背包的東西都保留。</color>");
                }
            }
            lines.Add((siteName != null ? "潛點：" + Ui.C(siteName) + "　" : "") + "最深到達：地下 " + Ui.Y(depth + "") + " 公尺");
            var food = new Dictionary<string, int>();
            var minerals = new Dictionary<string, int>();
            foreach (var kv in bag)
            {
                if (GameState.IsMineral(kv.Key))
                {
                    minerals[kv.Key] = kv.Value;
                    GameState.Minerals[kv.Key] += kv.Value;
                }
                else
                {
                    food[kv.Key] = kv.Value;
                    GameState.Storage[kv.Key] += kv.Value;
                }
            }
            lines.Add("帶回食材：" + GameState.ItemsText(food));
            if (Kitchen.DivePrime > 0)
            {
                Kitchen.AddPrime("meat", Kitchen.DivePrime);
                lines.Add(Ui.Y("活捉的極品甲殼肉 ★×" + Kitchen.DivePrime) + "（做成料理售價 ×1.5）");
                Kitchen.DivePrime = 0;
            }
            lines.Add("帶回礦物：" + GameState.ItemsText(minerals) + (minerals.Count == 0 ? "" : "（存進礦物倉庫，可以蓋建築或" + (GameState.Has("supply") || Colony.Legacy ? "到殖民地的補給站出售）" : "在建地選單左邊賣掉）")));
            // 殖民地建築的每日產出
            foreach (var l in Automation.DailyProduce()) lines.Add(Ui.C(l));
            var gmsg = Goals.Check();
            if (gmsg != null) lines.Add(Ui.Y("■ " + gmsg));
            if (Goals.GoalCount > 0 && GameState.Flag("tip_v38") > 0) lines.Add(Goals.DailyLines(true) + "　殖民地 " + Ui.Y("Lv." + Goals.Level));
            // v0.67：從石門離開 → 先去晶語族村落逛逛，再看結算
            if (Village.GoEvening)
            {
                Village.GoEvening = false;
                Village.Evening = true;
                var w = Switch<WorldPhase>("Village");
                w.Finished = () => { Village.Evening = false; QuestTracker.Show = false; ShowDiveResult(lines); };
                QuestTracker.Show = true;
                return;
            }
            ShowDiveResult(lines);
        }

        void ShowDiveResult(List<string> lines)
        {
            lines.Add("");
            lines.Add("冷藏庫：" + GameState.ItemsText(GameState.Storage)); // 村子裡可能換過東西，最後才寫
            lines.Add("礦物倉庫：" + GameState.ItemsText(GameState.Minerals));
            var s = Switch<InfoScreen>("DiveResult");
            if (!GameState.Has("diner"))
            {
                // v0.36 開墾：餐館還沒蓋好，晚上沒地方營業，直接回著陸艙休息
                lines.Add("");
                lines.Add("<color=#ffd24a>殖民地還沒有餐館。到殖民地中間的鷹架建地按 E，用鐵礦把餐館蓋起來吧！</color>");
                s.Setup("第 " + GameState.Day + " 個火星日｜探勘結束", string.Join("\n", lines.ToArray()), "回著陸艙休息", "canyon_wild", NextDay);
                return;
            }
            s.Setup("第 " + GameState.Day + " 個火星日｜探勘結束", string.Join("\n", lines.ToArray()), "回餐館準備今晚的菜單", "canyon_bg", ShowPrep);
        }

        void ShowPrep()
        {
            var p = Switch<PrepScreen>("Prep");
            p.Confirmed = plan =>
            {
                var n = Switch<NightPhase>("Night");
                n.Setup(plan, OnNightFinished);
                QuestTracker.Show = true;
            };
        }

        void OnNightFinished(int income, int tips, int served, int lost, bool refunded)
        {
            QuestTracker.Show = false;
            Story.MaxStat("best_night", income);
            Story.RecordNight(income, served, lost, NightPhase.LastSweet); // v0.63 特別夜
            if (!Story.AllDone && Story.State == 1 && Story.Current.Key == "menu_kinds") Story.MaxStat("menu_kinds", NightPhase.LastKinds); // v0.69
            Goals.NoteIncome(income); // v0.77
            Story.AddStat("income", income);
            Goals.AddXp(served / 3);
            Skills.AddXp("manage", income / 25); // v0.45 經營經驗
            if (Skills.NightRepBonus > 0) GameState.Reputation += Skills.NightRepBonus; // 經營徽章「名店」
            Story.Tick();
            var lines = new List<string>();
            lines.Add("服務客人：" + Ui.Y(served + "") + " 位　　等太久生氣離開：" + lost + " 位");
            lines.Add(NightPhase.LastFree ? "今晚營收：" + Ui.Y("$0") + "（請客 " + served + " 份）" : "今晚營收：" + Ui.Y("$" + income) + "（其中小費 $" + tips + "）");
            lines.Add("餐館評價：" + Ui.Y(GameState.StarText) + "　聲望 " + GameState.Reputation +
                      (GameState.NextStarAt > 0 ? "（" + GameState.NextStarName + "：" + GameState.NextStarAt + "）" : "（最高評價！）"));
            int wages = GameState.Wages;
            if (wages > 0)
            {
                GameState.Money = Mathf.Max(0, GameState.Money - wages);
                lines.Add("員工薪水：<color=#ff7a6a>-$" + wages + "</color>");
            }
            if (served > 0) lines.Add("火候：完美 " + Ui.Y(NightPhase.LastPerfect + " 次") + (NightPhase.LastRun >= 2 ? "（最長連續 " + NightPhase.LastRun + "）" : "") + (NightPhase.LastBurnt > 0 ? "　焦掉 " + NightPhase.LastBurnt + " 次" : "")); // v0.81
            if (refunded) lines.Add("沒煮完的份量，食材已退回冷藏庫。");
            lines.AddRange(EventActions.NightReport(served, lost, NightPhase.LastKinds, NightPhase.LastTourOk)); // v0.69 事件結算
            var gmsg = Goals.Check();
            if (gmsg != null) lines.Add(Ui.Y("■ " + gmsg));
            if (Goals.GoalCount > 0 && GameState.Flag("tip_v38") > 0) lines.Add(Goals.DailyLines(true) + "　殖民地 " + Ui.Y("Lv." + Goals.Level));
            lines.Add("");
            lines.Add("目前資金：" + Ui.Y("$" + GameState.Money));
            var s = Switch<InfoScreen>("NightResult");
            lines.Add("<size=16><color=#8a93a8>" + (GameState.Has("supply") || Colony.Legacy
                ? "升級裝備、蓋建築、雇員工、研發料理：明天早上到殖民地的「補給站」。"
                : "蓋建築：明天早上到殖民地的鷹架建地按 E。蓋好「補給站」之後就能升級裝備、雇員工。") + "</color></size>");
            s.Setup("第 " + GameState.Day + " 個火星日｜打烊", string.Join("\n", lines.ToArray()), "回家睡覺", "diner_bg", NextDay);
        }

        void NextDay()
        {
            PlayLog.EndDay();           // v0.68
            Ranch.AdvanceDay();         // v0.48：牧場產出（要在換日之前，才知道今天有沒有摸摸）
            GameState.Day += 1;
            GameState.AdvanceFarmDay(); // 過夜：有澆水的作物長大
            GameState.Energy += Furniture.EnergyBonus + Village.EnergyBonus; // v0.52：家具舒適度、v0.67 水之符文
            if (GameState.Flag("rescued_day") == GameState.Day - 1) GameState.Energy = Mathf.Max(20, GameState.Energy - 30); // v0.61 昨天被救援
            GameState.MorningGather();  // 採集員帶回食材
            Automation.Morning();       // v0.50：無人機、收成機器人
            DailyEvents.Roll();         // 抽今天的隨機事件
            Kitchen.AdvanceDay();       // v0.37：加工機過一天
            Kitchen.RollTrend();        // v0.37：今晚熱門菜
            Story.Tick();
            StartFarm();
        }
    }
}
