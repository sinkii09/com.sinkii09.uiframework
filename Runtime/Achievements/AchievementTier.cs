namespace Sinkii09.UIFramework
{
    /// <summary>One newly reached tier of an achievement.</summary>
    public readonly struct AchievementTier
    {
        public AchievementTier(string id, int tier)
        {
            Id = id;
            Tier = tier;
        }

        public string Id { get; }

        /// <summary>1-based.</summary>
        public int Tier { get; }

        public override string ToString() => $"{Id}#{Tier}";
    }
}
