using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>
    /// v0.74 寒夜熱湯（第 2 章）：餐館角落搬進一台大暖爐，隔一陣子會熄火。
    /// 熄火時爐子停下來、窗邊開始結霜，連按 E 或點中間的按鈕重新點火（熄火與點火的流程在 NightEvents）。
    /// </summary>
    public partial class NightPhase
    {
        Light heaterLight;
        GameObject heaterFire;
        Image frost;
        float frostK;

        void SetupCold()
        {
            powerT = 18f;
            foreach (var l in world.GetComponentsInChildren<Light>()) l.intensity *= 0.62f;
            GameManager.I.Sun.intensity *= 0.35f;
            GameManager.I.SetAmbient(GameState.Hex("#3a4468"));
            // 大暖爐：左邊兩張桌子中間的後面，不擋招牌
            float x = (TABLE_X[0] + TABLE_X[1]) / 2f, z = TABLE_Z + 2.1f;
            Art.Stand("n_heater_off", world, new Vector3(x, 0, z));
            heaterFire = Art.Stand("n_heater_on", world, new Vector3(x, 0, z - 0.02f), 1.2f).gameObject; // 有電的時候蓋在熄火的圖上面
            heaterLight = Art.PointLight(world, new Vector3(x, 1.7f, z - 1.6f), GameState.Hex("#ff9a4a"), 11f, 3.2f, false);
            // 結霜：從畫面四周往中間長（熄火越久越厚）
            frost = Ui.Image(canvas.transform, "frost_frame", Color.clear, false);
            frost.preserveAspect = false;
            Ui.Stretch(frost.rectTransform);
            frost.raycastTarget = false;
            frost.transform.SetSiblingIndex(0);
            dark = Ui.Image(canvas.transform, "ui_white", Color.clear); // 熄火時整個畫面偏藍
            dark.sprite = null;
            Ui.Stretch(dark.rectTransform);
            dark.raycastTarget = false;
            dark.transform.SetSiblingIndex(0);
            MakeCrank();
        }

        void UpdateCold(float dt)
        {
            frostK = Mathf.MoveTowards(frostK, powerOut ? 1f : 0f, dt * (powerOut ? 0.45f : 1.6f));
            dark.color = new Color(0.35f, 0.55f, 0.85f, 0.24f * frostK);
            frost.color = new Color(1f, 1f, 1f, 0.42f + 0.55f * frostK);
            frost.rectTransform.localScale = Vector3.one * (1.22f - 0.22f * frostK); // 沒熄火的時候只留在邊邊
            if (heaterFire != null) heaterFire.SetActive(!powerOut);
            if (heaterLight != null) heaterLight.intensity = powerOut ? 0f : 3f + Mathf.Sin(tAnim * 8f) * 0.25f + Mathf.Sin(tAnim * 21f) * 0.15f;
        }
    }
}
