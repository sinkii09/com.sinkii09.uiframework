using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor
{
    public class AchievementEvaluatorTests
    {
        private const string A = "a", B = "b", Removed = "removed";

        [Test, Invariant("UIF-ACHIEVEMENTS-01")]
        public void Evaluate_AnyStoredTier_NeverGoesDown()
        {
            int storedAboveValue = 0;
            Property.ForAll(AchievementGen.Definition(A), Gen.Int(-5, 70), Gen.Int(-3, 6), (definition, value, stored) =>
            {
                var tiers = new Dictionary<string, int> { [A] = stored, [Removed] = 2 };
                AchievementEvaluator.Evaluate(new[] { definition }, _ => value, tiers);

                int worth = definition.TierFor(value);
                if (stored > worth) storedAboveValue++;
                Assert.GreaterOrEqual(tiers[A], stored);
                Assert.AreEqual(Math.Max(worth, Math.Max(0, stored)), Math.Max(0, tiers[A]));
                Assert.AreEqual(2, tiers[Removed], "an id without a definition stays");
            });
            Assert.Greater(storedAboveValue, 0, "the hard case never came up");
        }

        [Test, Invariant("UIF-ACHIEVEMENTS-02")]
        public void Evaluate_ValuesAndThresholdsChangeBetweenCalls_EachTierReturnedOnce()
        {
            var command = Gen.Zip(AchievementGen.Definition(A), AchievementGen.Definition(B), Gen.Int(-5, 70))
                .Select(t => (StatefulCommand<HashSet<string>, Dictionary<string, int>>)new EvaluateCommand(t.Item1, t.Item2, t.Item3));
            StatefulProperty.Check(() => new HashSet<string>(), () => new Dictionary<string, int>(), command);
        }

        [Test, Invariant("UIF-ACHIEVEMENTS-03")]
        public void Evaluate_JumpOverTiers_ReturnsEachAscendingInDefinitionOrder()
        {
            int jumps = 0;
            Property.ForAll(Gen.Zip(AchievementGen.Definition(B), AchievementGen.Definition(A)), Gen.Int(0, 70), Gen.Int(-3, 4),
                (pair, value, stored) =>
                {
                    var definitions = new[] { pair.Item1, pair.Item2 };
                    var tiers = new Dictionary<string, int> { [B] = stored };
                    var unlocked = AchievementEvaluator.Evaluate(definitions, _ => value, tiers);

                    var expected = new List<string>();
                    for (int t = Math.Max(0, stored) + 1; t <= pair.Item1.TierFor(value); t++) expected.Add($"{B}#{t}");
                    if (expected.Count > 1) jumps++;
                    for (int t = 1; t <= pair.Item2.TierFor(value); t++) expected.Add($"{A}#{t}");
                    CollectionAssert.AreEqual(expected, unlocked.Select(u => u.ToString()).ToArray());
                });
            Assert.Greater(jumps, 0, "the hard case never came up");
        }

        [Test, Invariant("UIF-ACHIEVEMENTS-04")]
        public void Evaluate_LastDefinitionFails_ChangesNothing()
        {
            var a = new AchievementDefinition(A, 1);
            var b = new AchievementDefinition(B, 1);
            var tiers = new Dictionary<string, int>();

            Assert.Throws<InvalidOperationException>(() => AchievementEvaluator.Evaluate(new[] { a, b },
                id => id == A ? 5 : throw new InvalidOperationException(), tiers));
            Assert.Throws<ArgumentException>(() => AchievementEvaluator.Evaluate(new[] { a, a }, _ => 5, tiers));
            Assert.Throws<ArgumentException>(() => AchievementEvaluator.Evaluate(new[] { a, null }, _ => 5, tiers));
            Assert.IsEmpty(tiers);

            // The same first definition does rise when nothing fails.
            Assert.AreEqual(1, AchievementEvaluator.Evaluate(new[] { a }, _ => 5, tiers).Count);
        }

        [Test]
        public void Evaluate_NullArgument_Throws()
        {
            var definitions = new[] { new AchievementDefinition(A, 1) };
            var tiers = new Dictionary<string, int>();
            Assert.Throws<ArgumentNullException>(() => AchievementEvaluator.Evaluate(null, _ => 1, tiers));
            Assert.Throws<ArgumentNullException>(() => AchievementEvaluator.Evaluate(definitions, null, tiers));
            Assert.Throws<ArgumentNullException>(() => AchievementEvaluator.Evaluate(definitions, _ => 1, null));
        }

        // New thresholds on every call stand for a new game version over the same save. The model is every tier returned so far.
        private sealed class EvaluateCommand : StatefulCommand<HashSet<string>, Dictionary<string, int>>
        {
            private readonly AchievementDefinition[] _definitions;
            private readonly int _value;

            public EvaluateCommand(AchievementDefinition a, AchievementDefinition b, int value)
            {
                _definitions = new[] { a, b };
                _value = value;
            }

            public override void Run(HashSet<string> returned, Dictionary<string, int> tiers)
            {
                foreach (var tier in AchievementEvaluator.Evaluate(_definitions, _ => _value, tiers))
                    Assert.IsTrue(returned.Add(tier.ToString()), $"{tier} returned twice");
                Assert.IsEmpty(AchievementEvaluator.Evaluate(_definitions, _ => _value, tiers), "the same values again");
            }

            public override void Check(HashSet<string> returned, Dictionary<string, int> tiers) =>
                Assert.AreEqual(tiers.Values.Sum(), returned.Count, "every stored tier was returned");

            public override string ToString() => $"Evaluate(value {_value}, tiers {_definitions[0].TierCount}/{_definitions[1].TierCount})";
        }
    }
}
