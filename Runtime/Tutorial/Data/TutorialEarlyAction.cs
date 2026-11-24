namespace Sinkii09.UIFramework
{
    /// <summary>What happens when the player does a step's action before the step is on screen.</summary>
    public enum TutorialEarlyAction
    {
        /// <summary>It counts: the step completes without showing (the player already knows).</summary>
        CountEarly = 0,
        /// <summary>Only what happens after the step is shown counts; a predicate must turn false then true.</summary>
        SnapshotAtStart = 1,
    }
}
