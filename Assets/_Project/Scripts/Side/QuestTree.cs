using System;
using System.Collections;
using Ghaith.Plants;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// A sick tree in the forest. Ghaith inspects it with the magnifier, answers what's wrong,
    /// then applies the right treatment with the right tool. Wrong tools get an explanation.
    /// </summary>
    public class QuestTree : Interactable2D
    {
        public enum Problem { Thirsty, Overwatered, Pests, RootRot, Compacted }
        public int guards;                       // enemies that must be defeated before Ghaith can work here
        private bool _loosened;
        public int helpersNeeded = 3;

        public PlantCase plantCase;
        public Problem problem;
        public SpriteRenderer body;
        public Sprite sickSprite, recoveringSprite, healthySprite;
        public GameObject alertBubble;
        public SpriteRenderer puddle;          // overwatered case
        public ParticleSystem healBurst;
        public GameObject bugs;                // pest case: crawling bugs hidden when healed
        public bool locked = true;

        public bool Diagnosed { get; private set; }
        public bool Healed { get; private set; }
        public event Action<QuestTree> OnDiagnosed;
        public event Action<QuestTree> OnHealed;
        public event Action<QuestTree> OnLoosened;

        public override bool Active => base.Active && !Healed && !locked;

        public override string Prompt => !Diagnosed
            ? "اضغط 3 (العدسة) لفحص " + plantCase.plantName
            : problem == Problem.Thirsty ? "اضغط 1 (الرشاشة) لري الشجرة"
            : problem == Problem.Overwatered ? "اضغط 2 (الجاروف) لحفر مجرى للمياه"
            : problem == Problem.RootRot ? "اضغط 2 (الجاروف) لقص الجذور العفنة وتصريف المياه"
            : problem == Problem.Compacted ? (_loosened ? "اضغط 5 (الديدان) عشان تطلقها في التربة" : "اضغط 2 (الجاروف) لتفكيك التربة")
            : "اضغط 5 (الدعسوقات) عشان تطلقها على الشجرة";

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        public override bool Interact(SidePlayer player)
        {
            player.Hint(Diagnosed ? "اختار الأداة الصح من الشريط اللي تحت." : "استخدم العدسة (3) عشان تفحص الأوراق والتربة.");
            return true;
        }

        public override bool UseTool(Tool tool, SidePlayer player)
        {
            player.FaceTowards(transform.position);
            if (guards > 0)
            {
                player.Hint("فيه مخلوقات عفن بتحرس المكان! اقفز فوقهم الأول.");
                return true;
            }
            if (!Diagnosed)
            {
                if (tool != Tool.Magnifier)
                {
                    player.Hint("استنى! لازم نفحص الشجرة الأول قبل ما نعالجها. استخدم العدسة.");
                    return true;
                }
                player.PlayAction("scan", () => GameUI.Instance.ShowInspection(plantCase, ok =>
                {
                    if (!ok) return;
                    Diagnosed = true;
                    if (alertBubble) alertBubble.SetActive(false);
                    OnDiagnosed?.Invoke(this);
                }));
                return true;
            }

            if (problem == Problem.Thirsty)
            {
                if (tool == Tool.Can)
                {
                    if (ForestState.Water <= 0) { player.Hint("الرشاشة فاضية! املاها من البير اللي قدام."); return true; }
                    ForestState.AddWater(-1);
                    player.PlayAction("water", () => StartCoroutine(Heal()));
                }
                else if (tool == Tool.Shovel) player.Hint("التربة ناشفة ومشققة.. الحفر مش هيرويها. الشجرة محتاجة مياه.");
                else player.Hint("فحصناها خلاص. الشجرة عطشانة، محتاجة الرشاشة.");
                return true;
            }

            if (problem == Problem.RootRot)
            {
                if (tool == Tool.Shovel) player.PlayAction("dig", () => StartCoroutine(Heal()));
                else if (tool == Tool.Can) player.Hint("لا! الجذور غرقانة وعفنت من كتر المياه. المياه هتزوّد العفن.");
                else if (tool == Tool.Helpers) player.Hint("الديدان مش هتعالج العفن. لازم نشيل الجزء العفن ونصرّف المياه الأول.");
                else player.Hint("فحصناها خلاص. محتاجين الجاروف نشيل العفن ونعمل مجرى للمياه.");
                return true;
            }

            if (problem == Problem.Compacted)
            {
                if (!_loosened)
                {
                    if (tool == Tool.Shovel)
                        player.PlayAction("dig", () => { _loosened = true; OnLoosened?.Invoke(this); StartCoroutine(Crossfade(recoveringSprite, 0.6f)); player.Hint("التربة اتفككت! دلوقتي الديدان تقدر تعيش فيها وتعمل أنفاق للهوا."); });
                    else if (tool == Tool.Can) player.Hint("المياه هتتزحلق فوق التربة الناشفة دي ومش هتوصل للجذور. فكّكها الأول.");
                    else if (tool == Tool.Helpers) player.Hint("الديدان مش هتقدر تدخل التربة وهي ناشفة كده. فكّكها بالجاروف الأول.");
                    else player.Hint("التربة مضغوطة زي الحجر. فكّكها بالجاروف.");
                    return true;
                }
                if (tool == Tool.Helpers)
                {
                    if (ForestState.Helpers < helpersNeeded)
                    {
                        player.Hint($"محتاجين {helpersNeeded} ديدان، ومعاك {ForestState.Helpers} بس. دوّر على الباقي في الكهف.");
                        return true;
                    }
                    ForestState.AddHelpers(-helpersNeeded);
                    player.PlayAction("collect", () => StartCoroutine(Heal()));
                }
                else player.Hint("التربة اتفككت. دلوقتي أطلق الديدان (5) عشان تحافظ عليها مفككة وغنية.");
                return true;
            }

            if (problem == Problem.Pests)
            {
                if (tool == Tool.Helpers)
                {
                    if (ForestState.Helpers < helpersNeeded)
                    {
                        player.Hint($"محتاجين {helpersNeeded} دعسوقات، ومعاك {ForestState.Helpers} بس. دوّر على الباقي في الوادي.");
                        return true;
                    }
                    ForestState.AddHelpers(-helpersNeeded);
                    player.PlayAction("collect", () => StartCoroutine(Heal()));
                }
                else if (tool == Tool.Can) player.Hint("المياه مش هتمشّي الحشرات. الشجرة مش عطشانة، دي بتتاكل!");
                else if (tool == Tool.Shovel) player.Hint("المشكلة في الأوراق مش في التربة. الحشرات قاعدة على الأوراق.");
                else player.Hint("فحصناها خلاص. محتاجين حشرات نافعة تاكل المن: الدعسوقات!");
                return true;
            }

            // overwatered
            if (tool == Tool.Shovel) player.PlayAction("dig", () => StartCoroutine(Heal()));
            else if (tool == Tool.Can) player.Hint("لا! الأرض غرقانة مياه أصلًا. المياه الزيادة بتخنق الجذور.");
            else player.Hint("المشكلة إن المياه واقفة حوالين الشجرة. احفر مجرى يصرّفها.");
            return true;
        }

        private IEnumerator Heal()
        {
            Healed = true;
            if (healBurst) healBurst.Play();
            if (bugs) StartCoroutine(FadeOut(bugs));
            UI.AudioCue.Play(UI.AudioCue.Kind.Heal);
            yield return Crossfade(recoveringSprite, 0.6f);
            if (puddle)
            {
                Color c0 = puddle.color;
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
                {
                    puddle.color = new Color(c0.r, c0.g, c0.b, c0.a * (1f - t));
                    yield return null;
                }
                puddle.gameObject.SetActive(false);
            }
            yield return new WaitForSeconds(0.4f);
            yield return Crossfade(healthySprite, 0.8f);
            OnHealed?.Invoke(this);
        }

        private static IEnumerator FadeOut(GameObject go)
        {
            var srs = go.GetComponentsInChildren<SpriteRenderer>();
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
            {
                foreach (var r in srs) { var c = r.color; c.a = 1f - t; r.color = c; }
                go.transform.position += Vector3.up * Time.deltaTime * 0.6f;
                yield return null;
            }
            go.SetActive(false);
        }

        private IEnumerator Crossfade(Sprite to, float dur)
        {
            if (to == null || body == null) yield break;
            var ghost = new GameObject("fade").AddComponent<SpriteRenderer>();
            ghost.transform.SetParent(body.transform, false);
            ghost.sprite = to;
            ghost.sortingOrder = body.sortingOrder + 1;
            ghost.color = new Color(1, 1, 1, 0);
            Vector3 s0 = body.transform.localScale;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                ghost.color = new Color(1, 1, 1, t);
                body.transform.localScale = s0 * (1f + Mathf.Sin(t * Mathf.PI) * 0.04f);
                yield return null;
            }
            body.sprite = to;
            body.transform.localScale = s0;
            Destroy(ghost.gameObject);
        }
    }
}
