using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ghaith.UI
{
    /// <summary>
    /// Game audio: background music per scene (with crossfade) and one-shot sound effects.
    /// Clips live in Resources/Audio/Music and Resources/Audio/Sfx and were generated
    /// procedurally (see Tools/audio/synth.py), so the project has no licensed audio.
    /// Volumes are stored in PlayerPrefs ("music_volume", "sfx_volume").
    /// </summary>
    public static class AudioCue
    {
        public enum Kind
        {
            Correct, Wrong, Reward,
            Jump, Land, Hurt,
            PickupSeed, PickupWater, PickupHelper,
            WaterPour, Dig, Scan,
            UiClick, Dialogue,
            Stomp, Poof, BossRoar, Whoosh, BossHit, Rock, Crumble,
            Heal, Portal, Checkpoint, LevelComplete, TreeAwake,
        }

        // file name and loudness for every effect (the synthesized files are normalised, so balance them here)
        private static readonly Dictionary<Kind, (string file, float vol, float pitchJitter)> Sfx = new()
        {
            { Kind.Correct, ("correct", 0.8f, 0f) },
            { Kind.Wrong, ("wrong", 0.7f, 0f) },
            { Kind.Reward, ("reward", 0.8f, 0f) },
            { Kind.Jump, ("jump", 0.35f, 0.06f) },
            { Kind.Land, ("land", 0.35f, 0.08f) },
            { Kind.Hurt, ("hurt", 0.55f, 0.04f) },
            { Kind.PickupSeed, ("pickup_seed", 0.85f, 0.04f) },
            { Kind.PickupWater, ("pickup_water", 0.75f, 0.05f) },
            { Kind.PickupHelper, ("pickup_helper", 0.7f, 0.06f) },
            { Kind.WaterPour, ("water_pour", 0.75f, 0f) },
            { Kind.Dig, ("dig", 0.85f, 0.04f) },
            { Kind.Scan, ("scan", 0.9f, 0f) },
            { Kind.UiClick, ("ui_click", 0.5f, 0.03f) },
            { Kind.Dialogue, ("dialogue", 0.45f, 0.05f) },
            { Kind.Stomp, ("stomp", 0.55f, 0.06f) },
            { Kind.Poof, ("poof", 0.9f, 0.05f) },
            { Kind.BossRoar, ("boss_roar", 0.75f, 0.04f) },
            { Kind.Whoosh, ("whoosh", 0.8f, 0.05f) },
            { Kind.BossHit, ("boss_hit", 0.9f, 0f) },
            { Kind.Rock, ("rock", 0.7f, 0.06f) },
            { Kind.Crumble, ("crumble", 0.8f, 0.06f) },
            { Kind.Heal, ("heal", 0.75f, 0f) },
            { Kind.Portal, ("portal", 0.75f, 0f) },
            { Kind.Checkpoint, ("checkpoint", 0.7f, 0f) },
            { Kind.LevelComplete, ("level_complete", 0.8f, 0f) },
            { Kind.TreeAwake, ("tree_awake", 0.85f, 0f) },
        };

        // which music track plays in which scene
        private static readonly Dictionary<string, string> SceneMusic = new()
        {
            { "00_MainMenu", "menu" },
            { "10_AncientForest", "forest" },
            { "11_ValleyOfPlants", "valley" },
            { "12_RootCave", "cave" },
            { "13_LittleFarmer", "farm" },
            { "14_TreeOfLife", "life" },
            { "15_RestoredWorld", "menu" },
        };

        public const float MusicLevel = 0.42f; // music sits under the effects

        private static Host _host;
        private static readonly Dictionary<string, AudioClip> Cache = new();

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("music_volume", 0.8f);
            set { PlayerPrefs.SetFloat("music_volume", Mathf.Clamp01(value)); if (_host) _host.ApplyVolume(); }
        }
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat("sfx_volume", 0.8f);
            set => PlayerPrefs.SetFloat("sfx_volume", Mathf.Clamp01(value));
        }
        public static string CurrentMusic => _host ? _host.current : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            Ensure();
            OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        private static void OnScene(Scene s, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (SceneMusic.TryGetValue(s.name, out var track)) PlayMusic(track, 1.2f);
        }

        private static void Ensure()
        {
            if (_host != null) return;
            var go = new GameObject("GameAudio");
            Object.DontDestroyOnLoad(go);
            _host = go.AddComponent<Host>();
            _host.Init();
        }

        private static AudioClip Load(string path)
        {
            if (Cache.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>(path);
            Cache[path] = c;
            return c;
        }

        public static void Play(Kind kind, float volumeScale = 1f)
        {
            Ensure();
            if (!Sfx.TryGetValue(kind, out var info)) return;
            var clip = Load("Audio/Sfx/" + info.file);
            if (clip == null) return;
            _host.PlaySfx(clip, info.vol * volumeScale * SfxVolume, 1f + Random.Range(-info.pitchJitter, info.pitchJitter));
        }

        /// <summary>Crossfade to a music track (file name in Resources/Audio/Music). Same track = no restart.</summary>
        public static void PlayMusic(string track, float fade = 1.5f)
        {
            Ensure();
            if (_host.current == track) return;
            var clip = Load("Audio/Music/" + track);
            if (clip == null) return;
            _host.CrossTo(track, clip, fade);
        }

        public static void StopMusic(float fade = 1f) { if (_host) _host.CrossTo(null, null, fade); }

        /// <summary>Dip the music (e.g. under a big moment), 1 = normal.</summary>
        public static void Duck(float level, float seconds) { if (_host) _host.Duck(level, seconds); }

        private class Host : MonoBehaviour
        {
            public string current;
            private AudioSource _a, _b, _sfx;
            private float _duck = 1f;
            private Coroutine _fade, _duckCo;

            public void Init()
            {
                _a = Make(true); _b = Make(true); _sfx = Make(false);
            }

            private AudioSource Make(bool loop)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.volume = 0f;
                if (!loop) s.volume = 1f;
                return s;
            }

            private float Target => MusicLevel * MusicVolume * _duck;
            public void ApplyVolume() { if (_a.isPlaying && _fade == null) _a.volume = Target; }

            public void PlaySfx(AudioClip clip, float vol, float pitch)
            {
                // pitch jitter needs its own voice; plain one-shots share the main one
                if (Mathf.Approximately(pitch, 1f)) { _sfx.PlayOneShot(clip, vol); return; }
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.pitch = pitch; s.spatialBlend = 0f;
                s.PlayOneShot(clip, vol);
                Destroy(s, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
            }

            public void CrossTo(string name, AudioClip clip, float fade)
            {
                current = name;
                if (_fade != null) StopCoroutine(_fade);
                _fade = StartCoroutine(Cross(clip, fade));
            }

            private IEnumerator Cross(AudioClip clip, float fade)
            {
                // _a is the live track; swap so the new one fades in on _b
                (_a, _b) = (_b, _a);
                if (clip != null) { _a.clip = clip; _a.volume = 0f; _a.Play(); }
                float aStart = _a.volume, bStart = _b.volume;
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.05f, fade))
                {
                    if (clip != null) _a.volume = Mathf.Lerp(aStart, Target, t);
                    _b.volume = Mathf.Lerp(bStart, 0f, t);
                    yield return null;
                }
                if (clip != null) _a.volume = Target;
                _b.Stop(); _b.volume = 0f;
                if (clip == null) { _a.Stop(); }
                _fade = null;
            }

            public void Duck(float level, float seconds)
            {
                if (_duckCo != null) StopCoroutine(_duckCo);
                _duckCo = StartCoroutine(DuckCo(level, seconds));
            }

            private IEnumerator DuckCo(float level, float seconds)
            {
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.4f) { _duck = Mathf.Lerp(_duck, level, t); ApplyVolume(); yield return null; }
                yield return new WaitForSecondsRealtime(seconds);
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.2f) { _duck = Mathf.Lerp(level, 1f, t); ApplyVolume(); yield return null; }
                _duck = 1f; ApplyVolume();
            }
        }
    }
}
