using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    // Deferred run gates (context, Enabled, reset) and the readiness of queued resumes.
    internal sealed partial class TutorialService
    {
        private bool _readyProbeErrorReported;

        private void ApplyDeferred()
        {
            if (_abortDeferred)
            {
                _abortDeferred = false;
                _runner.Abort();
            }

            if (_disableDeferred)
            {
                _disableDeferred = false;
                if (!_enabled) _runner.Interrupt();
            }

            if (_contextChangeDeferred)
            {
                _contextChangeDeferred = false;
                ApplyContextChange();
            }
        }

        private void ApplyContextChange()
        {
            var session = _runner.Session;
            if (session == null) return;
            // Hints have no contexts: any change of place ends them.
            if (session.IsHint || !session.Definition.AllowsContext(_context)) _runner.Interrupt();
        }

        // A fresh run is always ready. A resume waits until the player is back where it can go on: the first step
        // with a target at or after the safe step it restarts from (steps before it show anywhere) has a valid
        // target, fallback included. That is exactly the step the runner will need first, so "Welcome (no target)
        // → tap Shop" neither restarts inside another screen nor uses up the Shop step. A navigation resume starts at
        // the safe step, so the step that was running is not consulted; a resume after a target lost in place starts
        // at that step itself, so it is the first one checked. Only the target is checked, not the game state.
        // A resume with no targeted step left is ready. A queued resume holds nothing on screen; it waits for its
        // place the way a fresh run waits for its trigger.
        private bool IsReadyToStart(TutorialQueueEntry entry)
        {
            if (!entry.IsResume) return true;

            var steps = entry.Definition.Steps;
            int first = FirstTargetedStep(steps, Math.Max(0, entry.StartIndex));
            return first < 0 || StepTargetValid(steps, first);
        }

        private static int FirstTargetedStep(List<TutorialStep> steps, int from)
        {
            for (int i = from; i < steps.Count; i++)
                if (steps[i] != null && steps[i].HasTarget) return i;
            return -1;
        }

        private bool StepTargetValid(List<TutorialStep> steps, int index)
        {
            if (index < 0 || index >= steps.Count) return false;
            var step = steps[index];
            if (step == null || !step.HasTarget) return false;

            return ProbeGuarded(step.TargetId, step.DataKey) ||
                   (step.HasFallback && ProbeGuarded(step.FallbackTargetId, null));
        }

        private bool ProbeGuarded(string targetId, string dataKey)
        {
            try
            {
                return _probe.IsValid(targetId, dataKey);
            }
            // catch (Exception) on purpose: the probe reaches game objects; a throw reads as "not back yet".
            catch (Exception ex)
            {
                if (!_readyProbeErrorReported)
                {
                    _readyProbeErrorReported = true;
                    _logError($"[Tutorial] Target probe threw for '{targetId}' while checking a resume; reads as missing: {ex}");
                }
                return false;
            }
        }
    }
}
