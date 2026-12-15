using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Keeps an object (the darkness mask, a light) centred on a target.</summary>
    public class FollowTarget : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset;
        public float pulse;
        private Vector3 _scale;
        private void Start() => _scale = transform.localScale;
        private void LateUpdate()
        {
            if (target) transform.position = target.position + offset;
            if (pulse > 0f) transform.localScale = _scale * (1f + Mathf.Sin(Time.time * 2.2f) * pulse);
        }
    }
}
