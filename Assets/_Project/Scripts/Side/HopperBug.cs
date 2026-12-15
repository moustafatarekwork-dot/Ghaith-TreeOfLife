using System;
using Ghaith.Core;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// A grasshopper that hops towards a crop and eats it while it stands there.
    /// Jump on it to chase it away; touching it from the side costs a life leaf.
    /// </summary>
    public class HopperBug : MonoBehaviour
    {
        public Transform visual;
        public float targetX;
        public float groundY;
        public float hopInterval = 0.8f, hopSpeed = 2.4f, hopPower = 6.5f;
        public ParticleSystem pop;
        public bool Dead { get; private set; }
        public bool Eating { get; private set; }
        public bool Active { get; private set; }
        public event Action<HopperBug> Defeated;

        private float _vy, _nextHop, _dir;
        private bool _air;
        private Vector3 _scale;

        private void Awake() { _scale = visual.localScale; }

        public void Activate()
        {
            gameObject.SetActive(true);
            Active = true;
            _nextHop = Time.time + UnityEngine.Random.Range(0.2f, 0.8f);
        }

        private void Update()
        {
            if (Dead || !Active || GameInput.UIBlocking) return;
            var p = transform.position;
            if (!_air && Mathf.Abs(p.x - targetX) < 0.5f)
            {
                Eating = true;
                visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 20f) * 6f);
                return;
            }
            Eating = false;
            visual.localRotation = Quaternion.identity;
            if (!_air && Time.time > _nextHop)
            {
                _air = true; _vy = hopPower; _dir = Mathf.Sign(targetX - p.x);
                visual.localScale = new Vector3(Mathf.Abs(_scale.x) * (_dir > 0 ? 1 : -1), _scale.y, 1);
            }
            if (_air)
            {
                p.x += _dir * hopSpeed * Time.deltaTime;
                _vy -= 22f * Time.deltaTime;
                p.y += _vy * Time.deltaTime;
                if (p.y <= groundY) { p.y = groundY; _air = false; _nextHop = Time.time + hopInterval; }
                transform.position = p;
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => Touch(other);
        private void OnTriggerStay2D(Collider2D other) => Touch(other);

        private void Touch(Collider2D other)
        {
            if (Dead || !Active) return;
            var pl = other.GetComponentInParent<SidePlayer>();
            if (pl == null) return;
            bool fromAbove = pl.Velocity.y < 0.5f && pl.transform.position.y > transform.position.y + 0.25f;
            if (fromAbove)
            {
                Dead = true; Eating = false;
                pl.Bounce(8.5f);
                if (pop) pop.Play();
                AudioCue.Play(AudioCue.Kind.Poof);
                foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
                visual.gameObject.SetActive(false);
                Defeated?.Invoke(this);
            }
            else if (!pl.Invulnerable) pl.Hurt(transform.position);
        }
    }
}
