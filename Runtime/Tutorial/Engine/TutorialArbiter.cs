using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    // Tutorials waiting to run. One entry per tutorial id; the highest priority that is ready and whose
    // contexts allow the current context goes first, ties in queue order. The service decides when
    // (navigator idle, gap, enabled) and what "ready" means.
    internal sealed class TutorialArbiter
    {
        private readonly List<TutorialQueueEntry> _queue = new();
        // Bumped on every change, so a pass can tell the queue changed under it even when the count did not.
        private int _version;

        public int Count => _queue.Count;

        public bool Contains(string tutorialId) => IndexOf(tutorialId) >= 0;

        // A tutorial already queued keeps its entry: a repeated trigger must not reset a resume point.
        public bool Enqueue(TutorialDefinition definition, int startIndex, bool isResume)
        {
            if (definition == null || Contains(definition.Id)) return false;
            _queue.Add(new TutorialQueueEntry(definition, startIndex, isResume));
            _version++;
            return true;
        }

        // Debug only (force start): a queued entry would otherwise keep its old start index.
        public bool Remove(string tutorialId)
        {
            int index = IndexOf(tutorialId);
            if (index < 0) return false;
            _queue.RemoveAt(index);
            _version++;
            return true;
        }

        public bool TryTakeNext(string context, Func<TutorialQueueEntry, bool> isReady, out TutorialQueueEntry entry)
        {
            int best = -1;
            int version = _version;
            for (int i = 0; i < _queue.Count; i++)
            {
                var candidate = _queue[i];
                if (!candidate.Definition.AllowsContext(context)) continue;
                if (best >= 0 && candidate.Definition.Priority <= _queue[best].Definition.Priority) continue;
                if (isReady(candidate)) best = i;
            }

            // A ready check reaches game code; if that changed the queue, best may point elsewhere. Next frame retries.
            if (best < 0 || _version != version)
            {
                entry = default;
                return false;
            }

            entry = _queue[best];
            _queue.RemoveAt(best);
            _version++;
            return true;
        }

        public void Clear()
        {
            _queue.Clear();
            _version++;
        }

        private int IndexOf(string tutorialId)
        {
            for (int i = 0; i < _queue.Count; i++)
                if (_queue[i].Definition.Id == tutorialId) return i;
            return -1;
        }
    }
}
