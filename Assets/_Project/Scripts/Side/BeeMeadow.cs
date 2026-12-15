using System;
using System.Collections;
using Ghaith.Plants;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// A flower patch full of bees. Kids often think bees are pests: Ghaith inspects the patch,
    /// learns that bees carry pollen, and watches the flowers turn into fruit that gives seeds.
    /// </summary>
    public class BeeMeadow : Interactable2D
    {
        public PlantCase plantCase;
        public SpriteRenderer[] flowers;
        public Sprite fruitSprite;
        public Transform[] bees;
        public GameObject alertBubble;
        public ParticleSystem pollen;
        public int seedReward = 2;
        public bool locked = true;

        public bool Diagnosed { get; private set; }
        public bool Done { get; private set; }
        public event Action<BeeMeadow> OnDiagnosed;
        public event Action<BeeMeadow> OnPollinated;

        private Vector3[] _home;
        private bool _working;

        public override bool Active => base.Active && !locked && !Done && !_working;
        public override string Prompt => "اضغط 3 (العدسة) لفحص " + plantCase.plantName;

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        private void Start()
        {
            _home = new Vector3[bees.Length];
            for (int i = 0; i < bees.Length; i++) _home[i] = bees[i].localPosition;
        }

        private void Update()
        {
            if (_working || bees == null) return;
            for (int i = 0; i < bees.Length; i++)
            {
                float t = Time.time * (1.6f + i * 0.3f) + i * 2f;
                bees[i].localPosition = _home[i] + new Vector3(Mathf.Sin(t) * 0.35f, Mathf.Sin(t * 2.1f) * 0.15f, 0);
                var s = bees[i].localScale;
                s.x = Mathf.Abs(s.x) * (Mathf.Cos(t) >= 0 ? 1 : -1);
                bees[i].localScale = s;
            }
        }

        public override bool Interact(SidePlayer player)
        {
            player.Hint("استخدم العدسة (3) عشان تفهم النحل بيعمل إيه هنا.");
            return true;
        }

        public override bool UseTool(Tool tool, SidePlayer player)
        {
            player.FaceTowards(transform.position);
            if (tool != Tool.Magnifier)
            {
                player.Hint(tool switch
                {
                    Tool.Can => "الزهور مش عطشانة. خلينا نفهم الأول النحل بيعمل إيه.",
                    Tool.Shovel => "لو حفرنا هنا هنبوّظ الزهور! افحص بالعدسة الأول.",
                    Tool.Helpers => "استنى! مش كل حشرة ضارة. افحص الأول قبل ما تحكم.",
                    _ => "افحص الزهور والنحل بالعدسة الأول.",
                });
                return true;
            }
            player.PlayAction("scan", () => GameUI.Instance.ShowInspection(plantCase, ok =>
            {
                if (!ok) return;
                Diagnosed = true;
                if (alertBubble) alertBubble.SetActive(false);
                OnDiagnosed?.Invoke(this);
                StartCoroutine(Pollinate(player));
            }));
            return true;
        }

        private IEnumerator Pollinate(SidePlayer player)
        {
            _working = true;
            if (pollen) pollen.Play();
            // every bee visits each flower in turn
            for (int f = 0; f < flowers.Length; f++)
            {
                Vector3 target = flowers[f].transform.localPosition + Vector3.up * 0.7f;
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
                {
                    for (int i = 0; i < bees.Length; i++)
                    {
                        Vector3 off = new Vector3((i - 1) * 0.3f, Mathf.Sin(Time.time * 9f + i) * 0.1f, 0);
                        bees[i].localPosition = Vector3.Lerp(bees[i].localPosition, target + off, Time.deltaTime * 6f);
                    }
                    yield return null;
                }
                yield return Bloom(flowers[f]);
                AudioCue.Play(AudioCue.Kind.Correct);
            }
            ForestState.AddSeeds(seedReward);
            for (int i = 0; i < bees.Length; i++) _home[i] = bees[i].localPosition;
            _working = false;
            Done = true;
            player.PlayAction("celebrate", null);
            OnPollinated?.Invoke(this);
        }

        private IEnumerator Bloom(SpriteRenderer sr)
        {
            var ghost = new GameObject("fruit").AddComponent<SpriteRenderer>();
            ghost.transform.SetParent(sr.transform, false);
            ghost.sprite = fruitSprite;
            ghost.sharedMaterial = sr.sharedMaterial;
            ghost.sortingOrder = sr.sortingOrder + 1;
            ghost.flipX = sr.flipX;
            Vector3 s0 = sr.transform.localScale;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
            {
                ghost.color = new Color(1, 1, 1, t);
                sr.transform.localScale = s0 * (1f + Mathf.Sin(t * Mathf.PI) * 0.08f);
                yield return null;
            }
            sr.sprite = fruitSprite;
            sr.transform.localScale = s0;
            Destroy(ghost.gameObject);
        }
    }
}
