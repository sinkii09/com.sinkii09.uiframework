using System;

namespace Sinkii09.UIFramework
{
    /// <summary>The coach-mark text of a step. Empty text means no bubble.</summary>
    [Serializable]
    public sealed class TutorialBubble
    {
        /// <summary>Shown text, or a key when the game installs an <see cref="ITutorialTextResolver"/>.</summary>
        public string Text;
        public TutorialBubblePlacement Placement;

        public bool HasText => !string.IsNullOrEmpty(Text);
    }
}
