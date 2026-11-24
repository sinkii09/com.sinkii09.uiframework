using System;

namespace Sinkii09.UIFramework
{
    // The engine facade: owns the progress book, queue, finalizer and runner, and decides when the next
    // tutorial may start. Pure C#; the Unity layer drives Tick once per frame and implements the ports.
    internal sealed partial class TutorialService : ITutorialService
    {
        private readonly TutorialCatalog _catalog;
        private readonly ITutorialClock _clock;
        private readonly ITutorialNavigationProbe _navigation;
        private readonly ITutorialTargetProbe _probe;
        private readonly Func<TutorialQueueEntry, bool> _isReady;
        private readonly ITutorialAnalytics _analytics;
        private readonly Action<string> _logError;
        private readonly TutorialPredicates _predicates;
        private readonly TutorialProgressBook _book;
        private readonly TutorialArbiter _arbiter = new();
        private readonly TutorialFinalizer _finalizer;
        private readonly TutorialRunner _runner;

        private bool _enabled = true;
        private bool _initialized;
        private string _context;

        // Re-entrancy: true while Tick runs the runner. Game callbacks reached from inside it (analytics,
        // predicates, presenter) may call back into the service; those calls are deferred to the end of Tick.
        private bool _ticking;
        private bool _contextChangeDeferred;
        private bool _disableDeferred;
        private bool _abortDeferred;

        public TutorialService(TutorialCatalog catalog, ITutorialProgressStore store, ITutorialClock clock,
                               ITutorialTargetProbe probe, ITutorialNavigationProbe navigation,
                               ITutorialPresenter presenter, ITutorialAnalytics analytics, ITutorialTextResolver text,
                               TutorialTimings timings, Action<string> logError)
        {
            _catalog = catalog ? catalog : throw new ArgumentNullException(nameof(catalog));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
            _probe = probe ?? throw new ArgumentNullException(nameof(probe));
            _isReady = IsReadyToStart; // cached: TryTakeNext runs every frame while something waits
            _logError = logError ?? (_ => { });
            timings ??= new TutorialTimings();

            _analytics = new GuardedTutorialAnalytics(analytics, _logError);
            _predicates = new TutorialPredicates(_logError);
            _book = new TutorialProgressBook(store, _logError);
            _finalizer = new TutorialFinalizer(_book, _arbiter, _analytics, clock, timings);
            _runner = new TutorialRunner(clock, probe, navigation, presenter, text, _analytics, _predicates, timings,
                                         _finalizer, _logError);
        }

        internal TutorialRunner Runner => _runner;
        internal TutorialProgress Progress => _book.Data;
        internal int QueuedCount => _arbiter.Count;

        public string Context => _context;

        public string ActiveTutorialId =>
            _runner.Session != null && !_runner.Session.IsHint ? _runner.Session.Id : null;

        public bool IsShowingHint => _runner.Session != null && _runner.Session.IsHint;

        // Loads progress and queues saved resume points. Called by the installer; every public entry point
        // also calls it, so a game that signals before the first frame still sees its saved progress.
        internal void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _book.Load();

            var active = _book.Data.Active;
            bool dropped = false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var run = active[i];
                var definition = _catalog.FindTutorial(run.TutorialId);
                if (definition == null || _book.IsCompleted(run.TutorialId))
                {
                    // A tutorial removed from the catalog (or finished) has nothing to resume.
                    active.RemoveAt(i);
                    dropped = true;
                    continue;
                }

                int resumeIndex = definition.Version != run.DefVersion
                    ? 0
                    : definition.SafeStepAtOrBefore(Math.Max(0, definition.IndexOfStep(run.SafeStepId)));
                _arbiter.Enqueue(definition, resumeIndex, isResume: true);
            }

            // Saved runs dropped above must not linger in the save.
            if (dropped) _book.Commit();
        }

        public void Tick()
        {
            Initialize();
            ApplyDeferred();
            _ticking = true;
            try
            {
                _runner.Tick();
                int generation = _finalizer.Generation;
                if (_runner.IsIdle && _enabled && _arbiter.Count > 0 && _clock.Now >= _finalizer.NextStartAt &&
                    !_navigation.IsTransitioning && _arbiter.TryTakeNext(_context, _isReady, out var entry) &&
                    generation == _finalizer.Generation)
                    Start(entry, generation);
            }
            finally
            {
                _ticking = false;
            }
            // Calls a game callback made during the Tick (SetContext, Enabled, ResetProgress) take effect here,
            // outside the runner, so a run is never reset in the middle of its own step logic. A Tick that throws
            // skips this line; the next Tick applies them first.
            ApplyDeferred();
        }

        // generation: the progress generation the entry was taken in. Every game callback below (eligibility
        // predicate, started analytics) may reset progress; a run from before a reset never writes or begins.
        private void Start(TutorialQueueEntry entry, int generation)
        {
            var definition = entry.Definition;
            if (!entry.IsResume)
            {
                if (_book.IsCompleted(definition.Id)) return;
                // Checked at start, not at trigger: the condition may have changed while the tutorial waited.
                if (!string.IsNullOrEmpty(definition.EligibilityPredicate) &&
                    !_predicates.Evaluate(definition.EligibilityPredicate, definition.Id, null))
                    return;
                if (generation != _finalizer.Generation) return;
            }

            if (definition.CommitPolicy == TutorialCommitPolicy.OnStart && !_book.IsCompleted(definition.Id))
            {
                _book.MarkCompleted(definition.Id);
                _book.Commit();
            }

            int start = Math.Max(0, entry.StartIndex);
            var firstStep = start < definition.Steps.Count ? definition.Steps[start] : null;

            // OnEnd: the resume point exists from the start, so a kill before the first safe step is shown
            // (navigator busy at boot, step 0 completed early) still resumes instead of waiting for a trigger
            // that may never fire again.
            if (definition.CommitPolicy == TutorialCommitPolicy.OnEnd)
            {
                int safe = definition.SafeStepAtOrBefore(start);
                var safeStep = safe < definition.Steps.Count ? definition.Steps[safe] : null;
                if (safeStep != null)
                {
                    _book.SetActive(definition.Id, definition.Version, safeStep.Id);
                    _book.Commit();
                }
            }

            var session = TutorialSession.ForTutorial(definition, start, generation);
            _analytics.OnTutorialStarted(definition.Id, definition.Version, firstStep?.Id);
            // The started callback reset progress: this run belongs to the old progress, so it never begins.
            if (session.Generation != _finalizer.Generation) return;
            _runner.Begin(session);
        }
    }
}
