using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor.PropertyTesting
{
    /// <summary>The property runner itself: reproducible, finds planted bugs, shrinks them to the simplest case.</summary>
    public class PropertyTests
    {
        private static readonly PropertySettings Fixed = new PropertySettings(1234, 200, false);

        /// <summary>Runs a property that is expected to fail; returns the last failing value (= the shrunk case).</summary>
        private static (T minimal, PropertyFailedException error) RunFailing<T>(Gen<T> gen, Func<T, bool> holds)
        {
            var lastFailing = default(T);
            var error = Assert.Throws<PropertyFailedException>(() => Property.Run(gen, value =>
            {
                if (holds(value)) return;
                lastFailing = value;
                throw new InvalidOperationException("planted bug");
            }, Fixed, "planted"));
            return (lastFailing, error);
        }

        [Test, Invariant("UIF-TESTING-01")]
        public void Run_SameSeed_GeneratesTheSameCases()
        {
            var gen = Gen.Zip(Gen.Int(-1000, 1000), Gen.ListOf(Gen.Int(0, 9), 0, 8));
            var first = new List<string>();
            var second = new List<string>();
            Property.Run(gen, v => first.Add(ValueFormatter.Describe(v)), Fixed, "a");
            Property.Run(gen, v => second.Add(ValueFormatter.Describe(v)), Fixed, "b");
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first.Distinct().Count(), Is.GreaterThan(100), "cases should vary");
        }

        [Test, Invariant("UIF-TESTING-01")]
        public void Fnv1a_IsTheStandardStableHash() =>
            Assert.That(unchecked((uint)PropertySettings.Fnv1a("a")), Is.EqualTo(0xE40C292Cu));

        [Test]
        public void ForAll_PropertyThatHolds_DoesNotThrow() =>
            Property.ForAll(Gen.Int(0, 100), Gen.Int(0, 100), (a, b) => Assert.That(a + b, Is.EqualTo(b + a)));

        [Test, Invariant("UIF-TESTING-02")]
        public void Run_IntBug_ShrinksToTheBoundary()
        {
            var (minimal, _) = RunFailing(Gen.Int(0, 100000), x => x < 500);
            Assert.That(minimal, Is.EqualTo(500));
        }

        [Test, Invariant("UIF-TESTING-02")]
        public void Run_ListBug_ShrinksToTheFewestSmallestItems()
        {
            // Properties with one simplest failing case, so the expected result is exact.
            var (tooLong, _) = RunFailing(Gen.ListOf(Gen.Int(0, 100), 0, 30), list => list.Count < 3);
            Assert.That(tooLong, Is.EqualTo(new[] { 0, 0, 0 }), ValueFormatter.Describe(tooLong));
            var (tooBig, _) = RunFailing(Gen.ListOf(Gen.Int(0, 100), 0, 30), list => list.All(x => x < 50));
            Assert.That(tooBig, Is.EqualTo(new[] { 50 }), ValueFormatter.Describe(tooBig));
        }

        [Test, Invariant("UIF-TESTING-02")]
        public void Run_MappedGenerator_ShrinksThroughItsSource()
        {
            var (minimal, _) = RunFailing(Gen.Int(0, 100000).Select(x => x * 2), x => x < 300);
            Assert.That(minimal, Is.EqualTo(300));
        }

        [Test, Invariant("UIF-TESTING-02")]
        public void Run_Failure_ReportsSeedMinimalCaseAndCause()
        {
            var (_, error) = RunFailing(Gen.Int(0, 1000), x => x < 7);
            StringAssert.Contains("seed 1234", error.Message);
            StringAssert.Contains("Minimal case after", error.Message);
            StringAssert.Contains(": 7", error.Message);
            StringAssert.Contains($"{PropertySettings.SeedVariable}=1234", error.Message);
            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void Resolve_SeedVariable_OverridesTheNameSeed()
        {
            var seedBefore = Environment.GetEnvironmentVariable(PropertySettings.SeedVariable);
            var exploreBefore = Environment.GetEnvironmentVariable(PropertySettings.ExploreVariable);
            try
            {
                Environment.SetEnvironmentVariable(PropertySettings.ExploreVariable, null);
                Environment.SetEnvironmentVariable(PropertySettings.SeedVariable, "42");
                Assert.That(PropertySettings.Resolve("X.cs", "Y", 10).Seed, Is.EqualTo(42));
                // An explore failure reproduces only if the fixed seed keeps the explore case count.
                Environment.SetEnvironmentVariable(PropertySettings.ExploreVariable, "1");
                var replay = PropertySettings.Resolve("X.cs", "Y", 10);
                Assert.That((replay.Seed, replay.Iterations, replay.Explore), Is.EqualTo((42, 100, true)));
            }
            finally
            {
                Environment.SetEnvironmentVariable(PropertySettings.SeedVariable, seedBefore);
                Environment.SetEnvironmentVariable(PropertySettings.ExploreVariable, exploreBefore);
            }
            Assert.That(PropertySettings.TestName("C:/a/X.cs", "Y"), Is.EqualTo(PropertySettings.TestName("D:/b/X.cs", "Y")),
                "the default seed must not depend on the machine's folder");
        }
    }
}
