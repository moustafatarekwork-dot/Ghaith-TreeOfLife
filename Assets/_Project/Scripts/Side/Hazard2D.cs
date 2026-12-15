using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Thorns, spikes or a pit bottom: touching it costs a life leaf.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard2D : MonoBehaviour
    {
        public bool pit; // pits send Ghaith back to the last checkpoint

        private void OnTriggerEnter2D(Collider2D other) => Hit(other);
        private void OnTriggerStay2D(Collider2D other) => Hit(other);

        private void Hit(Collider2D other)
        {
            var p = other.GetComponentInParent<SidePlayer>();
            if (p == null) return;
            if (pit) p.Hurt(transform.position, true);
            else if (!p.Invulnerable) p.Hurt(transform.position);
        }
    }
}
