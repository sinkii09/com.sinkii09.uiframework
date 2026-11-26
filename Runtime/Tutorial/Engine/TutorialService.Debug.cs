using System;

namespace Sinkii09.UIFramework
{
    // Entry points for the Editor debug window only. Not on ITutorialService: a game never forces a tutorial.
    internal sealed partial class TutorialService
    {
        // Ends whatever runs and queues the tutorial as a resume at the nearest safe step at or before stepIndex,
        // so it skips the completed/eligibility checks but still waits for its target like any resume.
        // Side effects are the real ones: an OnStart tutorial is marked completed, an OnEnd one saves its resume
        // point, and an aborted run of another tutorial loses its in-memory resume.
        internal bool DebugStart(string tutorialId, int stepIndex)
        {
            Initialize();
            var definition = _catalog.FindTutorial(tutorialId);
            if (definition == null || definition.Steps == null || definition.Steps.Count == 0)
            {
                _logError($"[Tutorial] Debug start: no tutorial '{tutorialId}' with steps.");
                return false;
            }
            if (_ticking)
            {
                _logError("[Tutorial] Debug start refused from inside a tutorial callback.");
                return false;
            }

            _runner.Abort();
            _arbiter.Remove(definition.Id);
            int index = definition.SafeStepAtOrBefore(Math.Max(0, stepIndex));
            _arbiter.Enqueue(definition, index, isResume: true);
            return true;
        }
    }
}
