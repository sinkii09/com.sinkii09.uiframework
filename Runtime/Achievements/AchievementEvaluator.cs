using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    /// <summary>
    /// Compares the game's numbers with the achievement thresholds. The game owns the numbers, the save and the UI:
    /// call it at boot and ignore the result (silent catch-up for older saves), and after a win and show the result.
    /// Allocates; not for per-frame use.
    /// </summary>
    public static class AchievementEvaluator
    {
        /// <summary>
        /// Raises <paramref name="tiers"/> to what the values are worth and returns every tier reached by this call,
        /// ascending per achievement, in definition order. A tier never goes down and is never returned twice, also when
        /// a later version changes the thresholds. If anything throws, <paramref name="tiers"/> is unchanged.
        /// </summary>
        /// <param name="valueOf">The current value of an achievement id.</param>
        /// <param name="tiers">
        /// The saved state: id to highest tier reached. Ids without a definition are left alone. A platform SDK syncs
        /// from this at sign-in, since tiers earned earlier are not returned again.
        /// </param>
        public static IReadOnlyList<AchievementTier> Evaluate(IReadOnlyList<AchievementDefinition> definitions,
            Func<string, int> valueOf, IDictionary<string, int> tiers)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            if (valueOf == null) throw new ArgumentNullException(nameof(valueOf));
            if (tiers == null) throw new ArgumentNullException(nameof(tiers));

            // Everything that can throw runs before the first write.
            var reached = new int[definitions.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reached.Length; i++)
            {
                var definition = definitions[i];
                if (definition == null) throw new ArgumentException($"Achievement definition {i} is null.", nameof(definitions));
                if (!ids.Add(definition.Id))
                    throw new ArgumentException($"Achievement id '{definition.Id}' is defined twice.", nameof(definitions));
                reached[i] = definition.TierFor(valueOf(definition.Id));
            }

            var unlocked = new List<AchievementTier>();
            for (int i = 0; i < reached.Length; i++)
            {
                string id = definitions[i].Id;
                // A broken save can hold a negative tier.
                int had = tiers.TryGetValue(id, out int stored) ? Math.Max(0, stored) : 0;
                if (reached[i] <= had) continue;
                for (int tier = had + 1; tier <= reached[i]; tier++) unlocked.Add(new AchievementTier(id, tier));
                tiers[id] = reached[i];
            }

            return unlocked;
        }
    }
}
