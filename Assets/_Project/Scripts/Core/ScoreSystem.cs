using Telekinetic.Asteroids;
using UnityEngine;

namespace Telekinetic.Core
{
    /// <summary>
    /// Listens for <see cref="GameEvents.OnAsteroidShattered"/> and translates each
    /// destruction into a per-size score reward. Publishes the running total via
    /// <see cref="GameEvents.OnScoreChanged"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScoreSystem : MonoBehaviour
    {
        [SerializeField] private int largeReward = 100;
        [SerializeField] private int mediumReward = 50;
        [SerializeField] private int smallReward = 20;

        public int Score { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnAsteroidShattered += HandleShattered;
        }

        private void OnDisable()
        {
            GameEvents.OnAsteroidShattered -= HandleShattered;
        }

        private void Start()
        {
            GameEvents.RaiseScoreChanged(Score);
        }

        private void HandleShattered(Asteroid a)
        {
            int reward = a.Size switch
            {
                AsteroidSize.Large  => largeReward,
                AsteroidSize.Medium => mediumReward,
                AsteroidSize.Small  => smallReward,
                _ => 0
            };
            Score += reward;
            GameEvents.RaiseScoreChanged(Score);
        }
    }
}
