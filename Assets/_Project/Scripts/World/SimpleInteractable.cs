using System;
using Ghaith.Interaction;
using UnityEngine;

namespace Ghaith.World
{
    /// <summary>Generic interactable whose prompt and behaviour are set by the level script.</summary>
    public class SimpleInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "اضغط E للتفاعل";
        [SerializeField] private Transform anchor;

        public Func<bool> Enabled;
        public Action OnInteract;

        public string Prompt { get => prompt; set => prompt = value; }
        public bool CanInteract => Enabled == null || Enabled();
        public Transform PromptAnchor => anchor != null ? anchor : transform;

        public void Interact() => OnInteract?.Invoke();
    }
}
