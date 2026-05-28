using System.Collections.Generic;
using UnityEngine;

namespace Telekinetic.Narrative
{
    /// <summary>
    /// An ordered list of <see cref="NarrativeMessage"/>s. Used by the intro flow
    /// and any future multi-line beats.
    /// </summary>
    [CreateAssetMenu(menuName = "Telekinetic/Narrative/Sequence", fileName = "NarrativeSequence")]
    public class NarrativeSequence : ScriptableObject
    {
        public List<NarrativeMessage> messages = new();
    }
}
