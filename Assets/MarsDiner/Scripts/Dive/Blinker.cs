using UnityEngine;

namespace MarsDiner
{
    /// <summary>天線紅燈閃爍。</summary>
    public class Blinker : MonoBehaviour
    {
        Renderer r;

        void Start()
        {
            r = GetComponent<Renderer>();
        }

        void Update()
        {
            if (r != null) r.enabled = (Time.time % 1f) < 0.5f;
        }
    }
}
