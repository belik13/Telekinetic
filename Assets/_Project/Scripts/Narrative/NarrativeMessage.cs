using UnityEngine;

namespace Telekinetic.Narrative
{
    /// <summary>
    /// A single line of dialogue spoken by the ship AI. Authored as a ScriptableObject
    /// so designers can edit text and timing without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Telekinetic/Narrative/Message", fileName = "NarrativeMessage")]
    public class NarrativeMessage : ScriptableObject
    {
        public string speaker = "ARIA";

        [TextArea(2, 6)]
        public string text;

        [Tooltip("Seconds the message stays on screen after typewriter finishes.")]
        public float displayDuration = 3.5f;

        [Tooltip("Optional voice over.")]
        public AudioClip voiceClip;
    }
}
