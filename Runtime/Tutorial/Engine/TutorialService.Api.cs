using System;

namespace Sinkii09.UIFramework
{
    // Game-facing calls. None of them draws or completes anything directly; the runner acts on the next Tick.
    internal sealed partial class TutorialService
    {
        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                if (value) return;
                if (_ticking) _disableDeferred = true;
                else _runner.Interrupt();
            }
        }

        // Presentation only, so the engine holds nothing: TutorialModule owns and persists the real setting.
        public bool ReducedMotion
        {
            get => false;
            set { }
        }

        public void SetContext(string context)
        {
            Initialize();
            if (_context == context) return;
            _context = context;
            if (_ticking) _contextChangeDeferred = true;
            else ApplyContextChange();
        }

        public void Signal(string signalId, string key = null)
        {
            if (string.IsNullOrEmpty(signalId)) return;
            Initialize();
            _runner.Signal(signalId, key);

            var tutorials = _catalog.Tutorials;
            for (int i = 0; i < tutorials.Count; i++)
            {
                var definition = tutorials[i];
                if (definition != null && definition.TriggerSignal == signalId && CanQueue(definition))
                    _arbiter.Enqueue(definition, 0, isResume: false);
            }
        }

        public void RegisterPredicate(string predicateId, Func<bool> predicate) =>
            _predicates.Register(predicateId, predicate);

        public void UnregisterPredicate(string predicateId) => _predicates.Unregister(predicateId);

        public bool IsCompleted(string tutorialId)
        {
            Initialize();
            return _book.IsCompleted(tutorialId);
        }

        public bool RequestHint(string lessonId)
        {
            Initialize();
            if (_ticking)
            {
                // Reached from a tutorial callback (analytics, predicate): the runner is mid-Tick.
                _logError($"[Tutorial] RequestHint('{lessonId}') called from inside a tutorial callback; refused.");
                return false;
            }
            if (!_enabled || !_runner.IsIdle) return false;

            var hint = _catalog.FindHint(lessonId);
            if (hint == null || hint.Rungs == null || hint.Rungs.Count == 0)
            {
                _logError($"[Tutorial] No hint rungs for lesson '{lessonId}'.");
                return false;
            }

            int shown = _book.HintCount(lessonId);
            if (hint.MaxShows > 0 && shown >= hint.MaxShows) return false;

            int rung = Math.Min(shown, hint.Rungs.Count - 1);
            var step = hint.Rungs[rung];
            if (step == null)
            {
                _logError($"[Tutorial] Hint '{lessonId}' rung {rung} is null.");
                return false;
            }

            // Charged when the rung shows (TutorialFinalizer.OnHintShown), not here. Only one hint runs at a time, so
            // the count cannot move between this rung choice and that charge.
            // Begin before the callback: a RequestHint from inside OnHintShown then finds the runner busy.
            _runner.Begin(TutorialSession.ForHint(lessonId, step, _finalizer.Generation));
            _analytics.OnHintShown(lessonId, rung);
            // The callback may have ended it (SetContext, ResetProgress).
            return IsShowingHint;
        }

        public void SkipActive() => _runner.RequestSkip();

        public void ResetProgress()
        {
            Initialize();
            _finalizer.Invalidate();
            if (_ticking) _abortDeferred = true;
            else _runner.Abort();
            _arbiter.Clear();
            _book.Reset();
            _book.Commit();
        }

        // From the presenter (phase 2).
        internal void NotifyTap(bool onTarget) => _runner.NotifyTap(onTarget);

        // App pause / page hidden (phase 3): flush what is in memory.
        internal void CommitProgress() => _book.Commit();

        private bool CanQueue(TutorialDefinition definition)
        {
            if (_book.IsCompleted(definition.Id) || _arbiter.Contains(definition.Id)) return false;
            if (_runner.Session != null && _runner.Session.Id == definition.Id && !_runner.Session.IsHint) return false;

            var prerequisites = definition.Prerequisites;
            if (prerequisites == null) return true;
            for (int i = 0; i < prerequisites.Count; i++)
                if (!_book.IsCompleted(prerequisites[i])) return false;
            return true;
        }
    }
}
