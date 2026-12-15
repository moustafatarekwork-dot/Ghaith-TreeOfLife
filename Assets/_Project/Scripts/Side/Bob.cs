using System;
using System.Collections;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Gentle up-and-down float for pickups and bubbles.</summary>
    public class Bob : MonoBehaviour
    {
        public float amplitude = 0.12f, speed = 2.4f;
        private Vector3 _base;
        private float _phase;
        private void Start() { _base = transform.localPosition; _phase = UnityEngine.Random.value * 6f; }
        private void Update() => transform.localPosition = _base + Vector3.up * Mathf.Sin(Time.time * speed + _phase) * amplitude;
    }
}
