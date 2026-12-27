using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MarsDiner
{
    /// <summary>通用結算畫面。</summary>
    public class InfoScreen : MonoBehaviour
    {
        public void Setup(string title, string body, string button, string backdrop, Action onContinue)
        {
            GameManager.I.Cam.transform.position = new Vector3(0, 0, -10);
            var canvas = Ui.MakeCanvas(transform);
            Ui.Backdrop(canvas.transform, backdrop, 0.45f);
            var v = Ui.CenterPanel(canvas.transform, 800);
            Ui.Header(v.transform, title);
            // v0.63：食材種類變多，冷藏庫清單很長時字縮小，免得按鈕被擠出畫面
            int len = body.Length;
            Ui.Label(v.transform, body, len > 520 ? 16 : len > 380 ? 19 : 24);
            Ui.Button(v.transform, button, onContinue);
            go = onContinue;
            opened = Time.unscaledTime;
        }

        Action go;
        float opened;

        // v0.81：空白鍵、Enter、互動鍵也可以按下去，不用一定要滑鼠
        void Update()
        {
            if (go == null || GameManager.Blocked || Time.unscaledTime - opened < 0.6f) return;
            if (!(Keys.ActionPressed || Keys.UsePressed || Keys.ConfirmPressed)) return;
            var f = go;
            go = null;
            Sfx.Play("click", 0.7f);
            f();
        }
    }


}
