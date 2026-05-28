using System.Collections;
using Telekinetic.Core;
using TMPro;
using UnityEngine;

namespace Telekinetic.UI
{
    /// <summary>
    /// Shows a big centred "WAVE N" message when a new wave starts and fades it out.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveAnnouncer : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text label;
        [SerializeField] private float fadeInDuration = 0.5f;
        [SerializeField] private float holdDuration = 1.8f;
        [SerializeField] private float fadeOutDuration = 0.8f;

        private Coroutine routine;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
        }

        private void OnEnable()
        {
            GameEvents.OnWaveStarted += HandleWaveStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnWaveStarted -= HandleWaveStarted;
        }

        private void HandleWaveStarted(int wave)
        {
            if (label != null) label.text = $"WAVE {wave}";
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(FadeRoutine());
        }

        private IEnumerator FadeRoutine()
        {
            if (group == null) yield break;

            yield return Fade(0f, 1f, fadeInDuration);
            yield return new WaitForSeconds(holdDuration);
            yield return Fade(1f, 0f, fadeOutDuration);
            routine = null;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
