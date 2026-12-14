using UnityEngine;

namespace MarsDiner
{
    /// <summary>
    /// 門：按 E，或朝 walkIn 的方向走進門口，就會傳送到 target（另一邊的門口）。
    /// 戶外建築的門：walkIn = (0, 1)（往上走進去）；室內的出口：walkIn = (0, -1)（往下走出去）。
    /// 新增房子：複製一個室內房間，把建築門的 target 指到房間的入口點、房間出口的 target 指回建築門外。
    /// </summary>
    public class DoorLink : Interactable
    {
        public string label = "進去";
        public Transform target;
        public Vector2 walkIn = new Vector2(0, 1);
        [Tooltip("走到門口這個距離內、而且朝 walkIn 方向走，就自動進門")]
        public float autoRadius = 0.6f;

        public override bool Available { get { return isActiveAndEnabled && target != null; } }
        public override string Prompt { get { return label; } }
        public override void Interact(WorldPhase world) { world.UseDoor(this); }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            if (target == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(Point, target.position);
        }
    }
}
