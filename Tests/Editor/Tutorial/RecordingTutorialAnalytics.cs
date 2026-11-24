using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework.Tests.Editor
{
    internal sealed class RecordingTutorialAnalytics : ITutorialAnalytics
    {
        public readonly List<string> Events = new();
        public bool Throw;
        // Lets a test play game code that calls back into the service from inside a callback.
        public Action<string> OnEvent;

        public void OnTutorialStarted(string tutorialId, int version, string firstStepId) => Add($"start {tutorialId} {firstStepId}");
        public void OnStepShown(string tutorialId, string stepId) => Add($"shown {tutorialId} {stepId}");
        public void OnStepSkipped(string tutorialId, string stepId) => Add($"skipped {tutorialId} {stepId}");
        public void OnFallbackTarget(string tutorialId, string stepId, string fallbackTargetId) => Add($"fallback {tutorialId} {stepId}");
        public void OnTutorialInterrupted(string tutorialId, string stepId) => Add($"interrupted {tutorialId} {stepId}");
        public void OnTutorialEnded(string tutorialId, string lastStepId, TutorialEndReason reason) => Add($"ended {tutorialId} {reason}");
        public void OnHintShown(string lessonId, int rung) => Add($"hint {lessonId} {rung}");

        private void Add(string entry)
        {
            Events.Add(entry);
            OnEvent?.Invoke(entry);
            if (Throw) throw new InvalidOperationException("analytics boom");
        }
    }
}
