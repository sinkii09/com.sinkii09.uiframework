using System.Collections.Generic;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    // Every enabled TutorialAnchor, in enable order. Static rather than injected: anchors sit on game
    // prefabs and world objects the container never builds (same idea as Selectable.allSelectablesArray).
    internal static class TutorialAnchorSet
    {
        private static readonly List<TutorialAnchor> Anchors = new();

        public static int Count => Anchors.Count;

        public static TutorialAnchor Get(int index) => Anchors[index];

        public static void Add(TutorialAnchor anchor)
        {
            if (!Anchors.Contains(anchor)) Anchors.Add(anchor);
        }

        public static void Remove(TutorialAnchor anchor) => Anchors.Remove(anchor);

        // Enter Play Mode with domain reload off keeps statics: drop anchors from the previous session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlayModeEnter() => Anchors.Clear();
    }
}
