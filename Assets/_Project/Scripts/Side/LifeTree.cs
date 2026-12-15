using System;
using System.Collections;
using Ghaith.Plants;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// The giant Tree of Life. Inspect it, then plant the seeds collected on the journey (E):
    /// the seeds fly into the trunk as light and the tree wakes up in two stages.
    /// </summary>
    public class LifeTree : Interactable2D
    {
        public PlantCase plantCase;
        public SpriteRenderer body;
        public Sprite greenSprite, glowSprite;
        public SpriteRenderer[] seedOrbs;
        public ParticleSystem burst, leaves;
        public SpriteRenderer aura;
        public GameObject alertBubble;
        public bool locked = true;

        public bool Diagnosed { get; private set; }
        public bool Awake { get; private set; }
        public event Action<LifeTree> OnDiagnosed, OnAwake;
        private bool _busy;

        public override bool Active => base.Active && !locked && !Awake && !_busy;
        public override string Prompt => Diagnosed ? "اضغط E عشان تزرع بذور الرحلة في شجرة الحياة" : "اضغط 3 (العدسة) لفحص شجرة الحياة";

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        public override bool Interact(SidePlayer player)
        {
            if (!Diagnosed) { player.Hint("افحص الشجرة الأول بالعدسة (3)."); return true; }
            _busy = true;
            player.PlayAction("plant", () => StartCoroutine(Wake(player)));
            return true;
        }

        public override bool UseTool(Tool tool, SidePlayer player)
        {
            player.FaceTowards(transform.position);
            if (Diagnosed) { player.Hint("الشجرة مستنية البذور. اضغط E."); return true; }
            if (tool != Tool.Magnifier) { player.Hint("حتى شجرة الحياة لازم نفحصها الأول. استخدم العدسة."); return true; }
            player.PlayAction("scan", () => GameUI.Instance.ShowInspection(plantCase, ok =>
            {
                if (!ok) return;
                Diagnosed = true;
                if (alertBubble) alertBubble.SetActive(false);
                OnDiagnosed?.Invoke(this);
            }));
            return true;
        }

        private IEnumerator Wake(SidePlayer player)
        {
            Vector3 target = body.transform.position + Vector3.up * 2.2f;
            for (int i = 0; i < seedOrbs.Length; i++)
            {
                var o = seedOrbs[i];
                o.gameObject.SetActive(true);
                o.transform.position = player.transform.position + Vector3.up * 1.2f;
                Vector3 a = o.transform.position;
                Vector3 mid = (a + target) / 2f + Vector3.up * 2f;
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
                {
                    Vector3 p = Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, target, t), t);
                    o.transform.position = p;
                    yield return null;
                }
                o.gameObject.SetActive(false);
                AudioCue.Play(AudioCue.Kind.Correct);
                if (burst) burst.Play();
            }
            AudioCue.Play(AudioCue.Kind.TreeAwake);
            AudioCue.Duck(0.25f, 3f);
            yield return Crossfade(greenSprite, 1.2f);
            yield return new WaitForSeconds(0.4f);
            if (glowSprite != greenSprite) yield return Crossfade(glowSprite, 1.2f);
            if (aura)
            {
                aura.gameObject.SetActive(true);
                Color a = aura.color;
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.5f) { aura.color = new Color(a.r, a.g, a.b, a.a * t); yield return null; }
            }
            if (leaves) leaves.Play();
            Awake = true;
            _busy = false;
            player.PlayAction("celebrate", null);
            OnAwake?.Invoke(this);
        }

        private IEnumerator Crossfade(Sprite to, float dur)
        {
            var ghost = new GameObject("fade").AddComponent<SpriteRenderer>();
            ghost.transform.SetParent(body.transform, false);
            ghost.sprite = to;
            ghost.sharedMaterial = body.sharedMaterial;
            ghost.sortingOrder = body.sortingOrder + 1;
            Color c = body.color;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                ghost.color = new Color(1, 1, 1, t);
                body.color = new Color(Mathf.Lerp(c.r, 1, t), Mathf.Lerp(c.g, 1, t), Mathf.Lerp(c.b, 1, t), 1);
                yield return null;
            }
            body.sprite = to;
            body.color = Color.white;
            Destroy(ghost.gameObject);
        }
    }
}
