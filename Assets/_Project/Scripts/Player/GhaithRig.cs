using UnityEngine;

namespace Ghaith.Player
{
    /// <summary>
    /// Procedural animation for the built-in Ghaith model (legs, arms, head, sprout, blinking).
    /// When a rigged model (e.g. from Meshy/Mixamo) replaces it, the Animator on that model is used instead.
    /// </summary>
    public class GhaithRig : MonoBehaviour
    {
        public Transform body;
        public Transform head;
        public Transform sprout;
        public Transform legL, legR, armL, armR;
        public Transform eyes;
        public PlayerController player; // optional; when null the rig idles (menu / cutscenes)
        public bool wave;

        private float _phase;
        private float _blinkTimer = 2f;
        private float _blink;
        private Vector3 _bodyBase;
        private float _sproutVel, _sproutAngle;
        private float _lastYaw;

        private void Awake()
        {
            if (body != null) _bodyBase = body.localPosition;
            _lastYaw = transform.eulerAngles.y;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float speed = player != null ? player.CurrentSpeed : 0f;
            bool grounded = player == null || player.IsGrounded;
            float move = Mathf.Clamp01(speed / 6f);

            _phase += dt * Mathf.Lerp(2f, 13f, move);
            float swing = Mathf.Sin(_phase);

            float legAmp = grounded ? Mathf.Lerp(0f, 40f, Mathf.Clamp01(speed / 3f)) : 0f;
            float armAmp = Mathf.Lerp(4f, 35f, Mathf.Clamp01(speed / 3f));

            if (legL) legL.localRotation = Quaternion.Euler(grounded ? swing * legAmp : -35f, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(grounded ? -swing * legAmp : 20f, 0, 0);

            float idleSway = Mathf.Sin(Time.time * 1.6f) * 4f;
            if (armL) armL.localRotation = Quaternion.Euler(-swing * armAmp, 0, -12f - idleSway * 0.5f + (grounded ? 0 : -60f));
            if (armR)
            {
                if (wave && speed < 0.1f)
                    armR.localRotation = Quaternion.Euler(0, 0, 150f + Mathf.Sin(Time.time * 8f) * 18f);
                else
                    armR.localRotation = Quaternion.Euler(swing * armAmp, 0, 12f + idleSway * 0.5f + (grounded ? 0 : 60f));
            }

            if (body != null)
            {
                float bob = speed > 0.1f ? Mathf.Abs(Mathf.Cos(_phase)) * 0.06f : Mathf.Sin(Time.time * 2f) * 0.015f;
                body.localPosition = _bodyBase + Vector3.up * bob;
                float lean = Mathf.Lerp(0f, 8f, move);
                body.localRotation = Quaternion.Euler(lean, 0, Mathf.Cos(_phase) * 2f * move);
            }

            // turning makes the sprout wobble like a spring
            float yaw = transform.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(_lastYaw, yaw);
            _lastYaw = yaw;
            float target = -yawDelta * 2f + Mathf.Sin(Time.time * 2.3f) * 5f - move * 12f;
            _sproutVel += (target - _sproutAngle) * 60f * dt;
            _sproutVel *= Mathf.Exp(-6f * dt);
            _sproutAngle += _sproutVel * dt;
            if (sprout) sprout.localRotation = Quaternion.Euler(_sproutAngle * 0.4f, 0, _sproutAngle);

            if (head) head.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 2f, Mathf.Sin(Time.time * 0.7f) * 4f * (1 - move), 0);

            // blink
            _blinkTimer -= dt;
            if (_blinkTimer <= 0f) { _blink = 1f; _blinkTimer = Random.Range(2.5f, 5f); }
            _blink = Mathf.MoveTowards(_blink, 0f, dt * 7f);
            if (eyes) eyes.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.15f, Mathf.Sin(_blink * Mathf.PI)), 1f);
        }
    }
}
