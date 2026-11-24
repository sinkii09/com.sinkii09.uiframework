using System.Collections.Generic;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>On-request hints for one lesson: each press of the hint button shows the next rung.</summary>
    /// <remarks>A rung ends on the first tap anywhere or after the configured hint time, whatever its CompleteOn says.</remarks>
    [CreateAssetMenu(menuName = "UIFramework/Tutorial/Hint Definition", fileName = "Hint")]
    public sealed class HintDefinition : ScriptableObject
    {
        [Tooltip("What the game passes to RequestHint, e.g. a level id.")]
        public string LessonId;
        [Tooltip("From vague to specific; the last rung repeats.")]
        public List<TutorialStep> Rungs = new();
        [Tooltip("Hint presses allowed for this lesson on this device. 0 = unlimited.")]
        [Min(0)] public int MaxShows;
    }
}
