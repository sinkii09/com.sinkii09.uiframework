namespace Sinkii09.UIFramework
{
    // The one place a run's outcome reaches the saved progress. Complete, skip and target-missing end write the
    // same thing (completed, resume point cleared), so a skipped tutorial and a finished one are identical.
    internal sealed class TutorialFinalizer : ITutorialRunnerHost
    {
        private readonly TutorialProgressBook _book;
        private readonly TutorialArbiter _arbiter;
        private readonly ITutorialAnalytics _analytics;
        private readonly ITutorialClock _clock;
        private readonly TutorialTimings _timings;

        public TutorialFinalizer(TutorialProgressBook book, TutorialArbiter arbiter, ITutorialAnalytics analytics,
                                 ITutorialClock clock, TutorialTimings timings)
        {
            _book = book;
            _arbiter = arbiter;
            _analytics = analytics;
            _clock = clock;
            _timings = timings;
        }

        // No tutorial starts before this (the quiet gap after a run ends or is interrupted).
        public double NextStartAt { get; private set; }

        // Bumped by ResetProgress. A run that started before it may still report (game code reset progress from
        // inside one of its callbacks); its writes and re-queues are dropped so the reset stays a reset.
        public int Generation { get; private set; }

        public void Invalidate()
        {
            Generation++;
            NextStartAt = _clock.Now + _timings.StartGapSeconds;
        }

        private bool IsStale(TutorialSession session) => session.Generation != Generation;

        public void OnSafeStepReached(TutorialSession session, TutorialStep step)
        {
            if (IsStale(session)) return;
            // OnStart tutorials are completed when they start and never keep a resume point.
            if (session.Definition.CommitPolicy != TutorialCommitPolicy.OnEnd) return;
            _book.SetActive(session.Id, session.Definition.Version, step.Id);
            _book.Commit();
        }

        public void OnSessionEnded(TutorialSession session, TutorialStep lastStep, TutorialEndReason reason)
        {
            bool stale = IsStale(session);
            try
            {
                if (session.IsHint || stale) return;
                _book.MarkCompleted(session.Id);
                _book.ClearActive(session.Id);
                _book.Commit();
            }
            finally
            {
                // The book and analytics are guarded; the finally keeps the gap even if that ever changes.
                NextStartAt = _clock.Now + _timings.StartGapSeconds;
                if (!session.IsHint && !stale) _analytics.OnTutorialEnded(session.Id, lastStep?.Id, reason);
            }
        }

        public void OnHintShown(TutorialSession session)
        {
            if (IsStale(session)) return;
            // A hint session's Id is its lesson id.
            _book.IncrementHint(session.Id);
            _book.Commit();
        }

        public void OnSessionInterrupted(TutorialSession session, int resumeIndex)
        {
            NextStartAt = _clock.Now + _timings.StartGapSeconds;
            if (IsStale(session)) return;
            _arbiter.Enqueue(session.Definition, resumeIndex, isResume: true);
        }
    }
}
