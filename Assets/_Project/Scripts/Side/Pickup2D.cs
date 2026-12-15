using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>A collectible picked up by walking into it (seeds, water drops).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Pickup2D : MonoBehaviour
    {
        public enum Kind { Seed, Water, Ladybug, Worm, Compost }
        public Kind kind = Kind.Seed;
        public int amount = 1;
        public ParticleSystem sparkle;

        private bool _taken;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_taken || other.GetComponent<SidePlayer>() == null) return;
            _taken = true;
            if (kind == Kind.Seed) ForestState.AddSeeds(amount);
            else if (kind == Kind.Water) ForestState.AddWater(amount);
            else ForestState.AddHelpers(amount); // ladybug / worm both go in the helper jar
            UI.AudioCue.Play(kind == Kind.Seed ? UI.AudioCue.Kind.PickupSeed : kind == Kind.Water ? UI.AudioCue.Kind.PickupWater : UI.AudioCue.Kind.PickupHelper);
            if (sparkle) { sparkle.transform.SetParent(null); sparkle.Play(); Destroy(sparkle.gameObject, 2f); }
            gameObject.SetActive(false);
        }
    }
}
