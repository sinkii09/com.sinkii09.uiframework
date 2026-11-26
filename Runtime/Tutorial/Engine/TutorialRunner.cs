using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    // Runs one session (a tutorial or a hint rung) step by step. Single-flight by construction: it is driven
    // only by Tick on the main thread, and Signal / NotifyTap / RequestSkip just set flags that the next Tick
    // reads, so game code never re-enters the presenter and no stale continuation can fire after a step ends.
    //
    // The player's way out, from every state: WaitingToShow and WaitingForTarget draw nothing; a WaitingForTarget
    // step gives up after its timeouts or the watchdog's total; a blocking step always shows skip; a non-blocking
    // step blocks nothing and shows skip after the watchdog time anyway.
    internal sealed partial class TutorialRunner
    {
        private readonly ITutorialClock _clock;
        private readonly ITutorialTargetProbe _probe;
        private readonly ITutorialNavigationProbe _navigation;
        private readonly ITutorialPresenter _presenter;
        private readonly ITutorialTextResolver _text;
        private readonly ITutorialAnalytics _analytics;
        private readonly TutorialPredicates _predicates;
        private readonly TutorialTimings _timings;
        private readonly ITutorialRunnerHost _host;
        private readonly Action<string> _logError;

        private TutorialSession _session;
        private int _index;
        private TutorialRunnerState _state;
        private double _stateSince;
        private double _showNotBefore;
        private double _targetSearchTotal;
        private bool _usingFallback;
        private bool _signalSeen;
        private bool _predicateSeenFalse;
        private bool _tapRequested;
        private bool _tapOnTarget;
        private bool _skipRequested;
        private bool _stepShownReported;
        private bool _stepWasShown;
        private bool _lostByNavigation;
        private bool _lostTarget;
        // Tutorial id → the step index already sent back to the queue once for a lost target; in memory, per run.
        private readonly Dictionary<string, int> _targetRequeuedAt = new();
        private bool _probeErrorReported;
        private bool _skipVisible;
        private bool _blocking;
        private object _shownScreen;
        private string _shownTarget;
        private string _shownKey;

        public TutorialRunner(ITutorialClock clock, ITutorialTargetProbe probe, ITutorialNavigationProbe navigation,
                              ITutorialPresenter presenter, ITutorialTextResolver text, ITutorialAnalytics analytics,
                              TutorialPredicates predicates, TutorialTimings timings, ITutorialRunnerHost host,
                              Action<string> logError)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _probe = probe ?? throw new ArgumentNullException(nameof(probe));
            _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            _text = text ?? new PassThroughTutorialTextResolver();
            _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
            _predicates = predicates ?? throw new ArgumentNullException(nameof(predicates));
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _logError = logError ?? (_ => { });
        }

        public TutorialRunnerState State => _state;
        public TutorialSession Session => _session;
        public bool IsIdle => _state == TutorialRunnerState.Idle;
        public bool IsBlocking => _state == TutorialRunnerState.Showing && _blocking;
        public bool IsSkipVisible => _skipVisible;

        public TutorialStep CurrentStep =>
            _session != null && _index >= 0 && _index < _session.Steps.Count ? _session.Steps[_index] : null;

        public void Begin(TutorialSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (_state != TutorialRunnerState.Idle)
                throw new InvalidOperationException($"[Tutorial] Runner is busy with '{_session?.Id}'.");

            _session = session;
            _skipRequested = false;
            // Signals sent before this run (its trigger included) belong to nothing in it.
            _bufferedSignals.Clear();
            _index = session.StartIndex;
            EnterStep(session.StartIndex, _clock.Now, gap: false);
        }

        // From the presenter: a tap on the overlay; onTarget when it landed on the shown target.
        public void NotifyTap(bool onTarget)
        {
            if (_state != TutorialRunnerState.Showing) return;
            _tapRequested = true;
            _tapOnTarget |= onTarget;
        }

        public void RequestSkip()
        {
            if (_state != TutorialRunnerState.Idle) _skipRequested = true;
        }

        public void Tick()
        {
            TickCore();
            _bufferedSignals.Clear();
        }

        private void TickCore()
        {
            if (_state == TutorialRunnerState.Idle) return;
            double now = _clock.Now;

            if (_skipRequested)
            {
                EndSession(TutorialEndReason.Skipped);
                return;
            }

            if (IsCompletionMet(now))
            {
                CompleteStep(now);
                return;
            }

            switch (_state)
            {
                case TutorialRunnerState.WaitingToShow: TickWaitingToShow(now); break;
                case TutorialRunnerState.WaitingForTarget: TickWaitingForTarget(now); break;
                case TutorialRunnerState.Showing: TickShowing(now); break;
            }
        }

        // A context change, the service being disabled, or the player navigating away from a shown step: a
        // tutorial goes back to the queue at its nearest safe step, a hint just ends.
        public void Interrupt()
        {
            if (_state == TutorialRunnerState.Idle) return;
            if (_session.IsHint)
            {
                EndSession(TutorialEndReason.Interrupted);
                return;
            }

            InterruptAt(_session.Definition.SafeStepAtOrBefore(_index));
        }

        private void InterruptAt(int resumeIndex)
        {
            var session = _session;
            var step = CurrentStep;
            ResetToIdle();
            _analytics.OnTutorialInterrupted(session.Id, step?.Id);
            _host.OnSessionInterrupted(session, resumeIndex);
        }

        // Progress reset: drop the run without reporting or saving anything.
        public void Abort()
        {
            _targetRequeuedAt.Clear();
            if (_state != TutorialRunnerState.Idle) ResetToIdle();
        }

        private void EndSession(TutorialEndReason reason)
        {
            var session = _session;
            var last = CurrentStep;
            if (!session.IsHint) _targetRequeuedAt.Remove(session.Id);
            // Idle and hidden first, so a throwing host or store can never leave the overlay up.
            ResetToIdle();
            _host.OnSessionEnded(session, last, reason);
        }

        private void ResetToIdle()
        {
            HideGuarded();
            SetSkip(false);
            _blocking = false;
            _session = null;
            _state = TutorialRunnerState.Idle;
        }
    }
}
