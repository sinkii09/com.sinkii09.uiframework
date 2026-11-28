using System.Collections.Generic;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor.PropertyTesting
{
    /// <summary>The sequence runner: a stack with a planted capacity bug must be caught and shrunk to the 4 pushes that break it.</summary>
    public class StatefulPropertyTests
    {
        /// <summary>System under test: a stack that silently drops the 4th item (the planted bug) unless fixed.</summary>
        private sealed class BuggyStack
        {
            private readonly List<int> _items = new List<int>();
            private readonly bool _fixed;
            public BuggyStack(bool isFixed) => _fixed = isFixed;
            public int Count => _items.Count;
            public void Push(int value) { if (_fixed || _items.Count < 3) _items.Add(value); }
            public int Pop() { var top = _items[_items.Count - 1]; _items.RemoveAt(_items.Count - 1); return top; }
        }

        private sealed class Push : StatefulCommand<List<int>, BuggyStack>
        {
            private readonly int _value;
            public Push(int value) => _value = value;
            public override void Run(List<int> model, BuggyStack system) { system.Push(_value); model.Add(_value); }
            public override string ToString() => $"Push({_value})";
        }

        private sealed class Pop : StatefulCommand<List<int>, BuggyStack>
        {
            public override bool CanRun(List<int> model) => model.Count > 0;
            public override void Run(List<int> model, BuggyStack system)
            {
                var expected = model[model.Count - 1];
                model.RemoveAt(model.Count - 1);
                Assert.That(system.Pop(), Is.EqualTo(expected));
            }
        }

        private static readonly Gen<StatefulCommand<List<int>, BuggyStack>> Commands = Gen.Choose(
            Gen.Int(0, 9).Select(v => (StatefulCommand<List<int>, BuggyStack>)new Push(v)),
            Gen.Constant<StatefulCommand<List<int>, BuggyStack>>(new Pop()));

        private static void CountMatches(List<int> model, BuggyStack system) => Assert.That(system.Count, Is.EqualTo(model.Count));

        [Test]
        public void Check_CorrectSystem_Passes() =>
            StatefulProperty.Check(() => new List<int>(), () => new BuggyStack(true), Commands, invariant: CountMatches);

        [Test, Invariant("UIF-TESTING-03")]
        public void Check_PlantedBug_ShrinksToTheFewestStepsAndShowsThem()
        {
            var error = Assert.Throws<PropertyFailedException>(() =>
                StatefulProperty.Check(() => new List<int>(), () => new BuggyStack(false), Commands, invariant: CountMatches));
            var steps = ((StatefulStepFailedException)error.InnerException).Steps;
            Assert.That(steps, Is.EqualTo(new[] { "Push(0)", "Push(0)", "Push(0)", "Push(0)" }), error.Message);
            StringAssert.Contains("4. Push(0)", error.Message);
        }
    }
}
