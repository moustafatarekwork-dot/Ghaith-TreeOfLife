using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Moves a background layer at a fraction of the camera speed (0 = fixed to the world, 1 = fixed to the camera)
    /// and wraps its tiles so the layer never runs out.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        public Transform cam;
        [Range(0f, 1f)] public float factor = 0.5f;
        public float tileWidth = 20f;

        private float _startX;
        private float _camStartX;

        private void Start()
        {
            _startX = transform.position.x;
            _camStartX = cam != null ? cam.position.x : 0f;
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            float dx = cam.position.x - _camStartX;
            var p = transform.position;
            p.x = _startX + dx * factor;
            transform.position = p;

            // wrap children so there is always coverage around the camera
            foreach (Transform t in transform)
            {
                float rel = t.position.x - cam.position.x;
                int count = transform.childCount;
                if (rel < -tileWidth * count * 0.5f) t.position += Vector3.right * tileWidth * count;
                else if (rel > tileWidth * count * 0.5f) t.position -= Vector3.right * tileWidth * count;
            }
        }
    }
}
