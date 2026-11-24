using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>Writes every tutorial event to the console. Useful while authoring tutorials.</summary>
    public sealed class LogTutorialAnalytics : ITutorialAnalytics
    {
        public void OnTutorialStarted(string tutorialId, int version, string firstStepId) =>
            Debug.Log($"[Tutorial] Started '{tutorialId}' v{version} at '{firstStepId}'.");

        public void OnStepShown(string tutorialId, string stepId) =>
            Debug.Log($"[Tutorial] '{tutorialId}' showed step '{stepId}'.");

        public void OnStepSkipped(string tutorialId, string stepId) =>
            Debug.Log($"[Tutorial] '{tutorialId}' skipped step '{stepId}' (target missing).");

        public void OnFallbackTarget(string tutorialId, string stepId, string fallbackTargetId) =>
            Debug.Log($"[Tutorial] '{tutorialId}' step '{stepId}' fell back to '{fallbackTargetId}'.");

        public void OnTutorialInterrupted(string tutorialId, string stepId) =>
            Debug.Log($"[Tutorial] '{tutorialId}' interrupted at '{stepId}'; it resumes from a safe step.");

        public void OnTutorialEnded(string tutorialId, string lastStepId, TutorialEndReason reason) =>
            Debug.Log($"[Tutorial] '{tutorialId}' ended ({reason}) at '{lastStepId}'.");

        public void OnHintShown(string lessonId, int rung) =>
            Debug.Log($"[Tutorial] Hint '{lessonId}' rung {rung}.");
    }
}
