using System.Collections.Generic;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    // Finds anchors by id for the engine (IsValid) and the overlay (where to draw). Both go through
    // TryResolve, so when several anchors share an id they always agree on the same one.
    internal sealed class TutorialTargetRegistry : ITutorialTargetProbe
    {
        private readonly TutorialTargetReachability _reachability = new();

        public Transform IgnoreRoot
        {
            get => _reachability.IgnoreRoot;
            set => _reachability.IgnoreRoot = value;
        }

        // Debug window: ids listed here resolve as missing, to try fallbacks and timeouts without editing a scene.
        internal readonly HashSet<string> SimulatedMissing = new();

        public bool IsValid(string targetId, string dataKey) => TryResolve(targetId, dataKey, out _, out _);

        // The first anchor in enable order with this id (and key, when given) that a tap can reach right now.
        public bool TryResolve(string targetId, string dataKey, out TutorialAnchor anchor, out Rect screenRect)
        {
            anchor = null;
            screenRect = default;
            if (string.IsNullOrEmpty(targetId)) return false;
            if (SimulatedMissing.Count > 0 && SimulatedMissing.Contains(targetId)) return false;

            bool anyKey = string.IsNullOrEmpty(dataKey);
            for (int i = 0; i < TutorialAnchorSet.Count; i++)
            {
                var candidate = TutorialAnchorSet.Get(i);
                if (candidate == null || candidate.Id != targetId) continue;
                if (!anyKey && candidate.DataKey != dataKey) continue;
                if (!_reachability.IsValid(candidate, out screenRect)) continue;

                anchor = candidate;
                return true;
            }

            screenRect = default;
            return false;
        }

        // Position only (ghost-hand path points): the first placed anchor with this id, reachable or not.
        public bool TryResolvePlaced(string targetId, out Rect screenRect)
        {
            screenRect = default;
            if (string.IsNullOrEmpty(targetId)) return false;
            if (SimulatedMissing.Count > 0 && SimulatedMissing.Contains(targetId)) return false;
            for (int i = 0; i < TutorialAnchorSet.Count; i++)
            {
                var candidate = TutorialAnchorSet.Get(i);
                if (candidate != null && candidate.Id == targetId && _reachability.IsPlaced(candidate, out screenRect))
                    return true;
            }

            screenRect = default;
            return false;
        }
    }
}
