using System;

namespace Sinkii09.UIFramework
{
    // The only owner of TutorialProgress: every change goes through here, and the store is called guarded.
    // Mutations stay in memory until Commit, so one finalize writes once.
    internal sealed class TutorialProgressBook
    {
        private readonly ITutorialProgressStore _store;
        private readonly Action<string> _logError;

        public TutorialProgressBook(ITutorialProgressStore store, Action<string> logError)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _logError = logError ?? (_ => { });
        }

        public TutorialProgress Data { get; private set; } = new();

        public void Load()
        {
            TutorialProgress loaded = null;
            try
            {
                loaded = _store.Load();
            }
            // catch (Exception) on purpose: a custom store can throw anything; tutorials then start fresh.
            catch (Exception ex)
            {
                _logError($"[Tutorial] Progress store Load threw; starting fresh: {ex}");
            }

            if (loaded != null && loaded.SchemaVersion != TutorialProgress.CurrentSchemaVersion)
            {
                _logError($"[Tutorial] Progress schema {loaded.SchemaVersion} is unknown; starting fresh.");
                loaded = null;
            }

            Data = Sanitize(loaded ?? new TutorialProgress());
        }

        public bool IsCompleted(string tutorialId) => Data.Completed.Contains(tutorialId);

        public void MarkCompleted(string tutorialId)
        {
            if (!Data.Completed.Contains(tutorialId)) Data.Completed.Add(tutorialId);
        }

        public void SetActive(string tutorialId, int defVersion, string safeStepId)
        {
            var run = FindActive(tutorialId);
            if (run == null)
            {
                run = new TutorialActiveRun { TutorialId = tutorialId };
                Data.Active.Add(run);
            }
            run.DefVersion = defVersion;
            run.SafeStepId = safeStepId;
        }

        public void ClearActive(string tutorialId)
        {
            for (int i = Data.Active.Count - 1; i >= 0; i--)
                if (Data.Active[i].TutorialId == tutorialId) Data.Active.RemoveAt(i);
        }

        private TutorialActiveRun FindActive(string tutorialId)
        {
            for (int i = 0; i < Data.Active.Count; i++)
                if (Data.Active[i].TutorialId == tutorialId) return Data.Active[i];
            return null;
        }

        public int HintCount(string lessonId)
        {
            var entry = FindHint(lessonId);
            return entry?.Count ?? 0;
        }

        public void IncrementHint(string lessonId)
        {
            var entry = FindHint(lessonId);
            if (entry == null)
            {
                entry = new TutorialHintCount { LessonId = lessonId };
                Data.HintShows.Add(entry);
            }
            entry.Count++;
        }

        public void Reset() => Data = new TutorialProgress();

        public void Commit()
        {
            try
            {
                _store.Save(Data);
            }
            // catch (Exception) on purpose: the in-memory progress stays right and the next commit retries.
            catch (Exception ex)
            {
                _logError($"[Tutorial] Progress store Save threw; will retry at the next commit: {ex}");
            }
        }

        private TutorialHintCount FindHint(string lessonId)
        {
            for (int i = 0; i < Data.HintShows.Count; i++)
                if (Data.HintShows[i] != null && Data.HintShows[i].LessonId == lessonId) return Data.HintShows[i];
            return null;
        }

        // A hand-edited or partly written save can carry null lists; treat them as empty.
        private static TutorialProgress Sanitize(TutorialProgress progress)
        {
            progress.Completed ??= new();
            progress.HintShows ??= new();
            progress.Active ??= new();
            progress.Active.RemoveAll(run => run == null || string.IsNullOrEmpty(run.TutorialId));
            progress.HintShows.RemoveAll(entry => entry == null);
            return progress;
        }
    }
}
