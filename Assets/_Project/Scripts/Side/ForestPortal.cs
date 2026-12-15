using System;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>The ancient gate at the end of the forest. It lights up when the quest is done.</summary>
    public class ForestPortal : Interactable2D
    {
        public SpriteRenderer glow;
        public ParticleSystem sparkles;
        public bool open;

        public event Action Entered;

        public override bool Active => base.Active && open;
        public string promptText = "اضغط E لدخول البوابة القديمة";
        public override string Prompt => promptText;

        private float _k;

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        public void Open()
        {
            open = true;
            if (sparkles) sparkles.Play();
        }

        public override bool Interact(SidePlayer player)
        {
            UI.AudioCue.Play(UI.AudioCue.Kind.Portal);
            player.PlayAction("celebrate", () => Entered?.Invoke());
            return true;
        }

        private void Update()
        {
            _k = Mathf.MoveTowards(_k, open ? 1f : 0f, Time.deltaTime * 0.8f);
            if (glow) glow.color = new Color(1f, 1f, 1f, _k * (0.75f + Mathf.Sin(Time.time * 3f) * 0.25f));
        }
    }
}
