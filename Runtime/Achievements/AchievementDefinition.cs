using System;

namespace Sinkii09.UIFramework
{
    /// <summary>
    /// One achievement: a number the game already has (stars, wins) and the thresholds that earn tier 1, 2, 3...
    /// Saved progress is keyed by <see cref="Id"/> and tier number, so after shipping only append tiers, and never
    /// reuse an id for something else.
    /// </summary>
    public sealed class AchievementDefinition
    {
        private readonly int[] _thresholds;

        /// <param name="id">Saved in the player's progress: never change it after shipping.</param>
        /// <param name="thresholds">The value each tier needs, strictly rising, the first at least 1.</param>
        public AchievementDefinition(string id, params int[] thresholds)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An achievement needs an id.", nameof(id));
            if (thresholds == null || thresholds.Length == 0)
                throw new ArgumentException($"Achievement '{id}' needs at least one threshold.", nameof(thresholds));

            int previous = 0;
            foreach (int threshold in thresholds)
            {
                if (threshold <= previous)
                    throw new ArgumentException(
                        $"Achievement '{id}': thresholds must be at least 1 and strictly rise, got {string.Join(", ", thresholds)}.",
                        nameof(thresholds));
                previous = threshold;
            }

            Id = id;
            _thresholds = (int[])thresholds.Clone();
        }

        public string Id { get; }

        public int TierCount => _thresholds.Length;

        /// <summary>The value that earns <paramref name="tier"/> (1..<see cref="TierCount"/>).</summary>
        public int ThresholdOf(int tier)
        {
            if (tier < 1 || tier > _thresholds.Length)
                throw new ArgumentOutOfRangeException(nameof(tier), tier, $"Achievement '{Id}' has tiers 1..{_thresholds.Length}.");
            return _thresholds[tier - 1];
        }

        /// <summary>
        /// The tier <paramref name="value"/> is worth now, 0 for none. The player may own a higher one, earned before a
        /// threshold was raised: show the saved tier, not this.
        /// </summary>
        public int TierFor(int value)
        {
            int tier = 0;
            while (tier < _thresholds.Length && value >= _thresholds[tier]) tier++;
            return tier;
        }
    }
}
