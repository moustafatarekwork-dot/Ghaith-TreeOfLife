using System;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>Level 6: the healed Tree of Life. Opens after every memory sign is read; E starts the finale.</summary>
    public class FinalTree : Interactable2D
    {
        public bool locked = true;
        public GameObject alertBubble;
        public event Action Celebrate;
        private bool _done;

        public override bool Active => isActiveAndEnabled && !_done;
        public override string Prompt => locked ? "شجرة الحياة.. اقرا كل الذكريات الأول" : "احتفل مع شجرة الحياة (E)";

        private void OnEnable() { if (!SidePlayer.Interactables.Contains(this)) SidePlayer.Interactables.Add(this); }
        private void OnDisable() => SidePlayer.Interactables.Remove(this);

        private void Update() { if (alertBubble) alertBubble.SetActive(!locked && !_done); }

        public override bool Interact(SidePlayer player)
        {
            if (locked) { player.Hint("لسه فيه ذكريات ما قريتهاش. ارجع شمال واقرا كل اللافتات."); return true; }
            _done = true;
            player.FaceTowards(transform.position);
            Celebrate?.Invoke();
            return true;
        }
    }
}
