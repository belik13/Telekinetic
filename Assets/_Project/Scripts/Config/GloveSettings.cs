using UnityEngine;

namespace Telekinetic.Config
{
    /// <summary>
    /// Tuning data for the telekinetic glove (range, hold parameters, throw power,
    /// energy economy, grabbable layers).
    /// </summary>
    [CreateAssetMenu(menuName = "Telekinetic/Glove Settings", fileName = "GloveSettings")]
    public class GloveSettings : ScriptableObject
    {
        [Header("Grab")]
        public float maxGrabDistance = 50f;
        public float grabRadius = 1.5f;
        public float maxGrabMass = 50f;
        public LayerMask grabbableLayers = ~0;

        [Header("Hold")]
        public float holdDistance = 4f;
        public float holdSmoothing = 12f;
        [Tooltip("Caps the pull velocity so a far-grabbed asteroid does not fly past the hold point.")]
        public float maxPullSpeed = 30f;
        public float angularDampingPerSec = 5f;

        [Header("Throw")]
        public float throwForce = 80f;
        public float throwLockSeconds = 0.1f;

        [Header("Energy")]
        public float energyMax = 100f;
        public float energyDrainPerSec = 5f;
        public float energyRegenPerSec = 15f;
        public float energyPerThrow = 20f;
    }
}
