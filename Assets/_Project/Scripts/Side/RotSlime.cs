using System;
using System.Collections;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// A rot-fungus blob that patrols between two points. Jump on its head to pop it into harmless spores;
    /// touching it from the side costs a life leaf.
    /// </summary>
    public class RotSlime : MonoBehaviour
    {
        public float minX, maxX;
        public float speed = 1.4f;
        public Transform visual;
        public ParticleSystem pop;
        public event Action<RotSlime> Defeated;
        public bool Dead { get; private set; }

        private int _dir = 1;
        private Vector3 _baseScale;

        private void Start() { _baseScale = visual.localScale; }

        private void Update()
        {
            if (Dead || Ghaith.Core.GameInput.UIBlocking) return;
            var p = transform.position;
            p.x += _dir * speed * Time.deltaTime;
            if (p.x > maxX) { p.x = maxX; _dir = -1; }
            if (p.x < minX) { p.x = minX; _dir = 1; }
            transform.position = p;
            float w = Mathf.Sin(Time.time * 8f);
            visual.localScale = new Vector3(_baseScale.x * (1f + w * 0.06f) * (_dir > 0 ? -1 : 1), _baseScale.y * (1f - w * 0.06f), 1f);
        }

        private void OnTriggerEnter2D(Collider2D other) => Touch(other);
        private void OnTriggerStay2D(Collider2D other) => Touch(other);

        private void Touch(Collider2D other)
        {
            if (Dead) return;
            var pl = other.GetComponentInParent<SidePlayer>();
            if (pl == null) return;
            bool fromAbove = pl.Velocity.y < 0.5f && pl.transform.position.y > transform.position.y + 0.3f;
            if (fromAbove)
            {
                pl.Bounce(9f);
                StartCoroutine(Die());
            }
            else if (!pl.Invulnerable) pl.Hurt(transform.position);
        }

        private IEnumerator Die()
        {
            Dead = true;
            if (pop) pop.Play();
            AudioCue.Play(AudioCue.Kind.Poof);
            Defeated?.Invoke(this);
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            var sr = visual.GetComponent<SpriteRenderer>();
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                visual.localScale = new Vector3(_baseScale.x * (1f + t * 0.6f), _baseScale.y * (1f - t * 0.85f), 1f);
                if (sr) sr.color = new Color(1, 1, 1, 1f - t);
                yield return null;
            }
            visual.gameObject.SetActive(false);
        }
    }
}
