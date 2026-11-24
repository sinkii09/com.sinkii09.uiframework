namespace Sinkii09.UIFramework.Tests.Editor
{
    // Step builders for the tutorial tests.
    internal static class TutorialSteps
    {
        public static TutorialStep Tap(string id, string target = null, bool safe = false, bool blocking = false) => new()
        {
            Id = id,
            TargetId = target,
            IsSafeResume = safe,
            Blocking = blocking,
            CompleteOn = TutorialCompleteOn.Tap,
            Bubble = new TutorialBubble { Text = "text " + id },
        };

        public static TutorialStep OnSignal(string id, string signal, string target = null, bool safe = false,
                                            TutorialEarlyAction early = TutorialEarlyAction.CountEarly) => new()
        {
            Id = id,
            TargetId = target,
            IsSafeResume = safe,
            CompleteOn = TutorialCompleteOn.Signal,
            CompleteId = signal,
            EarlyAction = early,
        };

        public static TutorialStep OnPredicate(string id, string predicate,
                                               TutorialEarlyAction early = TutorialEarlyAction.CountEarly) => new()
        {
            Id = id,
            CompleteOn = TutorialCompleteOn.Predicate,
            CompleteId = predicate,
            EarlyAction = early,
        };

        public static TutorialStep Timer(string id, float seconds, bool safe = false) => new()
        {
            Id = id,
            IsSafeResume = safe,
            CompleteOn = TutorialCompleteOn.Timer,
            Seconds = seconds,
        };
    }
}
