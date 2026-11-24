using System;

namespace Sinkii09.UIFramework
{
    // Wraps the game's analytics so a throwing callback is logged and ignored: analytics must never stop a
    // tutorial from ending or leave the overlay on screen.
    internal sealed class GuardedTutorialAnalytics : ITutorialAnalytics
    {
        private readonly ITutorialAnalytics _inner;
        private readonly Action<string> _logError;

        public GuardedTutorialAnalytics(ITutorialAnalytics inner, Action<string> logError)
        {
            _inner = inner ?? new NullTutorialAnalytics();
            _logError = logError ?? (_ => { });
        }

        // catch (Exception) on purpose: game code can throw anything, and every case is logged with the ids.
        public void OnTutorialStarted(string tutorialId, int version, string firstStepId)
        {
            try { _inner.OnTutorialStarted(tutorialId, version, firstStepId); }
            catch (Exception ex) { Report(nameof(OnTutorialStarted), tutorialId, ex); }
        }

        public void OnStepShown(string tutorialId, string stepId)
        {
            try { _inner.OnStepShown(tutorialId, stepId); }
            catch (Exception ex) { Report(nameof(OnStepShown), tutorialId, ex); }
        }

        public void OnStepSkipped(string tutorialId, string stepId)
        {
            try { _inner.OnStepSkipped(tutorialId, stepId); }
            catch (Exception ex) { Report(nameof(OnStepSkipped), tutorialId, ex); }
        }

        public void OnFallbackTarget(string tutorialId, string stepId, string fallbackTargetId)
        {
            try { _inner.OnFallbackTarget(tutorialId, stepId, fallbackTargetId); }
            catch (Exception ex) { Report(nameof(OnFallbackTarget), tutorialId, ex); }
        }

        public void OnTutorialInterrupted(string tutorialId, string stepId)
        {
            try { _inner.OnTutorialInterrupted(tutorialId, stepId); }
            catch (Exception ex) { Report(nameof(OnTutorialInterrupted), tutorialId, ex); }
        }

        public void OnTutorialEnded(string tutorialId, string lastStepId, TutorialEndReason reason)
        {
            try { _inner.OnTutorialEnded(tutorialId, lastStepId, reason); }
            catch (Exception ex) { Report(nameof(OnTutorialEnded), tutorialId, ex); }
        }

        public void OnHintShown(string lessonId, int rung)
        {
            try { _inner.OnHintShown(lessonId, rung); }
            catch (Exception ex) { Report(nameof(OnHintShown), lessonId, ex); }
        }

        private void Report(string call, string id, Exception ex) =>
            _logError($"[Tutorial] Analytics {call} threw for '{id}': {ex}");
    }
}
