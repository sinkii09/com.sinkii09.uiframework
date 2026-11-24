using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>One step of a tutorial or one rung of a hint. The visual parts combine freely.</summary>
    /// <remarks>Plain fields only (no SerializeReference) so IL2CPP stripping and JsonUtility never see a polymorphic type.</remarks>
    [Serializable]
    public sealed class TutorialStep
    {
        public const float DefaultTargetTimeoutSeconds = 3f;

        [Tooltip("Unique inside its tutorial. Saved as the resume point, so do not rename shipped safe steps.")]
        public string Id;

        [Header("Target")]
        [Tooltip("Id of a TutorialAnchor. Empty = no target (a centred message).")]
        public string TargetId;
        [Tooltip("Optional: picks one anchor among several with the same id (e.g. a list row's data id).")]
        public string DataKey;
        [Tooltip("Tried when the target does not appear in time. Matched without a data key.")]
        public string FallbackTargetId;
        [Min(0f)] public float TargetTimeoutSeconds = DefaultTargetTimeoutSeconds;
        public TutorialTargetMissing OnTargetMissing;

        [Header("Visual parts")]
        public bool Dim = true;
        public TutorialBubble Bubble = new();
        public TutorialHandMode Hand;
        public List<TutorialHandPoint> HandPath = new();
        public bool Pulse;

        [Header("Flow")]
        [Tooltip("Only the hole is clickable. Needs Dim and a target; a skip button is always shown.")]
        public bool Blocking;
        [Tooltip("A run interrupted later resumes here. The first step must be safe.")]
        public bool IsSafeResume;
        public TutorialCompleteOn CompleteOn;
        [Tooltip("Signal id or predicate id, for CompleteOn Signal / Predicate.")]
        public string CompleteId;
        [Tooltip("For CompleteOn Timer.")]
        [Min(0f)] public float Seconds;
        public TutorialEarlyAction EarlyAction;

        public bool HasTarget => !string.IsNullOrEmpty(TargetId);
        public bool HasFallback => !string.IsNullOrEmpty(FallbackTargetId);
    }
}
