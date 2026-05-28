using System;
using Telekinetic.Asteroids;
using UnityEngine;

namespace Telekinetic.Core
{
    /// <summary>
    /// Central event bus. Every system publishes through this class instead of holding
    /// direct references to one another. Events are grown phase by phase.
    /// </summary>
    public static class GameEvents
    {
        // Game lifecycle
        public static event Action OnGameStarted;
        public static event Action OnGameOver;
        public static event Action OnGameWon;

        // Waves
        public static event Action<int> OnWaveStarted;
        public static event Action<int> OnWaveCompleted;

        // Asteroids
        public static event Action<Asteroid> OnAsteroidSpawned;
        public static event Action<Asteroid> OnAsteroidDestroyed;     // any time an asteroid returns to the pool
        public static event Action<Asteroid> OnAsteroidShattered;     // physically destroyed (counts for score / VFX)
        public static event Action<Asteroid> OnAsteroidGrabbed;
        public static event Action<Asteroid> OnAsteroidReleased;
        public static event Action<Asteroid> OnAsteroidThrown;

        // Ship
        public static event Action<float, float> OnShipHealthChanged; // current, max
        public static event Action<Vector3> OnShipHit;                // contact point

        // Glove / Score
        public static event Action<float, float> OnEnergyChanged;     // current, max
        public static event Action<int> OnScoreChanged;

        public static void RaiseGameStarted()       => OnGameStarted?.Invoke();
        public static void RaiseGameOver()          => OnGameOver?.Invoke();
        public static void RaiseGameWon()           => OnGameWon?.Invoke();
        public static void RaiseWaveStarted(int n)  => OnWaveStarted?.Invoke(n);
        public static void RaiseWaveCompleted(int n)=> OnWaveCompleted?.Invoke(n);
        public static void RaiseAsteroidSpawned(Asteroid a)   => OnAsteroidSpawned?.Invoke(a);
        public static void RaiseAsteroidDestroyed(Asteroid a) => OnAsteroidDestroyed?.Invoke(a);
        public static void RaiseAsteroidGrabbed(Asteroid a)   => OnAsteroidGrabbed?.Invoke(a);
        public static void RaiseAsteroidReleased(Asteroid a)  => OnAsteroidReleased?.Invoke(a);
        public static void RaiseAsteroidThrown(Asteroid a)    => OnAsteroidThrown?.Invoke(a);
        public static void RaiseShipHealthChanged(float cur, float max) => OnShipHealthChanged?.Invoke(cur, max);
        public static void RaiseShipHit(Vector3 pos)          => OnShipHit?.Invoke(pos);
        public static void RaiseAsteroidShattered(Asteroid a) => OnAsteroidShattered?.Invoke(a);
        public static void RaiseEnergyChanged(float cur, float max) => OnEnergyChanged?.Invoke(cur, max);
        public static void RaiseScoreChanged(int s)           => OnScoreChanged?.Invoke(s);
    }
}
