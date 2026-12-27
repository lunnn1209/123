using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.81 落成慶祝：關掉建造選單後鏡頭移到建地 → 揚起沙塵 → 建築彈出來 → 彩紙和落成橫幅。
    /// 餐館蓋好時接著播任務回報，當天晚上就能開幕。
    /// </summary>
    public partial class WorldPhase
    {
        /// <summary>剛蓋好、還沒慶祝的建築（ShopScreen 設定）。</summary>
        public static string JustBuilt;

        class Bit { public RectTransform T; public Image Img; public Vector2 V; public float Spin, Life, Grav; }

        IEnumerator BuildParty(string id)
        {
            var def = GameState.Building(id);
            var gates = map.GetComponentsInChildren<BuildGate>(true).Where(g => g.buildingId == id).ToArray();
            var slots = map.GetComponentsInChildren<BuildingSlot>(true).Where(b => b.buildingId == id).ToArray();
            var parts = gates.Select(g => g.transform).Concat(slots.Select(b => b.transform)).ToArray();
            if (parts.Length == 0 || room != null) { Sfx.Play("levelup"); ShowMsg(Ui.Y(def.Name) + " 落成！", 3f); AfterBuilt(id); yield break; }

            cinematic = true;
            focus = null;
            canvas.enabled = false; // 資訊欄、提示都先收起來
            QuestTracker.Show = false;
            var size0 = parts.Select(p => p.localScale).ToArray();
            for (int i = 0; i < parts.Length; i++) parts[i].localScale = new Vector3(size0[i].x, 0.01f, 1);
            Vector3 p0 = cam.transform.position, c = parts[0].position + new Vector3(0, 3.3f, 0);
            c = new Vector3(Mathf.Clamp(c.x, bounds.min.x + 3f, bounds.max.x - 3f), c.y, -10f);
            float s0 = cam.orthographicSize;
            yield return Slide(p0, c, s0, s0, 0.7f);

            var cv = Ui.MakeCanvas(transform, 45);
            var bits = new List<Bit>();
            // 施工：沙塵一團一團冒出來
            for (int n = 0; n < 4; n++)
            {
                Sfx.Play("dig", 0.9f, 0.7f + n * 0.12f);
                for (int i = 0; i < 18; i++)
                    AddBit(cv.transform, bits, Color.Lerp(GameState.Hex("#d89a70"), GameState.Hex("#f0c8a0"), Random.value), new Vector2(Random.Range(-190f, 190f), Random.Range(-170f, -70f)), Random.Range(10f, 26f),
                        new Vector2(Random.Range(-60f, 60f), Random.Range(30f, 90f)), 0.8f, 0);
                for (float t = 0; t < 0.22f; t += Time.deltaTime)
                {
                    cam.transform.position = c + new Vector3(Random.Range(-0.04f, 0.04f), Random.Range(-0.04f, 0.04f), 0);
                    Fly(bits); yield return null;
                }
            }
            cam.transform.position = c;
            // 建築彈出來
            Sfx.Play("levelup");
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f)
            {
                float y = t < 0.6f ? Mathf.Lerp(0.01f, 1.18f, t / 0.6f) : Mathf.Lerp(1.18f, 1f, (t - 0.6f) / 0.4f);
                for (int i = 0; i < parts.Length; i++) parts[i].localScale = new Vector3(size0[i].x * (2f - y), size0[i].y * y, 1);
                Fly(bits); yield return null;
            }
            for (int i = 0; i < parts.Length; i++) parts[i].localScale = size0[i];

            var panel = Ui.Panel(cv.transform, 0, "ui_header", 22, 4);
            Ui.Place((RectTransform)panel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(100, 80));
            panel.childAlignment = TextAnchor.MiddleCenter;
            Ui.Label(panel.transform, id == "diner" ? "火星上的第一間餐館" : "落成！", 22, Ui.Cyan, false, TextAnchor.MiddleCenter);
            Ui.Label(panel.transform, def.Name, 44, Ui.Yellow, false, TextAnchor.MiddleCenter);
            for (int i = 0; i < 90; i++)
                AddBit(cv.transform, bits, Color.HSVToRGB(Random.value, 0.6f, 1f), new Vector2(i % 2 == 0 ? -420f : 420f, -160f), Random.Range(7f, 12f),
                    new Vector2((i % 2 == 0 ? 1 : -1) * Random.Range(80f, 560f), Random.Range(420f, 900f)), 3.4f, 780f);
            Sfx.Play("goal", 0.8f);
            for (float t = 0; t < 2.6f; t += Time.deltaTime)
            {
                if (t > 0.9f && (Keys.ActionPressed || Keys.UsePressed || Keys.MouseDown || Keys.EscPressed)) { Menus.ClosedFrame = Time.frameCount; break; }
                Fly(bits); yield return null;
            }
            Destroy(cv.gameObject);
            yield return Slide(c, p0, s0, s0, 0.6f);
            canvas.enabled = true;
            cinematic = false;
            QuestTracker.Show = true;
            AfterBuilt(id);
        }

        /// <summary>餐館蓋好：馬上回報任務、接「開幕夜」，今晚就能營業。</summary>
        void AfterBuilt(string id)
        {
            if (id == "diner" && !Story.AllDone && Story.Current.Id == "c1_diner") Story.RunPending(() => SaveSystem.Save(GameState.Slot));
        }

        IEnumerator Slide(Vector3 a, Vector3 b, float s0, float s1, float dur)
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                cam.transform.position = Vector3.Lerp(a, b, k);
                cam.orthographicSize = Mathf.Lerp(s0, s1, k);
                yield return null;
            }
            cam.transform.position = b;
            cam.orthographicSize = s1;
        }

        static void AddBit(Transform cv, List<Bit> list, Color c, Vector2 pos, float size, Vector2 v, float life, float grav)
        {
            var i = Ui.Image(cv, "ui_white", c, false);
            i.sprite = null;
            i.raycastTarget = false;
            Ui.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, grav > 0 ? size * 0.7f : size));
            list.Add(new Bit { T = i.rectTransform, Img = i, V = v, Life = life, Grav = grav, Spin = grav > 0 ? Random.Range(-360f, 360f) : 0 });
        }

        static void Fly(List<Bit> list)
        {
            float dt = Time.deltaTime;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var b = list[i];
                b.Life -= dt;
                if (b.Life <= 0) { Destroy(b.T.gameObject); list.RemoveAt(i); continue; }
                b.V.y -= b.Grav * dt;
                if (b.Grav > 0) { b.V.x *= 1f - 0.9f * dt; b.V.y = Mathf.Max(b.V.y, -150f); }
                b.T.anchoredPosition += b.V * dt;
                if (b.Spin != 0) b.T.localRotation = Quaternion.Euler(0, 0, b.T.localEulerAngles.z + b.Spin * dt);
                var c = b.Img.color; c.a = Mathf.Clamp01(b.Life * 2f); b.Img.color = c;
            }
        }
    }
}
