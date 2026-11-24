namespace Sinkii09.UIFramework
{
    // What the presenter draws for one appearance of a step.
    internal readonly struct TutorialPresentation
    {
        public readonly string SessionId;
        public readonly TutorialStep Step;
        // The target actually shown: the step's target, its fallback, or null for a centred message.
        public readonly string TargetId;
        public readonly string DataKey;
        // Resolved bubble text; null when the step has no bubble.
        public readonly string Text;
        // Only the hole is clickable. Never true without a valid target (a dead hole would trap the player).
        public readonly bool Blocking;
        public readonly bool IsHint;

        public TutorialPresentation(string sessionId, TutorialStep step, string targetId, string dataKey,
                                    string text, bool blocking, bool isHint)
        {
            SessionId = sessionId;
            Step = step;
            TargetId = targetId;
            DataKey = dataKey;
            Text = text;
            Blocking = blocking;
            IsHint = isHint;
        }
    }
}
