namespace Sinkii09.UIFramework
{
    /// <summary>Why a tutorial or hint run ended (reported to <see cref="ITutorialAnalytics"/>).</summary>
    public enum TutorialEndReason
    {
        Completed = 0,
        Skipped = 1,
        /// <summary>A step's target and fallback never appeared and the step said <c>End</c>.</summary>
        TargetMissing = 2,
        /// <summary>A hint was cut short by a context change, a reset or the service being disabled.</summary>
        Interrupted = 3,
    }
}
