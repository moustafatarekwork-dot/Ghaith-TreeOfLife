using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghaith.World
{
    /// <summary>
    /// A set of material slots that start "dry" and turn green when the area is restored.
    /// Uses per-slot MaterialPropertyBlocks so shared materials are never modified.
    /// Also grows hidden objects (flowers, grass) from zero scale.
    /// </summary>
    public class RestorableGroup : MonoBehaviour
    {
        [Serializable]
        public class Slot
        {
            public Renderer renderer;
            public int materialIndex;
            public Color dry;
            public Color healthy;
        }

        public List<Slot> slots = new List<Slot>();
        public List<Transform> growOnRestore = new List<Transform>();
        public float duration = 4f;

        private float _t = -1f;
        private MaterialPropertyBlock _mpb;
        private readonly List<Vector3> _growScales = new List<Vector3>();

        public bool Restoring => _t >= 0f;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            foreach (var g in growOnRestore)
            {
                _growScales.Add(g != null ? g.localScale : Vector3.one);
                if (g != null) { g.localScale = Vector3.zero; g.gameObject.SetActive(false); }
            }
            Apply(0f);
        }

        public void Restore()
        {
            if (_t < 0f) _t = 0f;
            for (int i = 0; i < growOnRestore.Count; i++)
                if (growOnRestore[i] != null) growOnRestore[i].gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_t < 0f || _t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.deltaTime / duration);
            Apply(Mathf.SmoothStep(0f, 1f, _t));
        }

        private void Apply(float k)
        {
            foreach (var s in slots)
            {
                if (s.renderer == null) continue;
                s.renderer.GetPropertyBlock(_mpb, s.materialIndex);
                _mpb.SetColor("_BaseColor", Color.Lerp(s.dry, s.healthy, k));
                s.renderer.SetPropertyBlock(_mpb, s.materialIndex);
            }
            for (int i = 0; i < growOnRestore.Count; i++)
            {
                var g = growOnRestore[i];
                if (g == null) continue;
                // staggered pop-in so flowers appear in a wave
                float local = Mathf.Clamp01(k * 1.6f - (i % 7) * 0.08f);
                float pop = local <= 0f ? 0f : 1f + Mathf.Sin(local * Mathf.PI) * 0.25f * (1f - local);
                g.localScale = _growScales[i] * (local >= 1f ? 1f : pop * local);
            }
        }
    }
}
