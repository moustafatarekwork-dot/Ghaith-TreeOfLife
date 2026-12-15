using System.Collections;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>A cracked ledge that shakes and falls shortly after Ghaith lands on it, then grows back.</summary>
    public class CrumblePlatform : MonoBehaviour
    {
        public float delay = 0.55f;
        public float respawn = 3f;
        private Vector3 _home;
        private bool _falling;
        private Collider2D _col;
        private SpriteRenderer _sr;

        private void Start() { _home = transform.position; _col = GetComponent<Collider2D>(); _sr = GetComponent<SpriteRenderer>(); }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (_falling || c.collider.GetComponentInParent<SidePlayer>() == null) return;
            if (c.transform.position.y < transform.position.y - 0.1f) return;
            StartCoroutine(Crumble());
        }

        private IEnumerator Crumble()
        {
            _falling = true;
            UI.AudioCue.Play(UI.AudioCue.Kind.Crumble);
            for (float t = 0; t < delay; t += Time.deltaTime)
            {
                transform.position = _home + new Vector3(Mathf.Sin(Time.time * 70f) * 0.04f, 0, 0);
                yield return null;
            }
            _col.enabled = false;
            float v = 0;
            for (float t = 0; t < 0.8f; t += Time.deltaTime)
            {
                v += 20f * Time.deltaTime;
                transform.position += Vector3.down * v * Time.deltaTime;
                _sr.color = new Color(1, 1, 1, 1f - t / 0.8f);
                yield return null;
            }
            yield return new WaitForSeconds(respawn);
            transform.position = _home;
            _col.enabled = true;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.4f) { _sr.color = new Color(1, 1, 1, t); yield return null; }
            _sr.color = Color.white;
            _falling = false;
        }
    }
}
