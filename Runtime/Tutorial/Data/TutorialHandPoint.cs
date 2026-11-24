using System;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>One point of a ghost-hand drag: a target's centre plus an offset, or the step target when empty.</summary>
    [Serializable]
    public sealed class TutorialHandPoint
    {
        public string TargetId;
        /// <summary>In canvas reference pixels, added to the target's centre.</summary>
        public Vector2 Offset;
    }
}
