using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// Factory for shrinkable generators. Numbers shrink toward 0 (or the bound nearest 0), bools toward false,
    /// <see cref="Elements{T}"/> toward earlier items; lists are in <c>Gen.Collections.cs</c>.
    /// </summary>
    public static partial class Gen
    {
        /// <summary>Uniform int in [<paramref name="min"/>, <paramref name="max"/>], both inclusive.</summary>
        public static Gen<int> Int(int min, int max)
        {
            if (min > max) throw new ArgumentException($"min {min} > max {max}");
            var target = ShrinkTarget(min, max);
            return new Gen<int>(r => IntTree(NextInclusive(r, min, max), target));
        }

        /// <summary>Uniform float in [<paramref name="min"/>, <paramref name="max"/>] (float rounding can return max).</summary>
        public static Gen<float> Float(float min, float max)
        {
            if (!(min <= max)) throw new ArgumentException($"min {min} > max {max}");
            var target = min > 0f ? min : max < 0f ? max : 0f;
            return new Gen<float>(r => FloatTree((float)(min + r.NextDouble() * (max - min)), target, 0));
        }

        public static Gen<bool> Bool() =>
            new Gen<bool>(r => r.Next(2) == 1 ? new Shrinkable<bool>(true, () => new[] { new Shrinkable<bool>(false) }) : new Shrinkable<bool>(false));

        public static Gen<T> Constant<T>(T value) => new Gen<T>(_ => new Shrinkable<T>(value));

        /// <summary>One of <paramref name="items"/>; shrinks toward the first item.</summary>
        public static Gen<T> Elements<T>(params T[] items)
        {
            if (items == null || items.Length == 0) throw new ArgumentException("Elements needs at least one item.");
            var copy = (T[])items.Clone();
            return new Gen<T>(r => IndexTree(r.Next(copy.Length), copy));
        }

        private static int ShrinkTarget(int min, int max) => min > 0 ? min : max < 0 ? max : 0;

        private static int NextInclusive(Random random, int min, int max)
        {
            var span = (long)max - min + 1;
            var offset = (long)(random.NextDouble() * span);
            return (int)Math.Min(min + offset, max);
        }

        private static Shrinkable<int> IntTree(int value, int target) =>
            new Shrinkable<int>(value, () => Towards(target, value, c => IntTree(c, target)));

        /// <summary>The target first, then values ever closer to <paramref name="value"/> (halving the gap).</summary>
        private static IEnumerable<Shrinkable<int>> Towards(int target, int value, Func<int, Shrinkable<int>> tree)
        {
            if (value == target) yield break;
            yield return tree(target);
            for (var gap = ((long)value - target) / 2; gap != 0; gap /= 2)
                yield return tree((int)(value - gap));
        }

        private static Shrinkable<float> FloatTree(float value, float target, int depth) =>
            new Shrinkable<float>(value, () => FloatChildren(value, target, depth));

        private static IEnumerable<Shrinkable<float>> FloatChildren(float value, float target, int depth)
        {
            // Bounded: floats can halve forever, and a 1e-4 gap is as simple as a failing case needs to get.
            if (depth > 30 || Math.Abs(value - target) < 1e-4f) yield break;
            yield return FloatTree(target, target, depth + 1);
            yield return FloatTree(value - (value - target) / 2f, target, depth + 1);
        }

        private static Shrinkable<T> IndexTree<T>(int index, T[] items) =>
            new Shrinkable<T>(items[index], () => IndexChildren(index, items));

        private static IEnumerable<Shrinkable<T>> IndexChildren<T>(int index, T[] items)
        {
            for (var i = 0; i < index; i++) yield return IndexTree(i, items);
        }
    }
}
