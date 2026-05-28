using Telekinetic.Asteroids;
using UnityEngine;

namespace Telekinetic.Config
{
    /// <summary>
    /// Per-size tuning data for an asteroid. One asset per size (Large / Medium / Small).
    /// </summary>
    [CreateAssetMenu(menuName = "Telekinetic/Asteroid Config", fileName = "AsteroidConfig")]
    public class AsteroidConfig : ScriptableObject
    {
        [Header("Identity")]
        public AsteroidSize size = AsteroidSize.Large;

        [Header("Stats")]
        public float health = 100f;
        public float mass = 30f;
        public float damageToShip = 20f;
        public float impactForceThreshold = 10f;

        [Header("Fragmentation")]
        public bool fragmentsOnDestroy = true;
        public GameObject fragmentPrefab;
        public int fragmentCount = 3;

        // VFX / Audio fields added in later phases.
    }
}
