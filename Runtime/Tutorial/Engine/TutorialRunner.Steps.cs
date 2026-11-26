namespace Sinkii09.UIFramework
{
    // Step flow: enter → wait to show → find the target (TutorialRunner.Target.cs) → show → complete.
    internal sealed partial class TutorialRunner
    {
        private void EnterStep(int index, double now, bool gap)
        {
            var steps = _session.Steps;
            while (index < steps.Count && steps[index] == null)
            {
                _logError($"[Tutorial] '{_session.Id}' step {index} is null; skipped.");
                index++;
            }

            if (index >= steps.Count)
            {
                EndSession(TutorialEndReason.Completed);
                return;
            }

            _index = index;
            _signalSeen = false;
            _predicateSeenFalse = false;
            _tapRequested = false;
            _tapOnTarget = false;
            _usingFallback = false;
            _stepShownReported = false;
            _stepWasShown = false;
            _lostByNavigation = false;
            _lostTarget = false;
            _probeErrorReported = false;
            _shownScreen = null;
            _shownTarget = null;
            _shownKey = null;
            _showNotBefore = gap ? now + _timings.StepGapSeconds : now;
            SetState(TutorialRunnerState.WaitingToShow, now);
            // After SetState: leaving the previous step's WaitingForTarget adds its time to the total.
            _targetSearchTotal = 0;
            ApplyBufferedSignals();
        }

        private bool IsCompletionMet(double now)
        {
            var step = CurrentStep;
            bool showing = _state == TutorialRunnerState.Showing;

            // A hint rung ends on the first tap anywhere or after the hint time, whatever its CompleteOn says.
            if (_session.IsHint) return showing && (ConsumeTap(now, anywhere: true) || now - _stateSince >= _timings.HintSeconds);

            switch (step.CompleteOn)
            {
                case TutorialCompleteOn.Tap:
                    return showing && ConsumeTap(now, anywhere: _shownTarget == null);
                case TutorialCompleteOn.Signal:
                    return _signalSeen;
                case TutorialCompleteOn.Timer:
                    return showing && now - _stateSince >= step.Seconds;
                case TutorialCompleteOn.Predicate:
                    return PredicateMet(step, showing);
                default:
                    return false;
            }
        }

        private bool PredicateMet(TutorialStep step, bool showing)
        {
            bool snapshot = step.EarlyAction == TutorialEarlyAction.SnapshotAtStart;
            // "Shown at least once", not "on screen now": a step hidden by navigation still counts the action.
            if (snapshot && !_stepWasShown) return false;

            bool value = _predicates.Evaluate(step.CompleteId, _session.Id, step.Id);
            if (!snapshot) return value;

            // Already true when shown does not count: it has to turn false, then true, while on screen.
            if (!value) _predicateSeenFalse = true;
            return value && _predicateSeenFalse;
        }

        private bool ConsumeTap(double now, bool anywhere)
        {
            if (!_tapRequested) return false;
            bool onTarget = _tapOnTarget;
            _tapRequested = false;
            _tapOnTarget = false;
            if (now - _stateSince < _timings.TapDebounceSeconds) return false;
            return anywhere || onTarget;
        }

        private void TickWaitingToShow(double now)
        {
            if (_navigation.IsTransitioning || now < _showNotBefore) return;

            if (!CurrentStep.HasTarget)
            {
                Show(now, null, null);
                return;
            }

            SetState(TutorialRunnerState.WaitingForTarget, now);
            TickWaitingForTarget(now);
        }

        private void Show(double now, string target, string key)
        {
            var step = CurrentStep;
            _blocking = step.Blocking && step.Dim && target != null && !_session.IsHint;
            string text = step.Bubble != null && step.Bubble.HasText ? ResolveGuarded(step.Bubble.Text) : null;

            SetState(TutorialRunnerState.Showing, now);
            _stepWasShown = true;
            _lostByNavigation = false;
            _lostTarget = false;
            _shownScreen = _navigation.CurrentScreen;
            _shownTarget = target;
            _shownKey = key;
            ShowGuarded(new TutorialPresentation(_session.Id, step, target, key, text, _blocking, _session.IsHint));
            SetSkip(_blocking);

            if (_stepShownReported) return;
            _stepShownReported = true;
            // A hint is charged when a rung really shows, not when it is requested: a rung that never finds its
            // target, or is cut short by a transition, must not use up MaxShows.
            if (_session.IsHint)
            {
                _host.OnHintShown(_session);
                return;
            }
            _analytics.OnStepShown(_session.Id, step.Id);
            if (step.IsSafeResume) _host.OnSafeStepReached(_session, step);
        }

        private void TickShowing(double now)
        {
            // Navigation (a popup over the target, a screen change) hides the step until things settle; it then
            // shows again only if its target is still valid, so the hole never points at a dead layer.
            if (_navigation.IsTransitioning || !ReferenceEquals(_navigation.CurrentScreen, _shownScreen))
            {
                _lostByNavigation = true;
                HideStep();
                SetState(TutorialRunnerState.WaitingToShow, now);
                return;
            }

            // Lost in place (scrolled away, dragged, covered): not the same as a target that never appeared, so
            // the step is not used up (TickWaitingForTarget).
            if (_shownTarget != null && !ProbeGuarded(_shownTarget, _shownKey))
            {
                _lostTarget = true;
                HideStep();
                SetState(TutorialRunnerState.WaitingForTarget, now);
                return;
            }

            if (!_skipVisible && now - _stateSince >= _timings.WatchdogSeconds) SetSkip(true);
        }

        private void CompleteStep(double now)
        {
            if (_session.IsHint)
            {
                EndSession(TutorialEndReason.Completed);
                return;
            }
            AdvanceFrom(now);
        }

        private void AdvanceFrom(double now)
        {
            HideStep();
            EnterStep(_index + 1, now, gap: true);
        }

        private void HideStep()
        {
            if (_state == TutorialRunnerState.Showing) HideGuarded();
            SetSkip(false);
            _blocking = false;
        }

        private void SetState(TutorialRunnerState state, double now)
        {
            if (_state == TutorialRunnerState.WaitingForTarget) _targetSearchTotal += now - _stateSince;
            _state = state;
            _stateSince = now;
        }
    }
}
