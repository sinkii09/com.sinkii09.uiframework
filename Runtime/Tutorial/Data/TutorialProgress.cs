using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    /// <summary>Saved tutorial state of one device.</summary>
    /// <remarks>JsonUtility-safe on purpose: lists, strings and ints only (no dictionary, set or nullable).</remarks>
    [Serializable]
    public sealed class TutorialProgress
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion = CurrentSchemaVersion;
        public List<string> Completed = new();

        /// <summary>
        /// Interrupted runs to resume (OnEnd tutorials only). A list, not one slot: a higher-priority tutorial
        /// that runs while another waits to resume must not overwrite the waiting one's resume point.
        /// </summary>
        public List<TutorialActiveRun> Active = new();

        public List<TutorialHintCount> HintShows = new();
    }
}
