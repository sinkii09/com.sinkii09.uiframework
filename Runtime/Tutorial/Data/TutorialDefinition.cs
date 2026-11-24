using System.Collections.Generic;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>A first-time tutorial: when it may start, and its steps.</summary>
    [CreateAssetMenu(menuName = "UIFramework/Tutorial/Tutorial Definition", fileName = "Tutorial")]
    public sealed class TutorialDefinition : ScriptableObject
    {
        [Tooltip("Never change after shipping: saved progress is keyed by it.")]
        public string Id;
        [Tooltip("Bump when the steps change; an interrupted run of an older version restarts from the first step.")]
        [Min(1)] public int Version = 1;
        [Tooltip("Higher shows first when several are waiting.")]
        public int Priority;
        [Tooltip("ITutorialService.Signal(id) that queues this tutorial.")]
        public string TriggerSignal;
        [Tooltip("Tutorial ids that must be completed first.")]
        public List<string> Prerequisites = new();
        [Tooltip("Contexts (ITutorialService.SetContext) it may run in. Empty = any.")]
        public List<string> AllowedContexts = new();
        [Tooltip("Optional predicate id checked when the tutorial is about to start.")]
        public string EligibilityPredicate;
        public TutorialCommitPolicy CommitPolicy;
        public List<TutorialStep> Steps = new();

        internal bool AllowsContext(string context)
        {
            if (AllowedContexts == null || AllowedContexts.Count == 0) return true;
            for (int i = 0; i < AllowedContexts.Count; i++)
                if (AllowedContexts[i] == context) return true;
            return false;
        }

        internal int IndexOfStep(string stepId)
        {
            if (string.IsNullOrEmpty(stepId)) return -1;
            for (int i = 0; i < Steps.Count; i++)
                if (Steps[i] != null && Steps[i].Id == stepId) return i;
            return -1;
        }

        // The nearest step at or before index that is safe to resume from; 0 when none is (the validator
        // requires step 0 to be safe, so this is only a backstop).
        internal int SafeStepAtOrBefore(int index)
        {
            for (int i = Mathf.Min(index, Steps.Count - 1); i >= 0; i--)
                if (Steps[i] != null && Steps[i].IsSafeResume) return i;
            return 0;
        }
    }
}
