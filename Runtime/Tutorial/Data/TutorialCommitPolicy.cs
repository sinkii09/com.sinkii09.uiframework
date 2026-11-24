namespace Sinkii09.UIFramework
{
    /// <summary>When a tutorial counts as completed in the saved progress.</summary>
    public enum TutorialCommitPolicy
    {
        /// <summary>When it ends (completed, skipped or ended for a missing target). An interrupted run resumes.</summary>
        OnEnd = 0,
        /// <summary>When it starts: it never replays, even if the app is killed half-way. No resume point is kept.</summary>
        OnStart = 1,
    }
}
