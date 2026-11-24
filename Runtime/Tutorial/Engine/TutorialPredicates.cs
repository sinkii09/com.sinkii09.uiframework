using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    // Game conditions by id: data names a predicate, the game registers the code. Evaluated every frame
    // while a step waits on one, so a missing or throwing predicate is reported once per id, not per frame.
    internal sealed class TutorialPredicates
    {
        private readonly Dictionary<string, Func<bool>> _predicates = new();
        private readonly HashSet<string> _reported = new();
        private readonly Action<string> _logError;

        public TutorialPredicates(Action<string> logError)
        {
            _logError = logError ?? (_ => { });
        }

        public void Register(string id, Func<bool> predicate)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Predicate id is empty.", nameof(id));
            _predicates[id] = predicate ?? throw new ArgumentNullException(nameof(predicate));
            _reported.Remove(id);
        }

        public void Unregister(string id)
        {
            if (!string.IsNullOrEmpty(id)) _predicates.Remove(id);
        }

        // False for an unknown id or a predicate that throws; owner/step only name the error.
        public bool Evaluate(string id, string ownerId, string stepId)
        {
            if (string.IsNullOrEmpty(id) || !_predicates.TryGetValue(id, out var predicate))
            {
                // Checked before formatting: this runs every frame, and the message is only built once.
                if (FirstReport(id))
                    _logError($"[Tutorial] Predicate '{id}' is not registered ('{ownerId}', step '{stepId}'); reads as false.");
                return false;
            }

            try
            {
                return predicate();
            }
            // catch (Exception) on purpose: game code can throw anything; the tutorial must keep its way out.
            catch (Exception ex)
            {
                if (FirstReport(id))
                    _logError($"[Tutorial] Predicate '{id}' threw ('{ownerId}', step '{stepId}'); reads as false: {ex}");
                return false;
            }
        }

        private bool FirstReport(string id) => _reported.Add(id ?? string.Empty);
    }
}
