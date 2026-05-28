using Telekinetic.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Telekinetic.UI
{
    /// <summary>
    /// Owns the persistent HUD widgets (HP bar, energy bar, score, wave label).
    /// Subscribes to <see cref="GameEvents"/> and pushes new values into the UI
    /// elements wired in the inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public class HUDController : MonoBehaviour
    {
        [Header("HP")]
        [SerializeField] private Image hpFill;
        [SerializeField] private TMP_Text hpLabel;

        [Header("Energy")]
        [SerializeField] private Image energyFill;
        [SerializeField] private TMP_Text energyLabel;

        [Header("Score / Wave")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private int totalWaves = 5;

        private void OnEnable()
        {
            GameEvents.OnShipHealthChanged += UpdateHealth;
            GameEvents.OnEnergyChanged     += UpdateEnergy;
            GameEvents.OnScoreChanged      += UpdateScore;
            GameEvents.OnWaveStarted       += UpdateWave;
        }

        private void OnDisable()
        {
            GameEvents.OnShipHealthChanged -= UpdateHealth;
            GameEvents.OnEnergyChanged     -= UpdateEnergy;
            GameEvents.OnScoreChanged      -= UpdateScore;
            GameEvents.OnWaveStarted       -= UpdateWave;
        }

        private void UpdateHealth(float current, float max)
        {
            if (hpFill != null) hpFill.fillAmount = max > 0f ? current / max : 0f;
            if (hpLabel != null) hpLabel.text = $"HP  {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void UpdateEnergy(float current, float max)
        {
            if (energyFill != null) energyFill.fillAmount = max > 0f ? current / max : 0f;
            if (energyLabel != null) energyLabel.text = $"E  {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void UpdateScore(int score)
        {
            if (scoreText != null) scoreText.text = $"SCORE  {score}";
        }

        private void UpdateWave(int wave)
        {
            if (waveText != null) waveText.text = $"WAVE  {wave} / {totalWaves}";
        }
    }
}
