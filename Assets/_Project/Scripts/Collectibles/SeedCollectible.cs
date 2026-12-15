using System;
using Ghaith.Core;
using Ghaith.Interaction;
using UnityEngine;

namespace Ghaith.Collectibles
{
    /// <summary>A glowing seed reward (Seed of Knowledge, Seed of Growth, ...).</summary>
    public class SeedCollectible : MonoBehaviour, IInteractable
    {
        [SerializeField] private string seedId = "seed_knowledge";
        [SerializeField] private string displayName = "بذرة المعرفة";

        public string SeedId => seedId;
        public string DisplayName => displayName;
        public event Action<SeedCollectible> Collected;

        public string Prompt => "اضغط E لأخذ " + displayName;
        public bool CanInteract => gameObject.activeInHierarchy && _floating;
        public Transform PromptAnchor => transform;

        private Vector3 _base;
        private bool _floating;

        public void Configure(string id, string name)
        {
            seedId = id;
            displayName = name;
        }

        /// <summary>Start hovering around this point (called once the seed has finished appearing).</summary>
        public void SetBase(Vector3 pos)
        {
            _base = pos;
            _floating = true;
        }

        private void Update()
        {
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            if (_floating) transform.position = _base + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.15f);
        }

        public void Interact()
        {
            if (!CanInteract) return;
            GameProgress.AddSeed(seedId);
            Collected?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
