using System;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Persists through the real codec, so a reload sees exactly what JsonUtility would give back.
    internal sealed class MemoryTutorialProgressStore : ITutorialProgressStore
    {
        public string Json;
        public int SaveCount;
        public bool ThrowOnSave;
        public bool ThrowOnLoad;

        public TutorialProgress Load()
        {
            if (ThrowOnLoad) throw new InvalidOperationException("load boom");
            return TutorialProgressCodec.TryDecode(Json, out var progress, out _) ? progress : new TutorialProgress();
        }

        public void Save(TutorialProgress progress)
        {
            if (ThrowOnSave) throw new InvalidOperationException("save boom");
            SaveCount++;
            Json = TutorialProgressCodec.Encode(progress);
        }
    }
}
