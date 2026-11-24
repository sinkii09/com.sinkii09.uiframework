namespace Sinkii09.UIFramework
{
    /// <summary>What ends a tutorial step.</summary>
    public enum TutorialCompleteOn
    {
        /// <summary>The player taps the target (or anywhere, when the step has no target).</summary>
        Tap = 0,
        /// <summary>The game calls <c>ITutorialService.Signal(CompleteId, key)</c>.</summary>
        Signal = 1,
        /// <summary>The predicate registered as <c>CompleteId</c> returns true.</summary>
        Predicate = 2,
        /// <summary><c>Seconds</c> pass while the step is on screen.</summary>
        Timer = 3,
    }
}
