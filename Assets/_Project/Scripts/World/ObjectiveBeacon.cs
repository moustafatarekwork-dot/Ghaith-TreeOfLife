using UnityEngine;

namespace Ghaith.World
{
    /// <summary>A soft glowing marker (light + rising sparkles) that shows children where to go next.</summary>
    public class ObjectiveBeacon : MonoBehaviour
    {
        [SerializeField] private Light glow;
        [SerializeField] private ParticleSystem sparkles;
        [SerializeField] private float intensity = 3f;

        private bool _on;
        private float _k;

        public void Configure(Light l, ParticleSystem ps) { glow = l; sparkles = ps; }

        public void SetOn(bool on)
        {
            _on = on;
            if (sparkles == null) return;
            if (on && !sparkles.isPlaying) sparkles.Play();
            if (!on) sparkles.Stop();
        }

        private void Awake()
        {
            if (glow) glow.intensity = 0f;
            if (sparkles) sparkles.Stop();
        }

        private void Update()
        {
            _k = Mathf.MoveTowards(_k, _on ? 1f : 0f, Time.deltaTime * 1.5f);
            if (glow) glow.intensity = _k * intensity * (0.8f + Mathf.Sin(Time.time * 3f) * 0.2f);
        }
    }
}
