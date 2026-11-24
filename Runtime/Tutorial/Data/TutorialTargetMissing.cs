namespace Sinkii09.UIFramework
{
    /// <summary>What a step does when its target (and its fallback target, if any) never becomes valid.</summary>
    public enum TutorialTargetMissing
    {
        /// <summary>Move on to the next step.</summary>
        SkipStep = 0,
        /// <summary>End the whole tutorial; progress is recorded exactly as for a skip.</summary>
        End = 1,
    }
}
