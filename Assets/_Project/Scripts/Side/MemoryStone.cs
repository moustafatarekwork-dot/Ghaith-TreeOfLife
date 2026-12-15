using System;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Level 6 (ending): a sign next to a healed plant from one of the earlier levels.
    /// E opens a card that recaps what that level taught.
    /// </summary>
    public class MemoryStone : Interactable2D
    {
        [TextArea] public string title;
        [TextArea] public string body;
        public GameObject alertBubble;
        public ParticleSystem sparkle;

        public bool Read { get; private set; }
        public event Action<MemoryStone> OnRead;

        public override string Prompt => Read ? "اقرا الذكرى تاني (E)" : "اقرا ذكرى المرحلة (E)";

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        public override bool Interact(SidePlayer player)
        {
            player.FaceTowards(transform.position);
            if (sparkle) sparkle.Play();
            GameUI.Instance.ShowReward(title, body, () =>
            {
                if (Read) return;
                Read = true;
                if (alertBubble) alertBubble.SetActive(false);
                OnRead?.Invoke(this);
            });
            return true;
        }
    }
}
