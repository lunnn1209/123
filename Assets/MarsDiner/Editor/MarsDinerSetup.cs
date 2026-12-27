using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsDiner.EditorTools
{
    /// <summary>像素圖匯入設定：點取樣、不壓縮、不產生 mipmap，維持像素銳利。</summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("MarsDiner/Resources/World/")) { WorldBuilder.ApplySpriteSettings((TextureImporter)assetImporter, p); return; }
            if (!p.Contains("MarsDiner/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.sRGBTexture = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }

    /// <summary>
    /// 第一次匯入時自動：建立 URP 材質（讓打包時一定包含 URP 著色器）、建立遊戲場景並打開。
    /// 也可以從選單「Mars Diner」手動執行。
    /// </summary>
    [InitializeOnLoad]
    public static class MarsDinerSetup
    {
        const string Root = "Assets/MarsDiner";
        const string ScenePath = Root + "/Scenes/MarsDiner.unity";
        const string MatDir = Root + "/Resources/Materials";

        static MarsDinerSetup()
        {
            // 遊戲狀態全靠程式在 Start 時建立，Play 中途重新編譯會把清單清空、狂噴錯誤。
            // 改成「等停止 Play 才重新編譯」（Preferences > General > Script Changes While Playing）。
            // 0 = Recompile And Continue Playing, 1 = Recompile After Finished Playing
            if (EditorPrefs.GetInt("ScriptCompilationDuringPlay", 0) == 0)
                EditorPrefs.SetInt("ScriptCompilationDuringPlay", 1);
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (SessionState.GetBool("MarsDinerSetupDone", false)) return;
            SessionState.SetBool("MarsDinerSetupDone", true);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureMaterials();
            if (!File.Exists(WorldBuilder.PrefabPath))
            {
                // 第一次：產生預設的開放世界地圖（之後在編輯器裡改這個 Prefab 就好）
                WorldBuilder.BuildAll(false);
            }
            if (!File.Exists(ScenePath))
            {
                CreateScene();
                Debug.Log("[MarsDiner] 已建立並打開遊戲場景 " + ScenePath + "，按 Play 開始。");
            }
        }

        // ---------------------------------------------------------------- 除錯（只在 Play 中有用）
        [MenuItem("Mars Diner/Debug/Complete Current Quest", false, 100)]
        static void DebugQuest()
        {
            MarsDiner.Story.DebugCompleteCurrent(); // 之後去找委託人（頭上有「!」）回報
        }

        [MenuItem("Mars Diner/Debug/Add Money and Minerals", false, 101)]
        static void DebugRich()
        {
            MarsDiner.GameState.Money += 2000;
            foreach (var id in MarsDiner.GameState.MineralIds) MarsDiner.GameState.Minerals[id] += 10;
            foreach (var id in MarsDiner.GameState.FoodIds) MarsDiner.GameState.Storage[id] += 10;
        }

        [MenuItem("Mars Diner/Debug/Jump to Final Quest", false, 102)]
        static void DebugFinal()
        {
            MarsDiner.Story.DebugJumpToFinal(); // 之後去找莉亞指揮官
        }

        [MenuItem("Mars Diner/Debug/Next Random Event", false, 103)]
        static void DebugEvent()
        {
            // 換成下一個隨機事件，並重新開始今天早上（測試用）
            var cur = MarsDiner.DailyEvents.Today;
            int i = cur == null ? 0 : System.Array.IndexOf(MarsDiner.DailyEvents.All, cur) + 1;
            MarsDiner.DailyEvents.Force(i >= MarsDiner.DailyEvents.All.Length ? -1 : i);
            MarsDiner.GameState.Flags["event_seen"] = 0;
            MarsDiner.GameManager.I.DebugRestartMorning();
            var now = MarsDiner.DailyEvents.Today;
            Debug.Log("[MarsDiner] 今日事件：" + (now != null ? now.Name : "（無）"));
        }

        [MenuItem("Mars Diner/Debug/Skip 7 Days", false, 104)]
        static void DebugSkipWeek()
        {
            // 直接往後跳 7 天（季節、每週訂單、新手保護期都會跟著變），重新開始早上
            MarsDiner.GameState.Day += 7;
            MarsDiner.GameManager.I.DebugRestartMorning();
            Debug.Log("[MarsDiner] 跳到第 " + MarsDiner.GameState.Day + " 天");
        }

        [MenuItem("Mars Diner/Debug/Add 150 Colony XP (Replay Morning)", false, 105)]
        static void DebugColonyXp()
        {
            // 殖民地經驗 +150，然後重新開始早上（會播殖民地升階演出）
            MarsDiner.Goals.AddXp(150);
            MarsDiner.GameManager.I.DebugRestartMorning();
            Debug.Log("[MarsDiner] 殖民地 Lv." + MarsDiner.Goals.Level + "（" + MarsDiner.Goals.ColonyName + "）");
        }

        [MenuItem("Mars Diner/Debug/Add 100 Reputation", false, 105)]
        static void DebugRep()
        {
            MarsDiner.GameState.Reputation += 100;
            Debug.Log("[MarsDiner] 聲望 " + MarsDiner.GameState.Reputation + "（" + MarsDiner.GameState.StarText + "）");
        }

        [MenuItem("Mars Diner/Debug/Start Dive Now", false, 106)]
        static void DebugDive()
        {
            var site = MarsDiner.DiveSite.Get(MarsDiner.DiveSite.QuestSite() ?? ""); // 有任務潛點就直接去那裡
            if (site != null) MarsDiner.DiveSite.Current = site;
            MarsDiner.GameManager.I.DebugStartDive();
        }

        [MenuItem("Mars Diner/Debug/Warp to Guardian Boss", false, 107)]
        static void DebugBoss()
        {
            // 下潛中：瞬移到深淵守護巨獸旁邊（測試 Boss 血條與擊倒任務）
            if (MarsDiner.DivePhase.Current == null) { Debug.Log("[MarsDiner] 先進入下潛再用這個。"); return; }
            MarsDiner.DivePhase.Current.DebugWarpToBoss();
        }

        [MenuItem("Mars Diner/Debug/Warp To Next Landform", false, 107)]
        static void DebugLand()
        {
            // 下潛中：輪流跳到山頂、山洞、山谷、石橋（v0.82）
            if (MarsDiner.DivePhase.Current == null) { Debug.Log("[MarsDiner] 先進入下潛再用這個。"); return; }
            MarsDiner.DivePhase.Current.DebugWarpLand();
        }

        [MenuItem("Mars Diner/Debug/Spawn Crawler Nearby", false, 108)]
        static void DebugCrawler()
        {
            // 下潛中：在主角附近放一隻甲殼蟲（測試電擊網活捉）
            if (MarsDiner.DivePhase.Current == null) { Debug.Log("[MarsDiner] 先進入下潛再用這個。"); return; }
            MarsDiner.DivePhase.Current.DebugSpawnCrawler();
        }

        [MenuItem("Mars Diner/Debug/Add 2 Hearts To Everyone", false, 110)]
        static void DebugHearts()
        {
            // v0.43：測試心事件
            foreach (var d in MarsDiner.TownsfolkData.All) MarsDiner.TownsfolkData.AddHearts(d.Id, 2);
            Debug.Log("[MarsDiner] 每位居民好感 +2");
        }

        [MenuItem("Mars Diner/Debug/Unlock Ancient Field (Replay Morning)", false, 112)]
        static void DebugField()
        {
            MarsDiner.GameState.Flags["ancient_field"] = 1;
            MarsDiner.GameManager.I.DebugRestartMorning();
        }

        [MenuItem("Mars Diner/Debug/Jump To Next Festival (Replay Morning)", false, 113)]
        static void DebugFestival()
        {
            // v0.44：跳到下一個節慶的早上
            for (int i = 1; i <= 56; i++)
            {
                MarsDiner.GameState.Day += 1;
                if (MarsDiner.Calendar.Today != null) break;
            }
            MarsDiner.GameManager.I.DebugRestartMorning();
        }

        [MenuItem("Mars Diner/Debug/Fill Ranch (Replay Morning)", false, 115)]
        static void DebugRanch()
        {
            // v0.48：蓋好牧場、每種動物各一隻、各有一天份的產品
            MarsDiner.GameState.Built.Add("ranch");
            foreach (var a in MarsDiner.Ranch.Animals)
            {
                MarsDiner.GameState.Flags["rn_" + a.Species] = 1;
                MarsDiner.GameState.Flags["rh_" + a.Species] = 5;
                MarsDiner.GameState.Flags["rk_" + a.Species] = 1;
            }
            MarsDiner.GameManager.I.DebugRestartMorning();
        }

        [MenuItem("Mars Diner/Debug/Warp To Ranch", false, 116)]
        static void DebugWarpRanch()
        {
            var w = Object.FindAnyObjectByType<MarsDiner.WorldPhase>();
            if (w != null) w.DebugWarpTo<MarsDiner.RanchPen>();
        }

        [MenuItem("Mars Diner/Debug/Give 4 Relay Beacons", false, 117)]
        static void DebugElevator()
        {
            MarsDiner.Elevator.Items += 4; // v0.61：改成給 4 個中繼信標
        }

        [MenuItem("Mars Diner/Debug/Build Automation (Replay Morning)", false, 118)]
        static void DebugAutomation()
        {
            foreach (var id in new[] { "harvestbot", "drone", "servebot" }) MarsDiner.GameState.Built.Add(id);
            MarsDiner.Automation.Morning();
            MarsDiner.GameManager.I.DebugRestartMorning();
        }

        [MenuItem("Mars Diner/Debug/Next Weather (Replay Morning)", false, 119)]
        static void DebugWeather()
        {
            int w = (MarsDiner.Weather.Today + 1) % (MarsDiner.Endings.World == MarsDiner.Endings.Rain ? 4 : 3); // 「會下雨的星球」之後多一種：下雨
            MarsDiner.GameState.Flags["wx"] = w;
            MarsDiner.GameState.Flags["wx_day"] = MarsDiner.GameState.Day;
            MarsDiner.DailyEvents.Force(w == MarsDiner.Weather.Dust ? 0 : -1);
            MarsDiner.GameManager.I.DebugRestartMorning();
        }

        [MenuItem("Mars Diner/Debug/Test Fishing", false, 120)]
        static void DebugFishing()
        {
            var w = Object.FindAnyObjectByType<MarsDiner.WorldPhase>();
            if (w != null) MarsDiner.FishingGame.Open(w.transform, MarsDiner.Fishing.Fish[0], f => Debug.Log("[MarsDiner] 釣魚結果：" + (f == null ? "跑掉" : f.Name)));
        }

        [MenuItem("Mars Diner/Debug/Test Hometown Dish (Chef)", false, 121)]
        static void DebugHomeDish()
        {
            var w = Object.FindAnyObjectByType<MarsDiner.WorldPhase>();
            if (w != null) MarsDiner.GiftPanel.Open(w.transform, "chef", lines => MarsDiner.DialogueBox.Play(lines, null));
        }

        [MenuItem("Mars Diner/Debug/Add 300 XP To All Skills", false, 114)]
        static void DebugSkills()
        {
            foreach (var sk in MarsDiner.Skills.All) MarsDiner.Skills.AddXp(sk.Id, 300);
        }

        [MenuItem("Mars Diner/Debug/Preview Chapter Cards", false, 111)]
        static void DebugChapterCards()
        {
            // v0.43：預覽目前這章的結尾過場和下一章的開頭過場
            int ch = MarsDiner.Story.Chapter;
            var chef = MarsDiner.TownsfolkData.Get("chef");
            MarsDiner.TownsfolkData.Register();
            var ev = MarsDiner.TownsfolkData.HeartEvents["chef"][0];
            var lines = new System.Collections.Generic.List<MarsDiner.Line>
            {
                MarsDiner.Cinematic.HeartCard(chef, 2, ev.Title),
            };
            lines.AddRange(MarsDiner.TownsfolkData.EventLines("chef", ev.Lines));
            lines.AddRange(MarsDiner.ChapterScenes.Replay(Mathf.Min(ch + 1, 10), false));
            MarsDiner.DialogueBox.Play(lines.ToArray(), null);
        }

        [MenuItem("Mars Diner/Debug/Toggle Dive Darkness", false, 109)]
        static void DebugDark()
        {
            MarsDiner.DivePhase.DebugNoDark = !MarsDiner.DivePhase.DebugNoDark;
            Debug.Log("[MarsDiner] 地底黑幕：" + (MarsDiner.DivePhase.DebugNoDark ? "關" : "開"));
        }

        [MenuItem("Mars Diner/Debug/Show Ending Screen", false, 108)]
        static void DebugEnding()
        {
            MarsDiner.EndingScreen.Show(() => Debug.Log("[MarsDiner] 結局畫面已關閉"));
        }

        [MenuItem("Mars Diner/Debug/Jump To Next Chapter", false, 122)]
        static void DebugNextChapter() { MarsDiner.Story.DebugNextChapter(); }

        [MenuItem("Mars Diner/Debug/Activate Next Special Night Quest", false, 124)]
        static void DebugSpecialNight() { UnityEngine.Debug.Log("Special night quest: " + MarsDiner.Story.DebugNextSpecialNight()); }

        // v0.67 晶語族村落：① 從「地底的村子」開始，直接到石門前 ② 直接進村子（傍晚版）
        [MenuItem("Mars Diner/Debug/Village Quest At The Gate", false, 125)]
        static void DebugVillageQuest()
        {
            MarsDiner.Story.DebugStartQuest("c3_village");
            MarsDiner.DiveSite.Current = null;
            MarsDiner.GameManager.I.DebugStartDive();
            EditorApplication.delayCall += () => EditorApplication.delayCall += () =>
            {
                var d = MarsDiner.DivePhase.Current;
                UnityEngine.Debug.Log("Village gate: " + (d != null && d.DebugWarpToGate()));
            };
        }

        [MenuItem("Mars Diner/Debug/Enter Village Now", false, 126)]
        static void DebugVillageNow() { MarsDiner.GameManager.I.DebugVillage(); }

        [MenuItem("Mars Diner/Debug/Warp To Village Passage", false, 127)]
        static void DebugPassage() { if (MarsDiner.WorldPhase.Current != null) MarsDiner.WorldPhase.Current.DebugPlace("VillagePassage"); }

        [MenuItem("Mars Diner/Debug/Toggle Village Runes", false, 129)]
        static void DebugRunes()
        {
            int v = MarsDiner.Village.RuneCount == 3 ? 0 : 1;
            for (int i = 0; i < 3; i++) MarsDiner.GameState.Flags["rune_" + i] = v;
            UnityEngine.Debug.Log("Village runes: " + (v == 1 ? "ON" : "OFF") + "  max oxygen " + MarsDiner.GameState.MaxOxygen);
        }

        /// <summary>第 5 章「長老的託付」找齊 3 件遺物、等回報的狀態（v0.65 卡關的地方）。</summary>
        [MenuItem("Mars Diner/Debug/Elder Relic Quest Ready To Report", false, 128)]
        static void DebugElderRelics()
        {
            MarsDiner.Story.DebugStartQuest("c5_relics");
            MarsDiner.Story.AddStat("got_q_ancient", 3);
            MarsDiner.Story.Tick();
            UnityEngine.Debug.Log("Next talker: " + MarsDiner.Story.NextTalker());
        }

        /// <summary>v0.68：聲望任務進行中的狀態（右上角任務框以前會出錯的地方）。第 2 章和第 4 章的輪流。</summary>
        [MenuItem("Mars Diner/Debug/Start Reputation Quest", false, 130)]
        static void DebugRepQuest()
        {
            var q = MarsDiner.Story.Current;
            string id = q != null && q.Id == "c2_rep" ? "c4_rep" : "c2_rep";
            MarsDiner.Story.DebugStartQuest(id);
            UnityEngine.Debug.Log("Reputation quest: " + id + "  next step: " + MarsDiner.QuestGuide.NextStep());
        }

        // v0.69：第 1、2 章新任務、新隨機事件（每按一次換下一個）
        static readonly string[] NewQuests = { "c10_photo", "c1_wall", "c9_dig", "c8_names", "c10_bring", "c10_small", "c7_guard", "c6_light", "c1_vein", "c3_ear", "c5_hum", "c7_glyph", "c8_scrap", "c8_ember", "c9_wind", "c9_rain", "c10_rope", "c10_seat", "c8_fuse", "c6_wrench", "c7_chairs", "c1_dishes", "c1_crates", "c1_flower", "c1_seats", "c1_beep", "c1_sunrise", "c1_antenna", "c1_pad", "c1_core", "c1_blast", "c1_lamp", "c1_net", "c1_gear", "c1_fries", "c2_flag", "c2_leak", "c2_sample", "c2_pipe", "c2_heater", "c2_cover", "c2_deliver", "c2_brace", "c2_crate", "c2_letter", "c3_beacon", "c3_baby", "c5_song", "c3_pipes", "c3_scope", "c3_quake", "c3_trail", "c3_song", "c4_stock", "c4_memory", "c4_oven", "c4_deliver", "c4_photo", "c4_cable", "c5_hide", "c5_wave", "c5_sneak", "c5_map", "c9_lamps", "c9_slab", "c9_radio", "c9_convoy", "c9_victor", "c9_stew", "c10_voice", "c10_echo", "c10_wells", "c10_guide", "c10_soup", "c6_test", "c6_swim", "c6_seed", "c7_lamp", "c7_murals", "c7_invite", "c7_tour", "c8_clues", "c8_vent", "c8_spy", "c8_hearing", "c6_duel", "c6_berry", "c7_barter", "c6_taste", "c6_fish", "c8_shield", "c1_signal", "c1_panels", "c2_lost", "c2_race", "c2_council", "c2_rescue", "c1_blackout", "c1_menu", "c1_photo", "c1_home", "c2_garden", "c2_thirst" };
        static int newQuest = -1, newEvent = 13;
        [MenuItem("Mars Diner/Debug/Next New Quest", false, 131)]
        static void DebugNewQuest()
        {
            newQuest = (newQuest + 1) % NewQuests.Length;
            foreach (var k in new System.Collections.Generic.List<string>(MarsDiner.GameState.Flags.Keys)) if (k.StartsWith("ft_") || k.StartsWith("mural_") || k.StartsWith("prism_")) MarsDiner.GameState.Flags.Remove(k);
            MarsDiner.Story.DebugStartQuest(NewQuests[newQuest]);
            UnityEngine.Debug.Log("New quest: " + NewQuests[newQuest] + "  " + MarsDiner.QuestGuide.NextStep());
        }

        [MenuItem("Mars Diner/Debug/Next New Event (Replay Morning)", false, 132)]
        static void DebugNewEvent()
        {
            newEvent = newEvent + 1 >= MarsDiner.DailyEvents.All.Length ? 14 : newEvent + 1;
            foreach (var k in new System.Collections.Generic.List<string>(MarsDiner.GameState.Flags.Keys)) if (k.StartsWith("ev_") || k == "thief_day" || k == "evc_day") MarsDiner.GameState.Flags.Remove(k);
            MarsDiner.DailyEvents.Force(newEvent);
            MarsDiner.GameState.Flags["event_seen"] = 0;
            MarsDiner.GameManager.I.DebugRestartMorning();
            UnityEngine.Debug.Log("New event: " + MarsDiner.DailyEvents.All[newEvent].Id);
        }

        [MenuItem("Mars Diner/Debug/Warp To Next Field Spot", false, 133)]
        static void DebugWarpField()
        {
            var night = Object.FindAnyObjectByType<MarsDiner.NightPhase>();
            if (night != null) night.DebugCombo(); // 晚上：料理對決的「拿手菜」直接可以用
            else if (MarsDiner.DivePhase.Current != null) MarsDiner.DivePhase.Current.DebugWarpTask();
            else if (MarsDiner.WorldPhase.Current != null) MarsDiner.WorldPhase.Current.DebugWarpField();
        }

        // v0.71：不看劇情，直接換成下一個結局之後的世界（會下雨 → 安靜 → 火星的菜單 → 空著的位子）
        [MenuItem("Mars Diner/Debug/Next Ending World (Replay Morning)", false, 135)]
        static void DebugEndingWorld()
        {
            int next = MarsDiner.GameState.Flag("ending10") % 4 + 1;
            MarsDiner.Story.DebugFinale();
            MarsDiner.GameState.Flags["ending10_shown"] = 1;
            MarsDiner.GameState.Flags["ending10"] = next;
            Debug.Log("[MarsDiner] 結局之後的世界：" + MarsDiner.StoryData.EndingName(MarsDiner.Story.Ending));
            MarsDiner.GameManager.I.DebugRestartMorning();
        }

        // v0.71：四個結局。直接到最終晚宴，隱藏結局的條件也補齊（會動到目前這個存檔）
        [MenuItem("Mars Diner/Debug/Final Banquet (All 4 Endings)", false, 134)]
        static void DebugFinale()
        {
            MarsDiner.Story.DebugFinale();
            MarsDiner.Endings.Play(null);
        }

        static int siteCycle;
        [MenuItem("Mars Diner/Debug/Start Dive At Next Site", false, 123)]
        static void DebugSiteDive()
        {
            var all = MarsDiner.DiveSite.All;
            siteCycle = (siteCycle + 1) % all.Length;
            MarsDiner.DiveSite.Current = all[siteCycle];
            UnityEngine.Debug.Log("Dive site: " + all[siteCycle].Name);
            MarsDiner.GameManager.I.DebugStartDive();
        }

        [MenuItem("Mars Diner/Debug/Start Reputation Quest", true)]
        [MenuItem("Mars Diner/Debug/Next New Quest", true)]
        [MenuItem("Mars Diner/Debug/Final Banquet (All 4 Endings)", true)]
        [MenuItem("Mars Diner/Debug/Warp To Next Field Spot", true)]
        [MenuItem("Mars Diner/Debug/Next Ending World (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Next New Event (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Start Dive Now", true)]
        [MenuItem("Mars Diner/Debug/Warp to Guardian Boss", true)]
        [MenuItem("Mars Diner/Debug/Spawn Crawler Nearby", true)]
        [MenuItem("Mars Diner/Debug/Show Ending Screen", true)]
        [MenuItem("Mars Diner/Debug/Toggle Dive Darkness", true)]
        [MenuItem("Mars Diner/Debug/Add 2 Hearts To Everyone", true)]
        [MenuItem("Mars Diner/Debug/Preview Chapter Cards", true)]
        [MenuItem("Mars Diner/Debug/Add 300 XP To All Skills", true)]
        [MenuItem("Mars Diner/Debug/Fill Ranch (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Warp To Ranch", true)]
        [MenuItem("Mars Diner/Debug/Give 4 Relay Beacons", true)]
        [MenuItem("Mars Diner/Debug/Build Automation (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Next Weather (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Test Fishing", true)]
        [MenuItem("Mars Diner/Debug/Test Hometown Dish (Chef)", true)]
        [MenuItem("Mars Diner/Debug/Jump To Next Festival (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Unlock Ancient Field (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Skip 7 Days", true)]
        [MenuItem("Mars Diner/Debug/Add 100 Reputation", true)]
        [MenuItem("Mars Diner/Debug/Add 150 Colony XP (Replay Morning)", true)]
        [MenuItem("Mars Diner/Debug/Next Random Event", true)]
        [MenuItem("Mars Diner/Debug/Jump To Next Chapter", true)]
        [MenuItem("Mars Diner/Debug/Start Dive At Next Site", true)]
        [MenuItem("Mars Diner/Debug/Activate Next Special Night Quest", true)]
        [MenuItem("Mars Diner/Debug/Village Quest At The Gate", true)]
        [MenuItem("Mars Diner/Debug/Enter Village Now", true)]
        [MenuItem("Mars Diner/Debug/Warp To Village Passage", true)]
        [MenuItem("Mars Diner/Debug/Toggle Village Runes", true)]
        [MenuItem("Mars Diner/Debug/Elder Relic Quest Ready To Report", true)]
        [MenuItem("Mars Diner/Debug/Jump to Final Quest", true)]
        [MenuItem("Mars Diner/Debug/Complete Current Quest", true)]
        [MenuItem("Mars Diner/Debug/Add Money and Minerals", true)]
        static bool DebugValid() { return EditorApplication.isPlaying && MarsDiner.GameManager.InGame; }

        [MenuItem("Mars Diner/Play Game", false, 0)]
        public static void PlayGame()
        {
            OpenScene();
            if (EditorSceneManager.GetActiveScene().path == ScenePath) EditorApplication.EnterPlaymode();
        }

        [MenuItem("Mars Diner/Open Scene", false, 1)]
        public static void OpenScene()
        {
            EnsureMaterials();
            if (!File.Exists(ScenePath)) CreateScene();
            else if (EditorSceneManager.GetActiveScene().path != ScenePath && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Mars Diner/Reimport Art", false, 2)]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset(Root + "/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void EnsureMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null || unlit == null)
            {
                Debug.LogError("[MarsDiner] 找不到 URP 著色器。請用 Unity 6 的「Universal 3D」範本建立專案（README 有步驟）。");
                return;
            }
            EnsureFolder(MatDir);
            if (AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/MD_Lit.mat") == null)
                AssetDatabase.CreateAsset(new Material(lit), MatDir + "/MD_Lit.mat");
            if (AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/MD_Unlit.mat") == null)
                AssetDatabase.CreateAsset(new Material(unlit), MatDir + "/MD_Unlit.mat");
            AssetDatabase.SaveAssets();
        }

        static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(Root + "/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("MarsDiner").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
