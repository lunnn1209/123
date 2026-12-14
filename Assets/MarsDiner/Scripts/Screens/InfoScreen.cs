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
            Ui.Label(v.transform, body, 24);
            Ui.Button(v.transform, button, onContinue);
        }
    }


}
