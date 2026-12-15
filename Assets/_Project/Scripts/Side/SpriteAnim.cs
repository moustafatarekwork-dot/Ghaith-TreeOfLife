using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Frame-by-frame sprite animation for Ghaith's sprite sheets.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnim : MonoBehaviour
    {
        [Serializable]
        public class Clip
        {
            public string name;
            public float fps = 10f;
            public bool loop = true;
            public Sprite[] frames;
        }

        public List<Clip> clips = new List<Clip>();

        private SpriteRenderer _sr;
        private Clip _current;
        private float _time;
        private Action _onDone;
        private int _holdFrame = -1;

        public string Current => _current != null ? _current.name : "";
        public bool Finished { get; private set; }

        private void Awake() => _sr = GetComponent<SpriteRenderer>();

        public Clip Get(string name) => clips.Find(c => c.name == name);

        /// <summary>Play a clip. Restarting the same looping clip is ignored.</summary>
        public void Play(string name, Action onDone = null, bool restart = false)
        {
            var c = Get(name);
            if (c == null) return;
            if (c == _current && !restart && _holdFrame < 0) return;
            _current = c;
            _time = 0f;
            _holdFrame = -1;
            _onDone = onDone;
            Finished = false;
            Apply(0);
        }

        /// <summary>Show one frame of a clip without advancing (used for jump rise/apex/fall).</summary>
        public void Hold(string name, int frame)
        {
            var c = Get(name);
            if (c == null) return;
            _current = c;
            _holdFrame = Mathf.Clamp(frame, 0, c.frames.Length - 1);
            Apply(_holdFrame);
        }

        private void Update()
        {
            if (_current == null || _holdFrame >= 0 || Finished) return;
            _time += Time.deltaTime;
            int count = _current.frames.Length;
            int frame = Mathf.FloorToInt(_time * _current.fps);
            if (!_current.loop && frame >= count)
            {
                Apply(count - 1);
                Finished = true;
                var done = _onDone;
                _onDone = null;
                done?.Invoke();
                return;
            }
            Apply(frame % count);
        }

        private void Apply(int i)
        {
            if (_sr != null && _current.frames.Length > 0) _sr.sprite = _current.frames[i];
        }
    }
}
