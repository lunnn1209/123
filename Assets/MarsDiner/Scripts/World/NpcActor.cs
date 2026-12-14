using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 地圖上的 NPC。npcId 對應 StoryData.Speakers（lia、ade、mira、kettle、gray）。
    /// 有劇情要講時頭上會出現「!」；按 E 對話。fromChapter 之前不會出現（例如葛雷第四章才來）。
    /// </summary>
    public class NpcActor : Interactable
    {
        public string npcId = "lia";
        public int fromChapter = 1;

        SpriteRenderer body, mark;
        float t;

        public override bool Available { get { return isActiveAndEnabled && Story.Chapter >= fromChapter; } }

        public override string Prompt
        {
            get
            {
                string[] sp;
                string name = StoryData.Speakers.TryGetValue(npcId, out sp) ? sp[0] : npcId;
                return (Story.HasTalk(npcId) ? "<color=#ffd24a>■</color> " : "") + "和" + name + "說話";
            }
        }

        void Start()
        {
            body = GetComponent<SpriteRenderer>();
            var m = transform.Find("Mark");
            if (m == null)
            {
                var go = new GameObject("Mark");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0, 1.75f, 0);
                mark = go.AddComponent<SpriteRenderer>();
                mark.sprite = WorldArt.Get("Objects/talk_mark");
            }
            else mark = m.GetComponent<SpriteRenderer>();
            t = Random.value;
        }

        void Update()
        {
            bool show = Story.Chapter >= fromChapter;
            if (body != null) body.enabled = show;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = show;
            if (!show) { if (mark != null) mark.enabled = false; return; }

            t += Time.deltaTime;
            if (body != null)
            {
                var s = WorldArt.Get("Chars/npc_" + npcId + "_" + ((int)(t * 1.6f) % 2));
                if (s != null) body.sprite = s;
                WorldArt.Sort(body);
            }
            if (mark != null)
            {
                mark.enabled = Story.HasTalk(npcId);
                mark.transform.localPosition = new Vector3(0, 1.75f + Mathf.Sin(t * 4f) * 0.08f, 0);
                mark.sortingOrder = 32000;
            }
        }

        public override void Interact(WorldPhase world)
        {
            world.FacePlayerToward(transform.position);
            Story.TalkTo(npcId, null);
        }
    }
}
