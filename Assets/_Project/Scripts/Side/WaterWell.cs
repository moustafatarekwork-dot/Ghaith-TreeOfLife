using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>An old well: press E (or use the watering can) to fill the can.</summary>
    public class WaterWell : Interactable2D
    {
        public int fillAmount = 3;
        public ParticleSystem splash;

        public override string Prompt => "اضغط E لملء الرشاشة من البير";

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        public override bool Interact(SidePlayer player) => Fill(player);

        public override bool UseTool(Tool tool, SidePlayer player)
        {
            if (tool == Tool.Can) return Fill(player);
            player.Hint("ده بير مياه. استخدم الرشاشة (1) أو اضغط E عشان تملاها.");
            return true;
        }

        private bool Fill(SidePlayer player)
        {
            if (ForestState.Water >= fillAmount) { player.Hint("الرشاشة مليانة خلاص."); return true; }
            player.FaceTowards(transform.position);
            player.PlayAction("collect", () =>
            {
                ForestState.AddWater(fillAmount - ForestState.Water);
                if (splash) splash.Play();
                UI.AudioCue.Play(UI.AudioCue.Kind.Correct);
                player.Hint("الرشاشة اتملت مياه!");
            });
            return true;
        }
    }
}
