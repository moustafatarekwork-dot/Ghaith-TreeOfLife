using System;
using System.Collections;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Prepared soil where Ghaith plants a new tree in the right order:
    /// dig a hole (shovel) → plant a seed (seed bag) → water it (can). Then it grows through its stages.
    /// </summary>
    public class PlantingPlot : Interactable2D
    {
        public enum Step { Dig, Plant, Water, Growing, Done }

        public SpriteRenderer plant;          // shows seed → sprout → seedling → young → mature
        public Sprite[] growthStages;
        public SpriteRenderer hole;
        public ParticleSystem growBurst;
        public bool locked = true;

        public Step Current { get; private set; } = Step.Dig;
        public event Action<PlantingPlot> OnStep;
        public event Action<PlantingPlot> OnGrown;

        public override bool Active => base.Active && !locked && Current != Step.Growing && Current != Step.Done;

        public override string Prompt => Current switch
        {
            Step.Dig => "اضغط 2 (الجاروف) لحفر جورة",
            Step.Plant => "اضغط 4 (كيس البذور) لزراعة بذرة",
            _ => "اضغط 1 (الرشاشة) لري البذرة",
        };

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        public override bool Interact(SidePlayer player)
        {
            player.Hint("الزراعة ليها ترتيب: نحفر، وبعدين نزرع البذرة، وبعدين نسقي.");
            return true;
        }

        public override bool UseTool(Tool tool, SidePlayer player)
        {
            player.FaceTowards(transform.position);
            switch (Current)
            {
                case Step.Dig:
                    if (tool != Tool.Shovel) { player.Hint("الأول لازم نحفر جورة في التربة بالجاروف."); return true; }
                    player.PlayAction("dig", () => { if (hole) hole.gameObject.SetActive(true); Advance(Step.Plant); });
                    return true;
                case Step.Plant:
                    if (tool == Tool.Can) { player.Hint("لسه مزرعناش البذرة! الري بييجي بعد الزراعة."); return true; }
                    if (tool != Tool.SeedBag) { player.Hint("الجورة جاهزة. حط فيها بذرة من كيس البذور."); return true; }
                    if (ForestState.Seeds <= 0) { player.Hint("معاكش بذور! ارجع جمّع البذور الدهبي."); return true; }
                    ForestState.AddSeeds(-1);
                    player.PlayAction("plant", () => { ShowStage(0); Advance(Step.Water); });
                    return true;
                case Step.Water:
                    if (tool != Tool.Can) { player.Hint("البذرة اتزرعت. محتاجة شوية مياه عشان تنبت."); return true; }
                    if (ForestState.Water <= 0) { player.Hint("الرشاشة فاضية. املاها من البير."); return true; }
                    ForestState.AddWater(-1);
                    player.PlayAction("water", () => { Advance(Step.Growing); StartCoroutine(Grow(player)); });
                    return true;
            }
            return false;
        }

        private void Advance(Step s)
        {
            Current = s;
            OnStep?.Invoke(this);
        }

        private void ShowStage(int i)
        {
            if (plant == null || growthStages == null || i >= growthStages.Length) return;
            plant.gameObject.SetActive(true);
            plant.sprite = growthStages[i];
        }

        private IEnumerator Grow(SidePlayer player)
        {
            if (hole) hole.gameObject.SetActive(false);
            for (int i = 1; i < growthStages.Length; i++)
            {
                yield return new WaitForSeconds(0.9f);
                if (growBurst) growBurst.Play();
                Vector3 s = plant.transform.localScale;
                ShowStage(i);
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
                {
                    plant.transform.localScale = s * (0.85f + 0.15f * t + Mathf.Sin(t * Mathf.PI) * 0.08f);
                    yield return null;
                }
                plant.transform.localScale = s;
                UI.AudioCue.Play(UI.AudioCue.Kind.Correct);
            }
            Current = Step.Done;
            player.PlayAction("celebrate", null);
            OnGrown?.Invoke(this);
        }
    }
}
