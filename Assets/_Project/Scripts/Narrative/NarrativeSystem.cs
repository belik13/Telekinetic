using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Telekinetic.Narrative
{
    /// <summary>
    /// Drives the ARIA terminal UI: queues incoming messages, fades the panel in/out
    /// and types out the text character by character. Uses unscaled time so pause
    /// and game-over screens still show their respective lines.
    /// </summary>
    [DisallowMultipleComponent]
    public class NarrativeSystem : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text contentText;
        [SerializeField] private AudioSource voiceSource;

        [Header("Timings (unscaled seconds)")]
        [SerializeField] private float fadeInDuration = 0.3f;
        [SerializeField] private float fadeOutDuration = 0.6f;
        [SerializeField] private float typeInterval = 0.035f;
        [SerializeField] private float minHoldAfterType = 1.2f;

        private readonly Queue<NarrativeMessage> queue = new();
        private Coroutine running;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
            if (contentText != null) contentText.text = string.Empty;
            if (speakerLabel != null) speakerLabel.text = string.Empty;
        }

        /// <summary>Enqueue a single line.</summary>
        public void Play(NarrativeMessage message)
        {
            if (message == null) return;
            queue.Enqueue(message);
            if (running == null) running = StartCoroutine(Run());
        }

        /// <summary>Enqueue every line of a sequence in order.</summary>
        public void Play(NarrativeSequence sequence)
        {
            if (sequence == null) return;
            foreach (var msg in sequence.messages) Play(msg);
        }

        public void Clear()
        {
            queue.Clear();
            if (running != null)
            {
                StopCoroutine(running);
                running = null;
            }
            if (group != null) group.alpha = 0f;
            if (contentText != null) contentText.text = string.Empty;
        }

        private IEnumerator Run()
        {
            while (queue.Count > 0)
            {
                var msg = queue.Dequeue();
                yield return PlayOne(msg);
            }
            running = null;
        }

        private IEnumerator PlayOne(NarrativeMessage msg)
        {
            if (speakerLabel != null) speakerLabel.text = msg.speaker;
            if (contentText != null) contentText.text = string.Empty;

            if (voiceSource != null && msg.voiceClip != null)
                voiceSource.PlayOneShot(msg.voiceClip);

            yield return Fade(0f, 1f, fadeInDuration);

            if (contentText != null && !string.IsNullOrEmpty(msg.text))
            {
                string text = msg.text;
                for (int i = 1; i <= text.Length; i++)
                {
                    contentText.text = text.Substring(0, i);
                    if (typeInterval > 0f)
                        yield return new WaitForSecondsRealtime(typeInterval);
                }
            }

            float hold = Mathf.Max(msg.displayDuration, minHoldAfterType);
            yield return new WaitForSecondsRealtime(hold);

            yield return Fade(1f, 0f, fadeOutDuration);
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (group == null) yield break;
            if (duration <= 0f)
            {
                group.alpha = to;
                yield break;
            }
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
