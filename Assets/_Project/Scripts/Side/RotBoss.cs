using System;
using System.Collections;
using System.Collections.Generic;
using Ghaith.Core;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// The Rot Beast guarding the Tree of Life. It walks towards Ghaith, roars, then charges.
    /// After a charge it is dizzy for a moment: that is the only time a jump on its head hurts it.
    /// Three hits defeat it. Each hit wakes a small rot blob.
    /// </summary>
    public class RotBoss : MonoBehaviour
    {
        public float minX, maxX;
        public SpriteRenderer sr;
        public Sprite idleSprite, angrySprite, hurtSprite;
        public int hp = 3;
        public ParticleSystem hitFx, deathFx, dizzyFx;
        public List<RotSlime> minions = new List<RotSlime>();
        public bool awake;

        public bool Stunned { get; private set; }
        public bool Dead { get; private set; }
        public event Action<RotBoss> Hit, Defeated;

        private SidePlayer _player;
        private Vector3 _scale;
        private int _dir = -1;
        private float _hitCooldown;
        private bool _toldWait;
        private Coroutine _brain;

        private void Start()
        {
            _player = FindAnyObjectByType<SidePlayer>();
            _scale = sr.transform.localScale;
            foreach (var m in minions) m.gameObject.SetActive(false);
            _brain = StartCoroutine(Brain());
        }

        private void Face(int dir)
        {
            _dir = dir;
            sr.transform.localScale = new Vector3(Mathf.Abs(_scale.x) * (dir > 0 ? -1 : 1), _scale.y, 1);
        }

        private bool Paused => GameInput.UIBlocking || !awake;

        private IEnumerator Brain()
        {
            while (!Dead)
            {
                // walk towards Ghaith
                sr.sprite = idleSprite;
                for (float t = 0; t < 2.2f; t += Time.deltaTime)
                {
                    while (Paused) yield return null;
                    int d = _player.transform.position.x > transform.position.x ? 1 : -1;
                    Face(d);
                    Move(d * 1.3f);
                    yield return null;
                }
                // roar
                sr.sprite = angrySprite;
                AudioCue.Play(AudioCue.Kind.BossRoar);
                Vector3 home = sr.transform.localPosition;
                for (float t = 0; t < 0.8f; t += Time.deltaTime)
                {
                    while (Paused) yield return null;
                    sr.transform.localPosition = home + new Vector3(Mathf.Sin(Time.time * 50f) * 0.05f, 0, 0);
                    yield return null;
                }
                sr.transform.localPosition = home;
                // charge
                int cd = _player.transform.position.x > transform.position.x ? 1 : -1;
                Face(cd);
                AudioCue.Play(AudioCue.Kind.Whoosh);
                for (float t = 0; t < 1.3f; t += Time.deltaTime)
                {
                    while (Paused) yield return null;
                    if (!Move(cd * 7.5f)) break;
                    yield return null;
                }
                // dizzy
                Stunned = true;
                sr.sprite = idleSprite;
                sr.color = new Color(0.75f, 0.75f, 0.9f);
                if (dizzyFx) dizzyFx.Play();
                for (float t = 0; t < 2.2f && Stunned; t += Time.deltaTime)
                {
                    while (Paused) yield return null;
                    sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 6f) * 4f);
                    yield return null;
                }
                sr.transform.localRotation = Quaternion.identity;
                if (dizzyFx) dizzyFx.Stop();
                sr.color = Color.white;
                Stunned = false;
            }
        }

        /// <summary>Moves inside the arena; returns false when it hits the edge.</summary>
        private bool Move(float vx)
        {
            var p = transform.position;
            p.x += vx * Time.deltaTime;
            bool ok = p.x > minX && p.x < maxX;
            p.x = Mathf.Clamp(p.x, minX, maxX);
            transform.position = p;
            return ok;
        }

        private void OnTriggerEnter2D(Collider2D other) => Touch(other);
        private void OnTriggerStay2D(Collider2D other) => Touch(other);

        private void Touch(Collider2D other)
        {
            if (Dead || !awake) return;
            var pl = other.GetComponentInParent<SidePlayer>();
            if (pl == null) return;
            bool fromAbove = pl.Velocity.y < 0.5f && pl.transform.position.y > transform.position.y + 0.8f;
            if (fromAbove)
            {
                pl.Bounce(10f);
                if (Stunned && Time.time > _hitCooldown) TakeHit();
                else if (!Stunned && !_toldWait) { _toldWait = true; pl.Hint("جلده ناشف وهو صاحي! استنى لما يدوخ بعد الهجمة واقفز فوقه."); }
            }
            else if (!pl.Invulnerable) pl.Hurt(transform.position);
        }

        private void TakeHit()
        {
            _hitCooldown = Time.time + 0.6f;
            hp--;
            Stunned = false;
            if (hitFx) hitFx.Play();
            AudioCue.Play(AudioCue.Kind.BossHit);
            StartCoroutine(FlashHurt());
            int idx = 2 - hp;
            if (idx >= 0 && idx < minions.Count && hp > 0)
            {
                var m = minions[idx];
                m.transform.position = new Vector3(Mathf.Clamp(transform.position.x + (idx % 2 == 0 ? 2.5f : -2.5f), minX, maxX), 0, 0);
                m.minX = minX; m.maxX = maxX;
                m.gameObject.SetActive(true);
            }
            Hit?.Invoke(this);
            if (hp <= 0) StartCoroutine(Die());
        }

        private IEnumerator FlashHurt()
        {
            sr.sprite = hurtSprite;
            for (int i = 0; i < 6; i++) { sr.color = i % 2 == 0 ? new Color(1f, 0.5f, 0.5f) : Color.white; yield return new WaitForSeconds(0.08f); }
            sr.color = Color.white;
        }

        private IEnumerator Die()
        {
            Dead = true;
            if (_brain != null) StopCoroutine(_brain);
            if (deathFx) deathFx.Play();
            AudioCue.Play(AudioCue.Kind.Heal);
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            foreach (var m in minions) if (m != null && m.gameObject.activeSelf) m.gameObject.SetActive(false);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f)
            {
                sr.color = new Color(1f, 0.9f, 0.5f, 1f - t);
                sr.transform.localScale = _scale * (1f - t * 0.4f);
                yield return null;
            }
            sr.gameObject.SetActive(false);
            Defeated?.Invoke(this);
        }
    }
}
