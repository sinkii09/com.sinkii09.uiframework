namespace Sinkii09.UIFramework
{
    /// <summary>Tutorial funnel events for the game's analytics. Calls are guarded: an exception is logged, never rethrown.</summary>
    public interface ITutorialAnalytics
    {
        void OnTutorialStarted(string tutorialId, int version, string firstStepId);
        void OnStepShown(string tutorialId, string stepId);
        /// <summary>A step was passed over because its target never appeared.</summary>
        void OnStepSkipped(string tutorialId, string stepId);
        void OnFallbackTarget(string tutorialId, string stepId, string fallbackTargetId);
        /// <summary>A run stopped part-way (context change, service disabled); it resumes later from a safe step.</summary>
        void OnTutorialInterrupted(string tutorialId, string stepId);
        void OnTutorialEnded(string tutorialId, string lastStepId, TutorialEndReason reason);
        void OnHintShown(string lessonId, int rung);
    }
}
