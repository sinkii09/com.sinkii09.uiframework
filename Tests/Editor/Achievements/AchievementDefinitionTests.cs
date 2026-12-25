using System;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor
{
    public class AchievementDefinitionTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Constructor_BlankId_Throws(string id) =>
            Assert.Throws<ArgumentException>(() => new AchievementDefinition(id, 1));

        [TestCase(new int[0])]
        [TestCase(new[] { 0 })]
        [TestCase(new[] { -1, 5 })]
        [TestCase(new[] { 5, 5 })]
        [TestCase(new[] { 5, 4 })]
        [TestCase(null)]
        public void Constructor_BadThresholds_Throws(int[] thresholds) =>
            Assert.Throws<ArgumentException>(() => new AchievementDefinition("a", thresholds));

        [Test]
        public void Constructor_CallerChangesItsArray_DefinitionKeepsItsOwn()
        {
            var thresholds = new[] { 1, 2 };
            var definition = new AchievementDefinition("a", thresholds);
            thresholds[0] = 99;
            Assert.AreEqual(1, definition.ThresholdOf(1));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void ThresholdOf_TierOutOfRange_Throws(int tier) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new AchievementDefinition("a", 1, 2).ThresholdOf(tier));

        [Test, Invariant("UIF-ACHIEVEMENTS-05")]
        public void TierFor_AnyValue_HoldsTierExactlyWhenValueReachesItsThreshold() =>
            Property.ForAll(AchievementGen.Definition("a"), Gen.Int(-5, 70), (definition, value) =>
            {
                int tier = definition.TierFor(value);
                for (int t = 1; t <= definition.TierCount; t++)
                    Assert.AreEqual(value >= definition.ThresholdOf(t), tier >= t, $"tier {t} at value {value}");
            });
    }
}
