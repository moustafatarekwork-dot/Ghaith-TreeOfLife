using Ghaith.Core;
using UnityEngine;

namespace Ghaith.Player
{
    /// <summary>
    /// Third-person movement on top of Unity's CharacterController:
    /// camera-relative walk/run, jump, gravity, ground check and smooth turning.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6.5f;
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float turnSmoothTime = 0.1f;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Animator animator; // optional, for when real models arrive

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _turnVelocity;

        public float CurrentSpeed { get; private set; }
        public bool IsGrounded => _controller != null && _controller.isGrounded;

        public void SetCamera(Transform cam) => cameraTransform = cam;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            Vector2 input = GameInput.UIBlocking ? Vector2.zero : GameInput.Move;
            Vector3 move = Vector3.zero;

            if (input.sqrMagnitude > 0.01f)
            {
                Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
                Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
                forward.y = 0f; right.y = 0f;
                forward.Normalize(); right.Normalize();

                move = (forward * input.y + right * input.x).normalized;
                float targetAngle = Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg;
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, angle, 0f);
            }

            float speed = GameInput.Run ? runSpeed : walkSpeed;
            CurrentSpeed = move.magnitude * speed * input.magnitude;

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            if (_controller.isGrounded && !GameInput.UIBlocking && GameInput.JumpPressed && Time.frameCount != GameInput.UnblockedFrame)
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = move * CurrentSpeed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            if (animator != null)
            {
                animator.SetFloat("Speed", CurrentSpeed);
                animator.SetBool("Grounded", _controller.isGrounded);
            }
        }

        /// <summary>Teleport safely (CharacterController must be disabled while moving).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
        }
    }
}
