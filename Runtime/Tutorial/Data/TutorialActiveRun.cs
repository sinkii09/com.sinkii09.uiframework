using System;

namespace Sinkii09.UIFramework
{
    /// <summary>The resume point of one interrupted tutorial run.</summary>
    [Serializable]
    public sealed class TutorialActiveRun
    {
        public string TutorialId;
        /// <summary>The definition's Version when this was saved; a different version restarts from the first step.</summary>
        public int DefVersion;
        public string SafeStepId;
    }
}
