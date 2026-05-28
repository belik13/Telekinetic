using UnityEngine;

namespace Telekinetic.Asteroids
{
    /// <summary>
    /// Spawns smaller asteroids when a larger one is destroyed. Pulls from the
    /// active <see cref="AsteroidPool"/> singleton.
    /// </summary>
    public static class AsteroidFragmenter
    {
        private const float MinFragmentSpeed = 6f;
        private const float MaxFragmentSpeed = 14f;
        private const float SpawnOffsetRadius = 0.6f;

        /// <summary>
        /// Spawn <paramref name="count"/> asteroids of the size described by
        /// <paramref name="fragmentPrefab"/>, scattered outwards from <paramref name="origin"/>.
        /// Returns silently if no pool is available.
        /// </summary>
        public static void Fragment(GameObject fragmentPrefab, Vector3 origin, int count)
        {
            if (fragmentPrefab == null) return;
            var pool = AsteroidPool.Instance;
            if (pool == null) return;

            var template = fragmentPrefab.GetComponent<Asteroid>();
            if (template == null) return;
            var size = template.Size;

            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                Vector3 pos = origin + dir * SpawnOffsetRadius;
                float speed = Random.Range(MinFragmentSpeed, MaxFragmentSpeed);
                pool.Get(size, pos, dir * speed);
            }
        }
    }
}
