using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Holds the "sick" colours of the world and brings them back to life step by step.</summary>
    public class Corruption : MonoBehaviour
    {
        public Transform[] roots;
        [Range(0, 1)] public float level;
        private readonly List<(SpriteRenderer sr, Color sick)> _items = new List<(SpriteRenderer, Color)>();

        private void Start()
        {
            foreach (var r in roots)
                if (r != null)
                    foreach (var sr in r.GetComponentsInChildren<SpriteRenderer>(true)) _items.Add((sr, sr.color));
        }

        public void HealTo(float target, float seconds = 2.5f) { StopAllCoroutines(); StartCoroutine(Lerp(target, seconds)); }

        private IEnumerator Lerp(float target, float seconds)
        {
            float from = level;
            for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
            {
                Apply(Mathf.Lerp(from, target, Mathf.SmoothStep(0, 1, t)));
                yield return null;
            }
            Apply(target);
        }

        private void Apply(float k)
        {
            level = k;
            foreach (var (sr, sick) in _items)
                if (sr != null) sr.color = new Color(Mathf.Lerp(sick.r, 1f, k), Mathf.Lerp(sick.g, 1f, k), Mathf.Lerp(sick.b, 1f, k), sr.color.a);
        }
    }
}
