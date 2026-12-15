using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Touching it saves the respawn point (a glowing crystal lights up).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint2D : MonoBehaviour
    {
        public SpriteRenderer glow;
        public ParticleSystem burst;
        private bool _taken;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var p = other.GetComponentInParent<SidePlayer>();
            if (p == null || _taken) return;
            _taken = true;
            SidePlayer.Checkpoint = transform.position + Vector3.up * 0.2f;
            if (glow) glow.color = new Color(0.45f, 1f, 0.9f, 0.9f);
            if (burst) burst.Play();
            p.Hint("نقطة حفظ! لو وقعت هترجع هنا.");
            AudioCue.Play(AudioCue.Kind.Checkpoint);
        }
    }
}
