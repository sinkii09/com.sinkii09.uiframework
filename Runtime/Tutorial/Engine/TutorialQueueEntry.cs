namespace Sinkii09.UIFramework
{
    // One tutorial waiting in the arbiter's queue.
    internal readonly struct TutorialQueueEntry
    {
        public readonly TutorialDefinition Definition;
        public readonly int StartIndex;
        // A resume (saved run, or a run interrupted this session) skips the completed and eligibility checks:
        // an OnStart tutorial is already marked completed, and it was eligible when it first started.
        public readonly bool IsResume;

        public TutorialQueueEntry(TutorialDefinition definition, int startIndex, bool isResume)
        {
            Definition = definition;
            StartIndex = startIndex;
            IsResume = isResume;
        }
    }
}
