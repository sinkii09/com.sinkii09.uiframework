namespace Sinkii09.UIFramework
{
    /// <summary>Reports nothing. The default when the game installs no analytics.</summary>
    public sealed class NullTutorialAnalytics : ITutorialAnalytics
    {
        public void OnTutorialStarted(string tutorialId, int version, string firstStepId) { }
        public void OnStepShown(string tutorialId, string stepId) { }
        public void OnStepSkipped(string tutorialId, string stepId) { }
        public void OnFallbackTarget(string tutorialId, string stepId, string fallbackTargetId) { }
        public void OnTutorialInterrupted(string tutorialId, string stepId) { }
        public void OnTutorialEnded(string tutorialId, string lastStepId, TutorialEndReason reason) { }
        public void OnHintShown(string lessonId, int rung) { }
    }
}
