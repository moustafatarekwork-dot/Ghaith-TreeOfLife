using Ghaith.Core;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Interaction
{
    /// <summary>
    /// Finds the nearest interactable in front of the player, shows "اضغط E ..." and
    /// calls Interact() when the key is pressed.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float radius = 2.2f;
        [SerializeField] private float maxAngle = 75f;

        private readonly Collider[] _hits = new Collider[16];
        private IInteractable _current;

        private void Update()
        {
            if (GameInput.UIBlocking)
            {
                SetCurrent(null);
                return;
            }

            SetCurrent(FindBest());

            if (_current != null && GameInput.InteractPressed && Time.frameCount != GameInput.UnblockedFrame)
            {
                IInteractable target = _current;
                SetCurrent(null);
                target.Interact();
            }
        }

        private IInteractable FindBest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, _hits, ~0, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var candidate = _hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract) continue;

                Vector3 to = candidate.PromptAnchor.position - transform.position;
                to.y = 0f;
                float angle = Vector3.Angle(transform.forward, to);
                if (angle > maxAngle && to.magnitude > 1f) continue;

                float score = to.magnitude + angle * 0.01f;
                if (score < bestScore) { bestScore = score; best = candidate; }
            }
            return best;
        }

        private void SetCurrent(IInteractable next)
        {
            if (ReferenceEquals(next, _current)) return;
            _current = next;
            if (GameUI.Instance == null) return;
            if (_current == null) GameUI.Instance.HidePrompt();
            else GameUI.Instance.ShowPrompt(_current.Prompt);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
