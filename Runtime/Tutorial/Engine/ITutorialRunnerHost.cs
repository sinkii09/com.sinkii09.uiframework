namespace Sinkii09.UIFramework
{
    internal interface ITutorialRunnerHost
    {
        void OnSafeStepReached(TutorialSession session, TutorialStep step);
        // Called once per run, after the runner is idle and hidden, so a throwing host cannot leave the overlay up.
        void OnSessionEnded(TutorialSession session, TutorialStep lastStep, TutorialEndReason reason);
        // resumeIndex: the nearest safe step at or before the step that was running.
        void OnSessionInterrupted(TutorialSession session, int resumeIndex);
    }
}
