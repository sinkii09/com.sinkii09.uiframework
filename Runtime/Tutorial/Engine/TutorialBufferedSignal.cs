namespace Sinkii09.UIFramework
{
    // A signal received since the last Tick. Matched = it already counted for a step, so the next step
    // entered in the same Tick must not count it again (two "bought" steps need two purchases).
    internal readonly struct TutorialBufferedSignal
    {
        public readonly string Id;
        public readonly string Key;
        public readonly bool Matched;

        public TutorialBufferedSignal(string id, string key, bool matched)
        {
            Id = id;
            Key = key;
            Matched = matched;
        }

        public TutorialBufferedSignal AsMatched() => new(Id, Key, true);
    }
}
