using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Smooth side-scroller camera with a little look-ahead, clamped to the level bounds.</summary>
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public float minX = -10f, maxX = 70f;
        public float baseY = 1.6f;
        public float lookAhead = 1.6f;
        public float smooth = 6f;

        private float _ahead;
        private Camera _cam;

        private void Awake() => _cam = GetComponent<Camera>();

        private void LateUpdate()
        {
            if (target == null) return;
            var rb = target.GetComponent<Rigidbody2D>();
            float vx = rb != null ? rb.linearVelocity.x : 0f;
            _ahead = Mathf.Lerp(_ahead, Mathf.Clamp(vx * 0.35f, -lookAhead, lookAhead), Time.deltaTime * 2f);
            float halfW = _cam != null ? _cam.orthographicSize * _cam.aspect : 7f;
            float x = Mathf.Clamp(target.position.x + _ahead, minX + halfW, maxX - halfW);
            float y = Mathf.Max(baseY, target.position.y + baseY - 0.4f);
            var p = transform.position;
            p.x = Mathf.Lerp(p.x, x, 1f - Mathf.Exp(-smooth * Time.deltaTime));
            p.y = Mathf.Lerp(p.y, y, 1f - Mathf.Exp(-smooth * 0.6f * Time.deltaTime));
            transform.position = p;
        }

        public void SnapTo(Vector3 pos)
        {
            float halfW = _cam != null ? _cam.orthographicSize * _cam.aspect : 7f;
            transform.position = new Vector3(Mathf.Clamp(pos.x, minX + halfW, maxX - halfW), baseY, transform.position.z);
        }
    }
}
