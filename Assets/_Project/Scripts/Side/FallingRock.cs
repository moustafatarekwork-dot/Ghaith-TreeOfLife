using System.Collections;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>A loose rock in the ceiling: shakes when Ghaith walks under it, then falls. Resets after a while.</summary>
    public class FallingRock : MonoBehaviour
    {
        public Transform rock;
        public float triggerRange = 1.4f;
        public float groundY = 0f;
        public ParticleSystem dust;
        private Vector3 _home;
        private bool _active;
        private SidePlayer _player;

        private void Start() { _home = rock.localPosition; _player = FindAnyObjectByType<SidePlayer>(); }

        private void Update()
        {
            if (Ghaith.Core.GameInput.UIBlocking) return;
            if (_active || _player == null) return;
            if (Mathf.Abs(_player.transform.position.x - transform.position.x) < triggerRange && _player.transform.position.y < transform.position.y)
                StartCoroutine(Drop());
        }

        private IEnumerator Drop()
        {
            _active = true;
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                rock.localPosition = _home + new Vector3(Mathf.Sin(Time.time * 60f) * 0.05f, 0, 0);
                yield return null;
            }
            rock.localPosition = _home;
            float v = 0;
            bool hit = false;
            while (rock.position.y > groundY + 0.2f)
            {
                v += 30f * Time.deltaTime;
                rock.position += Vector3.down * v * Time.deltaTime;
                if (!hit && _player != null && Mathf.Abs(_player.transform.position.x - rock.position.x) < 0.55f
                    && rock.position.y > _player.transform.position.y && rock.position.y < _player.transform.position.y + 2.1f)
                {
                    hit = true;
                    _player.Hurt(rock.position);
                }
                yield return null;
            }
            if (dust) { dust.transform.position = rock.position; dust.Play(); }
            if (_player != null && Mathf.Abs(_player.transform.position.x - rock.position.x) < 9f) UI.AudioCue.Play(UI.AudioCue.Kind.Rock);
            rock.gameObject.SetActive(false);
            yield return new WaitForSeconds(2.5f);
            rock.localPosition = _home;
            rock.gameObject.SetActive(true);
            _active = false;
        }
    }
}
