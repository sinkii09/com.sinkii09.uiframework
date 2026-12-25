using System.Collections.Generic;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor
{
    /// <summary>Random achievement definitions of 1-4 tiers, thresholds up to 60.</summary>
    internal static class AchievementGen
    {
        public static Gen<AchievementDefinition> Definition(string id) =>
            Gen.ListOf(Gen.Int(1, 15), 1, 4).Select(steps => Build(id, steps));

        private static AchievementDefinition Build(string id, IReadOnlyList<int> steps)
        {
            var thresholds = new int[steps.Count];
            int sum = 0;
            for (int i = 0; i < steps.Count; i++) thresholds[i] = sum += steps[i];
            return new AchievementDefinition(id, thresholds);
        }
    }
}
