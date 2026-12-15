using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Generic damaging trigger for moving enemies (spider body etc.).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class HurtOnTouch : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other) => Hit(other);
        private void OnTriggerStay2D(Collider2D other) => Hit(other);
        private void Hit(Collider2D other)
        {
            var p = other.GetComponentInParent<SidePlayer>();
            if (p != null && !p.Invulnerable) p.Hurt(transform.position);
        }
    }
}
