using UnityEngine;

namespace MarsDiner
{
    /// <summary>溫室農場裡的加工機（v0.37）：按 E 放原料／收加工品。還沒啟用時半透明。</summary>
    public class MachineSpot : Interactable
    {
        public string machineId;
        SpriteRenderer sr;

        public override string Prompt { get { return Kitchen.MachinePrompt(machineId); } }

        public override void Interact(WorldPhase world)
        {
            string msg = Kitchen.UseMachine(machineId);
            world.ShowMsg(msg, 3f);
            Refresh();
        }

        void Start() { sr = GetComponent<SpriteRenderer>(); Refresh(); }

        void Update() { if (Time.frameCount % 30 == 0) Refresh(); }

        public void Refresh()
        {
            if (sr == null) return;
            bool own = Kitchen.OwnsMachine(machineId);
            bool ready = Kitchen.MachineReady(machineId);
            sr.color = !own ? new Color(0.75f, 0.75f, 0.8f, 0.7f) : ready ? new Color(1f, 1f, 0.75f, 1f) : Color.white;
        }
    }
}
