using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarsDiner
{
    /// <summary>加工機（v0.37）：放進原料，過幾天變成加工品（加工品一定是極品）。</summary>
    public class MachineDef
    {
        public string Id, Name, Sprite, Input, Output;
        public int InCount, OutCount, Days;
    }

    /// <summary>開墾紀錄牆的一組收集項目（v0.37）。</summary>
    public class BundleDef
    {
        public string Id, Name, Desc, RewardText;
        public Dictionary<string, int> Needs;
        public System.Action Reward;
    }

    /// <summary>
    /// v0.37 核心串連：把地底、農場、餐館綁在一起的四個系統。
    /// 1. 今晚熱門菜：每天一道，售價 ×1.5、客人比較會點；沒放進菜單會有客人失望。
    /// 2. 極品食材（★）：電擊網活捉的甲殼蟲、部分收成、所有加工品。做成的菜售價 ×1.5、聲望 +1。
    /// 3. 開墾紀錄牆：交出一組東西換獎勵（加工機、菜單格、道具、錢）。
    /// 4. 加工機：烘乾機、果醬鍋、醃漬桶，加工品可以做新料理。
    /// 全部狀態都存在 GameState.Flags，舊存檔不用轉換。
    /// </summary>
    public static class Kitchen
    {
        static int F(string k) { return GameState.Flag(k); }
        static void Set(string k, int v) { GameState.Flags[k] = v; }

        // ================================================================ 1. 今晚熱門菜

        public static float TrendPriceMult { get { return GameState.Flag("trend_up") > 0 ? 1.75f : 1.5f; } }

        public static RecipeDef Trend
        {
            get
            {
                int i = F("trend") - 1;
                if (i < 0 || i >= GameState.Recipes.Length) return null;
                var r = GameState.Recipes[i];
                return r.Unlocked ? r : null;
            }
        }

        public static bool IsTrend(string id) { var t = Trend; return t != null && t.Id == id; }

        /// <summary>v0.81：熱門菜只會抽「食材你拿得到」的菜：冷藏庫夠做 2 份，或以前拿過、現在還拿得到。</summary>
        static bool CanSource(RecipeDef r)
        {
            foreach (var kv in r.Needs)
            {
                if (GameState.Storage.ContainsKey(kv.Key) && GameState.Storage[kv.Key] >= kv.Value * 2) continue;
                if (Story.Stat("got_" + kv.Key) <= 0) return false;
                if (GameState.Crops.Any(c => c.Id == kv.Key) && !GameState.Has("farm")) return false;
            }
            return true;
        }

        /// <summary>每天早上換一道熱門菜（不會連兩天一樣）。</summary>
        public static void RollTrend()
        {
            var open = Enumerable.Range(0, GameState.Recipes.Length)
                                 .Where(i => GameState.Recipes[i].Unlocked && GameState.Recipes[i].Id != "mash" && CanSource(GameState.Recipes[i])).ToList();
            if (open.Count == 0) { Set("trend", 0); return; }
            int last = F("trend") - 1;
            if (open.Count > 1) open.Remove(last);
            Set("trend", open[Random.Range(0, open.Count)] + 1);
        }

        /// <summary>做 n 份某道菜還缺哪些食材（空字串＝夠了）。</summary>
        public static string Missing(RecipeDef r, int n)
        {
            var parts = new List<string>();
            foreach (var kv in r.Needs)
            {
                int have = GameState.Storage.ContainsKey(kv.Key) ? GameState.Storage[kv.Key] : 0;
                int lack = kv.Value * n - have;
                if (lack > 0) parts.Add(GameState.ItemName(kv.Key) + "×" + lack);
            }
            return string.Join("、", parts.ToArray());
        }

        /// <summary>一行字：今晚熱門菜＋做 3 份還缺什麼（給早上提示、地底 HUD、備菜畫面用）。</summary>
        public static string TrendLine(bool shortForm = false)
        {
            var t = Trend;
            if (t == null) return "";
            string miss = Missing(t, 3);
            string s = "今晚熱門：" + Ui.Y(t.Name) + "（售價 ×" + TrendPriceMult + "）";
            if (shortForm) return s + (miss == "" ? "" : "\n還缺：<color=#ff9a7a>" + miss + "</color>");
            return s + "　" + (miss == "" ? "<color=#8cff7a>食材夠做 3 份</color>" : "做 3 份還缺：<color=#ff9a7a>" + miss + "</color>");
        }

        // ================================================================ 2. 極品食材（★）

        public static int Prime(string id)
        {
            int have = GameState.Storage.ContainsKey(id) ? GameState.Storage[id] : 0;
            return Mathf.Clamp(F("prime_" + id), 0, have);
        }

        public static void AddPrime(string id, int n)
        {
            if (n <= 0) return;
            Set("prime_" + id, Prime(id) + n);
            Clamp(id);
        }

        static void Clamp(string id)
        {
            int have = GameState.Storage.ContainsKey(id) ? GameState.Storage[id] : 0;
            if (F("prime_" + id) > have) Set("prime_" + id, have);
        }

        public static void ClampAll() { foreach (var id in GameState.FoodIds) Clamp(id); }

        public static string PrimeText()
        {
            var parts = GameState.FoodIds.Where(id => Prime(id) > 0).Select(id => GameState.ItemName(id) + "★" + Prime(id)).ToArray();
            return parts.Length == 0 ? "" : string.Join("　", parts);
        }

        /// <summary>收成時，每一個有 20% 是極品（溫室燈光好的時候）。</summary>
        public static int RollHarvestPrime(int yield)
        {
            int n = 0;
            for (int i = 0; i < yield; i++) if (Random.value < 0.2f + Skills.PrimeBonus) n++;
            return n;
        }

        /// <summary>今晚每道菜有幾份是極品（開店時從極品食材分配）。</summary>
        public static readonly Dictionary<string, int> TonightPrime = new Dictionary<string, int>();

        /// <summary>
        /// 開店：依備菜數量分配極品。每一份只要用到 1 個極品食材，就是極品料理（先排貴的菜）。
        /// 呼叫時機：PrepScreen 扣冷藏庫「之前」（這時的冷藏庫數量才對得上極品數）。
        /// </summary>
        public static void AllocatePrime(Dictionary<string, int> plan)
        {
            TonightPrime.Clear();
            var left = GameState.FoodIds.ToDictionary(id => id, id => Prime(id));
            foreach (var r in GameState.Recipes.OrderByDescending(x => GameState.DishPrice(x)))
            {
                int n;
                if (!plan.TryGetValue(r.Id, out n) || n <= 0) continue;
                for (int k = 0; k < n; k++)
                {
                    var use = r.Needs.Keys.FirstOrDefault(id => left.ContainsKey(id) && left[id] > 0);
                    if (use == null) break;
                    left[use]--;
                    Set("prime_" + use, F("prime_" + use) - 1);
                    TonightPrime[r.Id] = (TonightPrime.ContainsKey(r.Id) ? TonightPrime[r.Id] : 0) + 1;
                }
            }
        }

        /// <summary>出餐時：這一份是極品嗎？是的話用掉一份。</summary>
        public static bool TakePrime(string dish)
        {
            int n;
            if (!TonightPrime.TryGetValue(dish, out n) || n <= 0) return false;
            TonightPrime[dish] = n - 1;
            return true;
        }

        /// <summary>打烊：沒賣掉的極品料理，極品食材退回第一個食材。</summary>
        public static void ReturnPrime()
        {
            foreach (var kv in TonightPrime)
            {
                if (kv.Value <= 0) continue;
                var r = GameState.Recipe(kv.Key);
                var first = r.Needs.Keys.FirstOrDefault();
                if (first != null) Set("prime_" + first, F("prime_" + first) + kv.Value);
            }
            TonightPrime.Clear();
            ClampAll();
        }

        // ---------------------------------------------------------------- 電擊網

        /// <summary>這次下潛活捉到的極品甲殼肉（地底結束時寫入、結算時加進冷藏庫）。</summary>
        public static int DivePrime;

        /// <summary>今天早上要播 v0.37 功能介紹（旗標已經在存檔前設好）。</summary>
        public static bool PendingTip;

        public static int Nets { get { return F("nets"); } set { Set("nets", Mathf.Max(0, value)); } }
        public const int NetPrice = 20; // 5 張
        public const float NetRange = 6f, NetRadius = 1.3f;

        /// <summary>舊存檔第一次進入 v0.37：送 5 張電擊網。</summary>
        public static void EnsureInit()
        {
            if (F("net_init") > 0) return;
            Set("net_init", 1);
            Nets += 5;
        }

        // ================================================================ 3. 加工機

        static readonly string[] Sweets = { "strawberry", "jam", "marsmilk", "glowsilk", "iceberry" };
        /// <summary>v0.73：現在的食材總共做得出幾份甜的菜（一種一種排，不會重複算食材）。</summary>
        public static int SweetReady()
        {
            var rem = new Dictionary<string, int>(GameState.Storage);
            int sum = 0;
            foreach (var r in GameState.Recipes.Where(x => x.Unlocked && x.Needs.Count > 0 && Calendar.Flavors(x).Contains("甜")).OrderBy(x => x.Needs.Count))
            {
                int n = r.Needs.Min(kv => rem[kv.Key] / kv.Value);
                foreach (var kv in r.Needs) rem[kv.Key] -= kv.Value * n;
                sum += n;
            }
            return sum;
        }

        /// <summary>v0.69：今晚要看「幾種菜」（第一份菜單、衛生稽查）。</summary>
        static bool Variety { get { return DailyEvents.Is("inspection") || (!Story.AllDone && Story.State == 1 && Story.Current.Key == "menu_kinds"); } }

        /// <summary>
        /// v0.68 自動配菜：照預估客人數（多 2 份備用），挑「總共賣最多錢」的幾道菜。
        /// 以前只看單價，常常挑到只做得出 1、2 份的貴菜，後半夜就沒東西賣了。want＝一定要排進去的菜（任務要出的）。
        /// </summary>
        public static Dictionary<string, int> AutoPlan(string want = null)
        {
            var plan = new Dictionary<string, int>();
            foreach (var r in GameState.Recipes) plan[r.Id] = 0;
            var rem = new Dictionary<string, int>(GameState.Storage);
            // 任務要交的食材先留著，不要煮掉（第 8 章的辣椒、第 9 章的星麥）
            var q = Story.AllDone || Story.State != 1 ? null : Story.Current;
            if (q != null && q.Goal == Goal.Have && rem.ContainsKey(q.Key)) rem[q.Key] = 0;
            if (want == null && q != null && q.Key.StartsWith("dish_")) want = q.Key.Substring(5); // v0.70：任務要端出的菜先排
            System.Func<RecipeDef, int> makeable = r => r.Needs.Count == 0 ? 0 : r.Needs.Min(kv => rem[kv.Key] / kv.Value);
            System.Action<RecipeDef, int> take = (r, n) => { foreach (var kv in r.Needs) rem[kv.Key] -= kv.Value * n; plan[r.Id] += n; };
            int budget = GameState.ExpectedGuests + 2, slots = GameState.MenuSlots;
            var pool = GameState.Recipes.Where(r => r.Id != "mash" && r.Unlocked).ToList();
            var picks = new List<RecipeDef>();
            // v0.70：任務要端出的菜先排好；還不夠做的份數，食材也先留著，不要被別的菜煮掉（例如「兩顆星球的餐桌」要湊 5 種特產）
            if (q != null && q.Key == "dish_" + want)
            {
                var wr = GameState.Recipe(want);
                int left = Mathf.Max(0, Story.TargetOf(q) - Story.Progress(q)), n = wr.Unlocked ? Mathf.Min(makeable(wr), Mathf.Min(left, budget)) : 0;
                if (n > 0) { take(wr, n); budget -= n; picks.Add(wr); pool.Remove(wr); }
                foreach (var kv in wr.Needs) rem[kv.Key] = Mathf.Max(0, rem[kv.Key] - kv.Value * (left - n));
            }
            // v0.73 小小客人之夜：甜的菜先排到夠（多備 3 份）
            if (q != null && q.NightRule == "sweet")
            {
                int need = q.Target + 3;
                if (SweetReady() < q.Target) // 還湊不到：甜的食材先存著，今晚賣別的
                {
                    foreach (var k in Sweets) if (rem.ContainsKey(k)) rem[k] = 0;
                    need = 0;
                }
                foreach (var r in pool.Where(x => Calendar.Flavors(x).Contains("甜")).OrderByDescending(x => makeable(x)).ToArray())
                {
                    if (need <= 0 || picks.Count >= slots) break;
                    int n = Mathf.Min(makeable(r), need);
                    if (n <= 0) continue;
                    take(r, n); need -= n; budget -= n; picks.Add(r); pool.Remove(r);
                }
            }
            // v0.69：任務或稽查要看「幾種菜」的晚上，先每種各排 2 份湊菜色（用料少的先），剩下的再衝營收
            if (Variety)
                foreach (var r in pool.OrderBy(x => x.Id == want ? 0 : 1).ThenBy(x => x.Needs.Sum(kv => kv.Value)).ThenBy(x => x.Needs.Min(kv => -rem[kv.Key])).ToArray())
                {
                    if (picks.Count >= slots) break;
                    int n = Mathf.Min(makeable(r), 2);
                    if (n <= 0) continue;
                    take(r, n); budget -= n; picks.Add(r); pool.Remove(r);
                }
            while (picks.Count < slots && budget > 0)
            {
                int share = Mathf.CeilToInt(budget / (float)(slots - picks.Count)); // 平均分，菜單才有變化
                RecipeDef best = null; float bestV = 0; int bestN = 0;
                foreach (var r in pool)
                {
                    int n = Mathf.Min(makeable(r), share);
                    if (n <= 0) continue;
                    float v = Story.FreeNight ? n * 1000f / r.Price : n * GameState.DishPrice(r) * (IsTrend(r.Id) ? TrendPriceMult : 1f) * (r.Id == want ? 100f : 1f);
                    if (v > bestV) { bestV = v; best = r; bestN = n; }
                }
                if (best == null) break;
                take(best, bestN); budget -= bestN; picks.Add(best); pool.Remove(best);
            }
            // 還有空額：已經上架的菜再多做幾份（貴的先）
            foreach (var r in picks.OrderByDescending(r => Story.FreeNight ? -GameState.DishPrice(r) : GameState.DishPrice(r))) { int n = Mathf.Min(makeable(r), budget); if (n > 0) { take(r, n); budget -= n; } }
            plan["mash"] = Mathf.Clamp(budget + 4, GameState.MashDefault, GameState.MashMax); // 其他菜不夠，就多備一點免費的馬鈴薯泥
            return plan;
        }

        public static readonly MachineDef[] Machines =
        {
            new MachineDef { Id = "dryer", Name = "烘乾機", Sprite = "Objects/mc_dryer", Input = "tomato", InCount = 2, Output = "sundried", OutCount = 1, Days = 1 },
            new MachineDef { Id = "jampot", Name = "果醬鍋", Sprite = "Objects/mc_jampot", Input = "strawberry", InCount = 2, Output = "jam", OutCount = 1, Days = 1 },
            new MachineDef { Id = "pickler", Name = "醃漬桶", Sprite = "Objects/mc_pickler", Input = "fungus", InCount = 3, Output = "pickle", OutCount = 2, Days = 2 },
        };

        public static MachineDef Machine(string id) { return Machines.First(m => m.Id == id); }
        public static bool OwnsMachine(string id) { return F("mc_own_" + id) > 0; }
        public static int MachineDays(string id) { return F("mc_d_" + id); }
        public static int MachineOut(string id) { return F("mc_n_" + id); }
        public static bool MachineBusy(string id) { return MachineOut(id) > 0 && MachineDays(id) > 0; }
        public static bool MachineReady(string id) { return MachineOut(id) > 0 && MachineDays(id) <= 0; }

        /// <summary>按 E：做好就收，空的就放原料。回傳要顯示的訊息。</summary>
        public static string UseMachine(string id)
        {
            var m = Machine(id);
            if (!OwnsMachine(id)) return m.Name + "還沒啟用：到你家的「開墾紀錄牆」交齊「" + BundleFor(id) + "」就能用。";
            if (MachineReady(id))
            {
                int n = MachineOut(id);
                GameState.Storage[m.Output] += n;
                AddPrime(m.Output, n);
                Story.AddStat("got_" + m.Output, n);
                Set("mc_n_" + id, 0);
                Sfx.Play("harvest");
                return "收下 " + GameState.ItemName(m.Output) + " ×" + n + "（極品★，已放進冷藏庫）";
            }
            if (MachineBusy(id)) return m.Name + "加工中：" + GameState.ItemName(m.Output) + " 還要 " + MachineDays(id) + " 天。";
            if (GameState.Storage[m.Input] < m.InCount)
                return m.Name + "：放 " + GameState.ItemName(m.Input) + "×" + m.InCount + " 進去，" + m.Days + " 天後變成 " + GameState.ItemName(m.Output) + "×" + m.OutCount + "（你只有 " + GameState.Storage[m.Input] + " 個）。";
            GameState.Storage[m.Input] -= m.InCount;
            Clamp(m.Input);
            Set("mc_n_" + id, m.OutCount);
            Set("mc_d_" + id, m.Days);
            Sfx.Play("machine");
            return "放進 " + GameState.ItemName(m.Input) + "×" + m.InCount + "，" + m.Days + " 天後可以拿 " + GameState.ItemName(m.Output) + "×" + m.OutCount + "。";
        }

        public static string MachinePrompt(string id)
        {
            var m = Machine(id);
            if (!OwnsMachine(id)) return m.Name + "（未啟用）";
            if (MachineReady(id)) return "收下" + GameState.ItemName(m.Output) + " ×" + MachineOut(id);
            if (MachineBusy(id)) return m.Name + "：加工中（剩 " + MachineDays(id) + " 天）";
            return m.Name + "：放入 " + GameState.ItemName(m.Input) + "×" + m.InCount;
        }

        /// <summary>過夜：加工中的機器天數 -1。</summary>
        public static void AdvanceDay()
        {
            foreach (var m in Machines)
                if (MachineBusy(m.Id)) Set("mc_d_" + m.Id, MachineDays(m.Id) - 1);
        }

        // ================================================================ 4. 開墾紀錄牆

        static Dictionary<string, int> N(params object[] kv)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = (int)kv[i + 1];
            return d;
        }

        public static readonly BundleDef[] Bundles =
        {
            new BundleDef { Id = "harvest", Name = "第一批收成", Desc = "溫室裡種出來的第一批主食", Needs = N("potato", 5, "wheat", 5),
                RewardText = "醃漬桶（火星菇→醃火星菇）＋$100", Reward = () => { Set("mc_own_pickler", 1); GameState.Money += 100; } },
            new BundleDef { Id = "under", Name = "地底樣本", Desc = "地底帶上來的第一批樣本", Needs = N("iron", 5, "copper", 3, "ice", 5, "fungus", 5),
                RewardText = "烘乾機（番茄→番茄乾）＋電擊網 ×10", Reward = () => { Set("mc_own_dryer", 1); Nets += 10; } },
            new BundleDef { Id = "garden", Name = "溫室花園", Desc = "證明火星也能種出水果", Needs = N("tomato", 3, "strawberry", 3),
                RewardText = "果醬鍋（草莓→草莓果醬）＋自動灑水器 ×2", Reward = () => { Set("mc_own_jampot", 1); GameState.Sprinklers += 2; } },
            new BundleDef { Id = "hunter", Name = "活捉紀錄", Desc = "地底生態研究用的樣本", Needs = N("meat", 6, "microbe", 3),
                RewardText = "菜單格 +1（每晚多放一道菜）", Reward = () => Set("menu_bonus", F("menu_bonus") + 1) },
            new BundleDef { Id = "deep", Name = "深層探勘", Desc = "越深越珍貴", Needs = N("titanium", 3, "gold", 2, "pepper", 2),
                RewardText = "$500＋返回信標 ×3", Reward = () => { GameState.Money += 500; GameState.Beacons += 3; } },
            new BundleDef { Id = "feast", Name = "開墾紀念宴", Desc = "用殖民地自己做的加工品辦一桌", Needs = N("sundried", 2, "jam", 2, "pickle", 2, "pearl", 1),
                RewardText = "聲望 +20＋$1000", Reward = () => { GameState.Reputation += 20; GameState.Money += 1000; } },
        };

        static string BundleFor(string machine)
        {
            switch (machine)
            {
                case "pickler": return "第一批收成";
                case "dryer": return "地底樣本";
                default: return "溫室花園";
            }
        }

        public static bool BundleDone(string id) { return F("bd_" + id) > 0; }
        public static int BundlesDone { get { return Bundles.Count(b => BundleDone(b.Id)); } }

        public static int Have(string item)
        {
            if (GameState.IsMineral(item)) return GameState.Minerals[item];
            return GameState.Storage.ContainsKey(item) ? GameState.Storage[item] : 0;
        }

        public static bool CanDeliver(BundleDef b)
        {
            return !BundleDone(b.Id) && b.Needs.All(kv => Have(kv.Key) >= kv.Value);
        }

        public static void Deliver(BundleDef b)
        {
            if (!CanDeliver(b)) return;
            foreach (var kv in b.Needs)
            {
                if (GameState.IsMineral(kv.Key)) GameState.Minerals[kv.Key] -= kv.Value;
                else { GameState.Storage[kv.Key] -= kv.Value; Clamp(kv.Key); }
            }
            Set("bd_" + b.Id, 1);
            Sfx.Play("quest");
            b.Reward();
            Goals.AddXp(40);
            Story.AddStat("bundles");
            if (BundlesDone == Bundles.Length && F("bd_all") == 0)
            {
                Set("bd_all", 1);
                GameState.Money += 1000;
            }
        }
    }
}
