using UnityEngine;

namespace Ghaith.Player
{
    /// <summary>
    /// Gives the primitive placeholder body a little life (bob while walking, squash on idle)
    /// until real animated models replace it.
    /// </summary>
    public class PlaceholderBob : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private float bobHeight = 0.06f;
        [SerializeField] private float bobSpeed = 10f;

        private Vector3 _basePos;
        private float _t;

        public void SetPlayer(PlayerController p) => player = p;

        private void Awake() => _basePos = transform.localPosition;

        private void Update()
        {
            float speed = player != null ? player.CurrentSpeed : 0f;
            if (speed > 0.1f)
            {
                _t += Time.deltaTime * bobSpeed * Mathf.Clamp(speed / 3.5f, 0.6f, 1.8f);
                transform.localPosition = _basePos + Vector3.up * Mathf.Abs(Mathf.Sin(_t)) * bobHeight;
            }
            else
            {
                _t += Time.deltaTime * 2f;
                transform.localPosition = _basePos + Vector3.up * Mathf.Sin(_t) * bobHeight * 0.3f;
            }
        }
    }
}
