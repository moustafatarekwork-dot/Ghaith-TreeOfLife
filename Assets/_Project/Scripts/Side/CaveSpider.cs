using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>A cave spider that drops down on its thread and climbs back up. Touching it costs a life leaf.</summary>
    public class CaveSpider : MonoBehaviour
    {
        public float topY = 4.2f, lowY = 0.4f, period = 3.2f, offset;
        public Transform body;
        public LineRenderer thread;

        private void Update()
        {
            if (Ghaith.Core.GameInput.UIBlocking) return;
            float t = Mathf.Repeat(Time.time / period + offset, 1f);
            // wait at the top, drop fast, hang, climb slowly
            float k = t < 0.3f ? 0f : t < 0.42f ? Mathf.SmoothStep(0, 1, (t - 0.3f) / 0.12f) : t < 0.62f ? 1f : 1f - Mathf.SmoothStep(0, 1, (t - 0.62f) / 0.38f);
            var p = body.position;
            p.y = Mathf.Lerp(topY, lowY, k);
            body.position = p;
            if (thread)
            {
                thread.SetPosition(0, new Vector3(p.x, topY + 3f, 0));
                thread.SetPosition(1, new Vector3(p.x, p.y + 0.5f, 0));
            }
        }
    }
}
