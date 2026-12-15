using UnityEngine;

namespace Ghaith.Interaction
{
    /// <summary>Anything the player can press E on: plants, Ghaith, seeds, tools.</summary>
    public interface IInteractable
    {
        /// <summary>Arabic prompt shown at the bottom of the screen, e.g. "افحص النبتة".</summary>
        string Prompt { get; }
        bool CanInteract { get; }
        Transform PromptAnchor { get; }
        void Interact();
    }
}
