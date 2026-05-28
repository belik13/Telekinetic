using System.Collections;
using System.Collections.Generic;
using Telekinetic.Config;
using Telekinetic.Core;
using UnityEngine;

namespace Telekinetic.Asteroids
{
    /// <summary>
    /// Drives a sequence of <see cref="WaveConfig"/>s. Picks random points on a sphere
    /// around the ship, aims a velocity vector (with jitter) back at the ship, and
    /// pulls asteroids from <see cref="AsteroidPool"/>.
    /// </summary>
    public class AsteroidSpawner : MonoBehaviour
    {
        [SerializeField] private AsteroidPool pool;
        [SerializeField] private Transform target;
        [SerializeField] private WaveConfig[] waves;
        [SerializeField] private float interWavePause = 2.5f;
        [Tooltip("After the last asteroid of the wave spawns, how long to wait for the field to clear before forcing the wave to complete.")]
        [SerializeField] private float waveTailTimeout = 6f;

        [Header("Phase 2 testing")]
        [Tooltip("If true, the spawner starts the wave loop on Start without waiting for GameEvents.OnGameStarted.")]
        [SerializeField] private bool autoStart = true;

        private readonly HashSet<Asteroid> alive = new();
        private Coroutine waveLoop;

        private void OnEnable()
        {
            GameEvents.OnAsteroidSpawned += HandleSpawned;
            GameEvents.OnAsteroidDestroyed += HandleDestroyed;
            GameEvents.OnGameStarted += HandleGameStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnAsteroidSpawned -= HandleSpawned;
            GameEvents.OnAsteroidDestroyed -= HandleDestroyed;
            GameEvents.OnGameStarted -= HandleGameStarted;
        }

        private void Start()
        {
            if (target == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) target = p.transform;
            }
            if (autoStart) StartWaves();
        }

        private void HandleGameStarted() => StartWaves();

        private void StartWaves()
        {
            if (waveLoop != null) return;
            waveLoop = StartCoroutine(RunWaves());
        }

        private IEnumerator RunWaves()
        {
            for (int i = 0; i < waves.Length; i++)
            {
                yield return RunWave(waves[i]);
                if (i < waves.Length - 1)
                    yield return new WaitForSeconds(interWavePause);
            }
            GameEvents.RaiseGameWon();
            waveLoop = null;
        }

        private IEnumerator RunWave(WaveConfig wave)
        {
            GameEvents.RaiseWaveStarted(wave.waveNumber);

            var queue = new List<AsteroidSize>(wave.largeCount + wave.mediumCount + wave.smallCount);
            for (int i = 0; i < wave.largeCount;  i++) queue.Add(AsteroidSize.Large);
            for (int i = 0; i < wave.mediumCount; i++) queue.Add(AsteroidSize.Medium);
            for (int i = 0; i < wave.smallCount;  i++) queue.Add(AsteroidSize.Small);
            Shuffle(queue);

            for (int i = 0; i < queue.Count; i++)
            {
                SpawnOne(wave, queue[i]);
                yield return new WaitForSeconds(wave.spawnInterval);
            }

            // Wait for the field to clear, but cap by waveTailTimeout so a single
            // stuck asteroid does not freeze the run.
            float deadline = Time.time + waveTailTimeout;
            while (alive.Count > 0 && Time.time < deadline) yield return null;

            if (alive.Count > 0)
            {
                Debug.Log($"[Spawner] Wave {wave.waveNumber} tail timeout — recycling {alive.Count} stuck asteroid(s).");
                // Snapshot first so ReturnToPool can mutate the set via event handlers.
                var leftovers = new System.Collections.Generic.List<Asteroid>(alive);
                foreach (var a in leftovers)
                    if (a != null && a.gameObject.activeSelf) a.ReturnToPool();
                alive.Clear();
            }

            GameEvents.RaiseWaveCompleted(wave.waveNumber);
        }

        private void SpawnOne(WaveConfig wave, AsteroidSize size)
        {
            if (pool == null || target == null) return;

            // Pick a direction on the unit sphere, but avoid spawning directly below
            // the ship — those asteroids are hidden by the chase camera framing and
            // feel unfair to intercept. We bias the lower hemisphere into the upper
            // half by mirroring strongly negative Y, keeping the horizontal coverage.
            Vector3 dirFromCenter = Random.onUnitSphere;
            if (dirFromCenter.y < -0.15f) dirFromCenter.y = -dirFromCenter.y;
            dirFromCenter.Normalize();

            Vector3 spawnPos = target.position + dirFromCenter * wave.spawnRadius;
            Vector3 toShip = (target.position - spawnPos).normalized;

            Quaternion jitter = Quaternion.AngleAxis(
                Random.Range(-wave.aimJitterDegrees, wave.aimJitterDegrees),
                Random.onUnitSphere);
            Vector3 dir = jitter * toShip;

            float speed = Random.Range(wave.minSpeed, wave.maxSpeed);
            pool.Get(size, spawnPos, dir * speed);
        }

        private void HandleSpawned(Asteroid a)   => alive.Add(a);
        private void HandleDestroyed(Asteroid a) => alive.Remove(a);

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
