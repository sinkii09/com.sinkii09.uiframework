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
                // Waiting for a lost target and the player navigates: that is leaving the step, not losing it.
                if (_stepWasShown) _lostByNavigation = true;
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
            // A screen swap can finish between two Ticks without a transition being seen.
            bool navigated = _lostByNavigation ||
                             (_stepWasShown && !ReferenceEquals(_navigation.CurrentScreen, _shownScreen));

            // A shown target lost in place: wait the whole watchdog time, so a long drag's drop signal still
            // completes the step. Then back to the queue at this very step (nothing in the game changed, and the
            // safe step may be one the player already did), once per step per run so a flickering target stays
            // bounded. The total includes the first search, so the wait is "up to" the watchdog time.
            if (_lostTarget && !navigated && !_session.IsHint)
            {
                if (!watchdog) return;
                if (!_targetRequeuedAt.TryGetValue(_session.Id, out int usedAt) || usedAt != _index)
                {
                    _targetRequeuedAt[_session.Id] = _index;
                    InterruptAt(_index);
                    return;
                }
                TargetMissing(now);
                return;
            }

            if (!watchdog && waited < step.TargetTimeoutSeconds) return;

            // The player navigated away from a step that was on screen: that is not a missing target, so the
            // step must not be used up. Back to the queue; it restarts when the player returns (service readiness).
            if (navigated && !_session.IsHint)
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
