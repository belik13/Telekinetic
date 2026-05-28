using UnityEngine;

namespace Telekinetic.Config
{
    /// <summary>
    /// Description of a single wave: how many asteroids of each size, spawn cadence,
    /// speed envelope and spawn radius around the ship.
    /// </summary>
    [CreateAssetMenu(menuName = "Telekinetic/Wave Config", fileName = "WaveConfig")]
    public class WaveConfig : ScriptableObject
    {
        public int waveNumber = 1;
        public float duration = 30f;
        public float spawnInterval = 2f;

        [Header("Counts")]
        public int largeCount = 5;
        public int mediumCount = 3;
        public int smallCount = 0;

        [Header("Speed")]
        public float minSpeed = 5f;
        public float maxSpeed = 12f;

        [Header("Geometry")]
        [Tooltip("Distance from the ship at which asteroids are spawned.")]
        public float spawnRadius = 60f;

        [Tooltip("Random angle (degrees) added to the spawn->ship direction.")]
        public float aimJitterDegrees = 3f;
    }
}
