namespace Sinkii09.UIFramework
{
    // Target search: the step's target, then its fallback, then OnTargetMissing. Nothing is drawn while
    // searching, so a late or missing target never blocks the player.
    internal sealed partial class TutorialRunner
    {
        private void TickWaitingForTarget(double now)
        {
            if (_navigation.IsTransitioning)
            {
                SetState(TutorialRunnerState.WaitingToShow, now);
                return;
            }

            var step = CurrentStep;
            string target = _usingFallback ? step.FallbackTargetId : step.TargetId;
            string key = _usingFallback ? null : step.DataKey;
            if (ProbeGuarded(target, key))
            {
                Show(now, target, key);
                return;
            }

            double waited = now - _stateSince;
            // The watchdog bounds the total search, so a target that keeps flickering cannot hold the step forever.
            bool watchdog = _targetSearchTotal + waited >= _timings.WatchdogSeconds;
            if (!watchdog && waited < step.TargetTimeoutSeconds) return;

            // The player navigated away from a step that was on screen: that is not a missing target, so the
            // step must not be used up. Back to the queue; it restarts when the player returns (service readiness).
            if (_lostByNavigation && !_session.IsHint)
            {
                Interrupt();
                return;
            }

            if (watchdog)
            {
                TargetMissing(now);
                return;
            }

            if (!_usingFallback && step.HasFallback && !_session.IsHint)
            {
                _usingFallback = true;
                SetState(TutorialRunnerState.WaitingForTarget, now);
                _analytics.OnFallbackTarget(_session.Id, step.Id, step.FallbackTargetId);
                return;
            }

            TargetMissing(now);
        }

        private void TargetMissing(double now)
        {
            var step = CurrentStep;
            if (_session.IsHint || step.OnTargetMissing == TutorialTargetMissing.End)
            {
                EndSession(TutorialEndReason.TargetMissing);
                return;
            }

            _analytics.OnStepSkipped(_session.Id, step.Id);
            AdvanceFrom(now);
        }
    }
}
