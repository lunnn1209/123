using UnityEngine;

namespace MarsDiner
{
    /// <summary>v0.81：面板比畫面高或寬的時候，縮小到剛好放得下（四邊留 8）。</summary>
    public class FitScreen : MonoBehaviour
    {
        public bool FixedSize;

        void LateUpdate()
        {
            var rt = (RectTransform)transform;
            var c = GetComponentInParent<Canvas>();
            if (c == null) return;
            var view = ((RectTransform)c.transform).rect;
            float k = FixedSize ? 1f / Settings.UiScale : 1f;
            if (rt.rect.height > 1f) k = Mathf.Min(k, (view.height - 16f) / rt.rect.height, (view.width - 16f) / rt.rect.width);
            if (Mathf.Abs(rt.localScale.x - k) > 0.002f) rt.localScale = new Vector3(k, k, 1);
        }
    }
}
