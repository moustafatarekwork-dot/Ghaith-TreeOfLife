using System;
using Ghaith.Interaction;
using UnityEngine;

namespace Ghaith.NPC
{
    /// <summary>
    /// Ghaith, the guide. The level decides what he says next; this component only
    /// handles interaction, facing the player and a little idle float.
    /// </summary>
    public class GhaithNPC : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform promptAnchor;
        [SerializeField] private Transform body;
        [SerializeField] private Transform player;

        public Func<bool> HasSomethingToSay;
        public Action OnTalk;

        public string Prompt => "اضغط E للتحدث مع غيث";
        public bool CanInteract => HasSomethingToSay == null || HasSomethingToSay();
        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;

        private Vector3 _bodyBase;

        public void Configure(Transform bodyT, Transform playerT)
        {
            body = bodyT;
            player = playerT;
        }

        private void Awake()
        {
            if (body != null) _bodyBase = body.localPosition;
        }

        public void Interact() => OnTalk?.Invoke();

        private void Update()
        {
            if (body != null)
                body.localPosition = _bodyBase + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.08f;

            if (player != null)
            {
                Vector3 to = player.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f && to.magnitude < 8f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 4f);
            }
        }
    }
}
