using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Something Ghaith can interact with in the side-scroller: E for the default action,
    /// or a tool (watering can, shovel, magnifier, seed bag).
    /// </summary>
    public abstract class Interactable2D : MonoBehaviour
    {
        [SerializeField] protected float radius = 1.6f;
        [SerializeField] protected Vector2 promptOffset = new Vector2(0f, 2.4f);

        public float Radius => radius;
        public Vector3 PromptPosition => transform.position + (Vector3)promptOffset;

        public virtual bool Active => isActiveAndEnabled;

        /// <summary>Text shown at the bottom of the screen when Ghaith is close.</summary>
        public abstract string Prompt { get; }

        /// <summary>Default action (E). Return false if nothing happened.</summary>
        public virtual bool Interact(SidePlayer player) => false;

        /// <summary>Use a tool on this object. Return true when the tool was handled (even if only with a hint).</summary>
        public virtual bool UseTool(Tool tool, SidePlayer player) => false;
    }
}
