using System;
using Ghaith.Interaction;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Plants
{
    /// <summary>
    /// A wilted plant the player examines and diagnoses. Opens the inspection panel;
    /// a correct diagnosis makes the plant visibly recover (colour, posture, sparkle burst).
    /// </summary>
    public class DiagnosablePlant : MonoBehaviour, IInteractable
    {
        [SerializeField] private PlantCase plantCase;
        [SerializeField] private Renderer[] leafRenderers;
        [SerializeField] private int[] leafMaterialIndex;
        [SerializeField] private Transform foliageRoot;
        [SerializeField] private Color wiltedColor = new Color(0.62f, 0.52f, 0.24f);
        [SerializeField] private Color healthyColor = new Color(0.36f, 0.72f, 0.3f);
        [SerializeField] private ParticleSystem healBurst;
        [SerializeField] private Transform promptAnchor;

        public bool Solved { get; private set; }
        public bool Locked { get; set; } = true;
        public PlantCase Case => plantCase;

        public event Action<DiagnosablePlant> Diagnosed;

        public string Prompt => "اضغط E لفحص " + (plantCase != null ? plantCase.plantName : "النبتة");
        public bool CanInteract => !Solved && !Locked && plantCase != null;
        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;

        private float _recover;
        private MaterialPropertyBlock _mpb;
        private Vector3 _rootScale = Vector3.one;

        public void Configure(PlantCase c, Renderer[] leaves, int[] matIndex, Transform leavesRoot, ParticleSystem burst, Color wilted)
        {
            plantCase = c;
            leafRenderers = leaves;
            leafMaterialIndex = matIndex;
            foliageRoot = leavesRoot;
            healBurst = burst;
            wiltedColor = wilted;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (foliageRoot != null) _rootScale = foliageRoot.localScale;
            ApplyLook();
        }

        public void Interact()
        {
            if (!CanInteract) return;
            GameUI.Instance.ShowInspection(plantCase, OnAnswered);
        }

        private void OnAnswered(bool correct)
        {
            if (!correct || Solved) return;
            Solved = true;
            if (healBurst != null) healBurst.Play();
            Diagnosed?.Invoke(this);
        }

        private void Update()
        {
            float target = Solved ? 1f : 0f;
            if (Mathf.Approximately(_recover, target)) return;
            _recover = Mathf.MoveTowards(_recover, target, Time.deltaTime * 0.6f);
            ApplyLook();
        }

        private void ApplyLook()
        {
            float k = Mathf.SmoothStep(0f, 1f, _recover);
            Color c = Color.Lerp(wiltedColor, healthyColor, k);
            if (leafRenderers != null)
            {
                for (int i = 0; i < leafRenderers.Length; i++)
                {
                    var r = leafRenderers[i];
                    if (r == null) continue;
                    int idx = leafMaterialIndex != null && i < leafMaterialIndex.Length ? leafMaterialIndex[i] : 0;
                    r.GetPropertyBlock(_mpb, idx);
                    _mpb.SetColor("_BaseColor", c);
                    r.SetPropertyBlock(_mpb, idx);
                }
            }
            if (foliageRoot != null)
            {
                // drooping and shrunken when wilted; perks up as it recovers
                foliageRoot.localRotation = Quaternion.Euler(Mathf.Lerp(14f, 0f, k), 0f, Mathf.Lerp(8f, 0f, k));
                foliageRoot.localScale = new Vector3(_rootScale.x, _rootScale.y * Mathf.Lerp(0.82f, 1.05f, k), _rootScale.z);
            }
        }
    }
}
