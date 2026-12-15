using Ghaith.Core;
using UnityEngine;

namespace Ghaith.CameraRig
{
    /// <summary>
    /// Orbit camera that follows the player from behind, with mouse look and
    /// a simple collision check so it doesn't clip through walls.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private float distance = 5f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private float sensitivity = 2f;
        [SerializeField] private float followSmooth = 12f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private float _yaw;
        private float _pitch = 15f;

        public void SetTarget(Transform t) => target = t;

        public float Sensitivity
        {
            get => sensitivity;
            set => sensitivity = Mathf.Clamp(value, 0.2f, 6f);
        }

        private void Start()
        {
            if (target != null) _yaw = target.eulerAngles.y;
            Sensitivity = PlayerPrefs.GetFloat("mouse_sensitivity", sensitivity);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (!GameInput.UIBlocking)
            {
                Vector2 look = GameInput.Look * sensitivity;
                _yaw += look.x;
                _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);
            }

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 focus = target.position + targetOffset;
            Vector3 desired = focus - rot * Vector3.forward * distance;

            if (Physics.SphereCast(focus, 0.25f, desired - focus, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(target))
            {
                desired = focus + (desired - focus).normalized * Mathf.Max(hit.distance - 0.1f, 0.8f);
            }

            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSmooth * Time.deltaTime));
            transform.rotation = Quaternion.LookRotation(focus - transform.position);
        }
    }
}
