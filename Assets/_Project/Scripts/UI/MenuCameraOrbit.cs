using UnityEngine;

namespace Ghaith.UI
{
    /// <summary>Slow cinematic orbit around the Tree of Life behind the main menu.</summary>
    public class MenuCameraOrbit : MonoBehaviour
    {
        [SerializeField] private Vector3 center = new Vector3(0f, 3f, 0f);
        [SerializeField] private float radius = 13f;
        [SerializeField] private float height = 5f;
        [SerializeField] private float speed = 6f;

        private float _angle = 200f;

        private void Update()
        {
            _angle += speed * Time.deltaTime;
            float rad = _angle * Mathf.Deg2Rad;
            transform.position = center + new Vector3(Mathf.Cos(rad) * radius, height, Mathf.Sin(rad) * radius);
            transform.LookAt(center + Vector3.left * 3f);
        }
    }
}
