using System;
using System.Collections;
using System.Collections.Generic;
using Ghaith.Plants;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// A vegetable bed with tired soil. Inspect it, add compost (tool 5), sow a seed, water it,
    /// then protect it from grasshoppers while it grows: a grasshopper standing on it pauses the growth.
    /// </summary>
    public class FarmBed : Interactable2D
    {
        public enum Step { Diagnose, Compost, Seed, Water, Growing, Done }

        public PlantCase plantCase;
        public SpriteRenderer soil, plant;
        public GameObject compostLayer, alertBubble;
        public Sprite[] stages;
        public int compostNeeded = 2;
        public float stageTime = 2.2f;
        public List<HopperBug> hoppers = new List<HopperBug>();
        public ParticleSystem growBurst;
        public bool locked = true;

        public Step Current { get; private set; } = Step.Diagnose;
        public event Action<FarmBed> OnDiagnosed, OnComposted, OnSown, OnPestsArrive, OnGrown;

        private bool _toldEating;

        public override bool Active => base.Active && !locked && Current != Step.Growing && Current != Step.Done;
        public override string Prompt => Current switch
        {
            Step.Diagnose => "اضغط 3 (العدسة) لفحص " + plantCase.plantName,
            Step.Compost => "اضغط 5 (السماد) عشان تغذّي التربة",
            Step.Seed => "اضغط 4 (كيس البذور) عشان تزرع",
            _ => "اضغط 1 (الرشاشة) عشان تسقي البذرة",
        };

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        public override bool Interact(SidePlayer player) { player.Hint("استخدم الأدوات اللي تحت بالترتيب الصح."); return true; }

        public override bool UseTool(Tool tool, SidePlayer player)
        {
            player.FaceTowards(transform.position);
            switch (Current)
            {
                case Step.Diagnose:
                    if (tool != Tool.Magnifier) { player.Hint("استنى! افحص التربة الأول بالعدسة قبل أي حاجة."); return true; }
                    player.PlayAction("scan", () => GameUI.Instance.ShowInspection(plantCase, ok =>
                    {
                        if (!ok) return;
                        Current = Step.Compost;
                        if (alertBubble) alertBubble.SetActive(false);
                        OnDiagnosed?.Invoke(this);
                    }));
                    return true;
                case Step.Compost:
                    if (tool == Tool.Helpers)
                    {
                        if (ForestState.Helpers < compostNeeded) { player.Hint($"محتاجين {compostNeeded} شكاير سماد، ومعاك {ForestState.Helpers} بس. دوّر في المزرعة."); return true; }
                        ForestState.AddHelpers(-compostNeeded);
                        player.PlayAction("dig", () =>
                        {
                            Current = Step.Seed;
                            if (compostLayer) compostLayer.SetActive(true);
                            soil.color = Color.white;
                            OnComposted?.Invoke(this);
                        });
                    }
                    else if (tool == Tool.SeedBag) player.Hint("التربة تعبانة وفقيرة. البذرة مش هتلاقي أكل. حط السماد الأول.");
                    else if (tool == Tool.Can) player.Hint("المياه لوحدها مش هترجّع الغذا للتربة. محتاجين سماد.");
                    else player.Hint("التربة محتاجة سماد عضوي (زرار 5).");
                    return true;
                case Step.Seed:
                    if (tool == Tool.SeedBag)
                    {
                        if (ForestState.Seeds <= 0) { player.Hint("معاكش بذور! جمّعها من المزرعة."); return true; }
                        ForestState.AddSeeds(-1);
                        player.PlayAction("plant", () =>
                        {
                            Current = Step.Water;
                            plant.gameObject.SetActive(true);
                            plant.sprite = stages[0];
                            OnSown?.Invoke(this);
                        });
                    }
                    else player.Hint("التربة جاهزة. دلوقتي ازرع البذرة (زرار 4).");
                    return true;
                case Step.Water:
                    if (tool == Tool.Can)
                    {
                        if (ForestState.Water <= 0) { player.Hint("الرشاشة فاضية. املاها من البير."); return true; }
                        ForestState.AddWater(-1);
                        player.PlayAction("water", () => StartCoroutine(Grow(player)));
                    }
                    else player.Hint("البذرة اتزرعت. محتاجة مياه دلوقتي (زرار 1).");
                    return true;
            }
            return false;
        }

        private IEnumerator Grow(SidePlayer player)
        {
            Current = Step.Growing;
            foreach (var h in hoppers) { h.targetX = transform.position.x; h.Activate(); }
            OnPestsArrive?.Invoke(this);
            int idx = 1;
            float t = 0;
            Vector3 s0 = plant.transform.localScale;
            while (idx < stages.Length || hoppers.Exists(h => !h.Dead))
            {
                bool eaten = hoppers.Exists(h => h.Eating);
                if (eaten)
                {
                    plant.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 25f) * 4f);
                    if (!_toldEating) { _toldEating = true; player.Hint("الجراد بياكل الزرعة! اقفز فوقه عشان تبعده."); }
                }
                else
                {
                    plant.transform.localRotation = Quaternion.identity;
                    if (idx < stages.Length && !Ghaith.Core.GameInput.UIBlocking)
                    {
                        t += Time.deltaTime;
                        if (t > stageTime)
                        {
                            t = 0;
                            plant.sprite = stages[idx++];
                            AudioCue.Play(AudioCue.Kind.Correct);
                            plant.transform.localScale = s0 * 1.08f;
                        }
                    }
                }
                plant.transform.localScale = Vector3.Lerp(plant.transform.localScale, s0, Time.deltaTime * 6f);
                yield return null;
            }
            plant.transform.localRotation = Quaternion.identity;
            plant.transform.localScale = s0;
            Current = Step.Done;
            if (growBurst) growBurst.Play();
            player.PlayAction("celebrate", null);
            OnGrown?.Invoke(this);
        }
    }
}
