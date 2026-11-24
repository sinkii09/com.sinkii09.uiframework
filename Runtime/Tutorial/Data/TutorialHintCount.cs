using System;

namespace Sinkii09.UIFramework
{
    /// <summary>How many times one lesson's hint was shown (a list entry, because JsonUtility has no dictionaries).</summary>
    [Serializable]
    public sealed class TutorialHintCount
    {
        public string LessonId;
        public int Count;
    }
}
