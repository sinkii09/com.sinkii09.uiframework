using System;

namespace Sinkii09.UIFramework
{
    /// <summary>The service when no TutorialConfig is assigned: shows nothing, completes nothing.</summary>
    public sealed class NullTutorialService : ITutorialService
    {
        public bool Enabled { get; set; }
        public string Context { get; private set; }
        public string ActiveTutorialId => null;
        public bool IsShowingHint => false;

        public void SetContext(string context) => Context = context;
        public void Signal(string signalId, string key = null) { }
        public void RegisterPredicate(string predicateId, Func<bool> predicate) { }
        public void UnregisterPredicate(string predicateId) { }
        public bool IsCompleted(string tutorialId) => false;
        public bool RequestHint(string lessonId) => false;
        public void SkipActive() { }
        public void ResetProgress() { }
    }
}
