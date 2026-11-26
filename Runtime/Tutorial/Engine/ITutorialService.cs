using System;

namespace Sinkii09.UIFramework
{
    /// <summary>First-time tutorials and on-request hints. Resolves to a no-op service when the module is not configured.</summary>
    /// <remarks>
    /// The game tags targets with anchors, reports what the player does with <see cref="Signal"/>, names the
    /// current place with <see cref="SetContext"/>, and registers the conditions its data refers to. Progress
    /// is per device. Only one tutorial runs at a time, and a hint never shows while one does.
    /// </remarks>
    public interface ITutorialService
    {
        /// <summary>False stops anything new from showing and sends a running tutorial back to its safe step.</summary>
        bool Enabled { get; set; }

        /// <summary>The value last passed to <see cref="SetContext"/>, or null.</summary>
        string Context { get; }

        /// <summary>The running tutorial's id, or null (also null while a hint shows).</summary>
        string ActiveTutorialId { get; }

        bool IsShowingHint { get; }

        /// <summary>Static ghost hand, no hole animation, steady ring. Saved per device by the built-in service.</summary>
        bool ReducedMotion { get; set; }

        /// <summary>Names where the player is (e.g. "map", "level"). A tutorial whose AllowedContexts exclude it is interrupted.</summary>
        void SetContext(string context);

        /// <summary>Something happened: queues tutorials triggered by it and completes a step waiting on it.</summary>
        /// <param name="key">Optional data key; a step with a DataKey only accepts the same key.</param>
        void Signal(string signalId, string key = null);

        void RegisterPredicate(string predicateId, Func<bool> predicate);
        void UnregisterPredicate(string predicateId);

        bool IsCompleted(string tutorialId);

        /// <summary>Shows the lesson's next hint rung. False when a tutorial or hint is running, the cap is reached or the lesson is unknown.</summary>
        bool RequestHint(string lessonId);

        /// <summary>Ends the running tutorial or hint; a skipped tutorial is saved exactly as a finished one.</summary>
        void SkipActive();

        /// <summary>Forgets all progress on this device (debug and settings "replay tutorials").</summary>
        void ResetProgress();
    }
}
