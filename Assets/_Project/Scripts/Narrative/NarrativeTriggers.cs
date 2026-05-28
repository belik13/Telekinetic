using Telekinetic.Asteroids;
using Telekinetic.Core;
using UnityEngine;

namespace Telekinetic.Narrative
{
    /// <summary>
    /// Listens to <see cref="GameEvents"/> and feeds the right pre-authored
    /// <see cref="NarrativeMessage"/> / <see cref="NarrativeSequence"/> into the
    /// <see cref="NarrativeSystem"/> at scripted beats (intro, wave start, first
    /// grab, low HP, game over, game won).
    /// </summary>
    [DisallowMultipleComponent]
    public class NarrativeTriggers : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private NarrativeSystem system;

        [Header("Intro")]
        [SerializeField] private NarrativeSequence introSequence;

        [Header("Wave messages")]
        [SerializeField] private NarrativeMessage wave1Message;
        [SerializeField] private NarrativeMessage wave3Message;
        [SerializeField] private NarrativeMessage wave5Message;

        [Header("Reactive messages")]
        [SerializeField] private NarrativeMessage firstGrabMessage;
        [SerializeField] private NarrativeMessage lowHealthMessage;
        [SerializeField] private NarrativeMessage gameOverMessage;
        [SerializeField] private NarrativeMessage gameWonMessage;

        [SerializeField, Range(0f, 1f)] private float lowHealthThreshold = 0.3f;

        private bool firstGrabSpoken;
        private bool lowHealthSpoken;

        private void OnEnable()
        {
            GameEvents.OnGameStarted        += HandleGameStarted;
            GameEvents.OnWaveStarted        += HandleWaveStarted;
            GameEvents.OnAsteroidGrabbed    += HandleAsteroidGrabbed;
            GameEvents.OnShipHealthChanged  += HandleHealthChanged;
            GameEvents.OnGameOver           += HandleGameOver;
            GameEvents.OnGameWon            += HandleGameWon;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStarted        -= HandleGameStarted;
            GameEvents.OnWaveStarted        -= HandleWaveStarted;
            GameEvents.OnAsteroidGrabbed    -= HandleAsteroidGrabbed;
            GameEvents.OnShipHealthChanged  -= HandleHealthChanged;
            GameEvents.OnGameOver           -= HandleGameOver;
            GameEvents.OnGameWon            -= HandleGameWon;
        }

        private void HandleGameStarted()
        {
            firstGrabSpoken = false;
            lowHealthSpoken = false;
            if (system != null && introSequence != null) system.Play(introSequence);
        }

        private void HandleWaveStarted(int wave)
        {
            if (system == null) return;
            switch (wave)
            {
                case 1: system.Play(wave1Message); break;
                case 3: system.Play(wave3Message); break;
                case 5: system.Play(wave5Message); break;
            }
        }

        private void HandleAsteroidGrabbed(Asteroid _)
        {
            if (firstGrabSpoken) return;
            firstGrabSpoken = true;
            if (system != null) system.Play(firstGrabMessage);
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (lowHealthSpoken || max <= 0f) return;
            if (current / max <= lowHealthThreshold)
            {
                lowHealthSpoken = true;
                if (system != null) system.Play(lowHealthMessage);
            }
        }

        private void HandleGameOver()
        {
            if (system != null) system.Play(gameOverMessage);
        }

        private void HandleGameWon()
        {
            if (system != null) system.Play(gameWonMessage);
        }
    }
}
