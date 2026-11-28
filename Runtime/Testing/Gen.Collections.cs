using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework.Testing
{
    public static partial class Gen
    {
        /// <summary>
        /// A list of <paramref name="minCount"/>..<paramref name="maxCount"/> items. Shrinks by dropping items
        /// (halves first, then one by one), then by shrinking each item.
        /// </summary>
        public static Gen<IReadOnlyList<T>> ListOf<T>(Gen<T> item, int minCount, int maxCount)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (minCount < 0 || minCount > maxCount) throw new ArgumentException($"bad count range {minCount}..{maxCount}");
            return new Gen<IReadOnlyList<T>>(r =>
            {
                var count = NextInclusive(r, minCount, maxCount);
                var items = new List<Shrinkable<T>>(count);
                for (var i = 0; i < count; i++) items.Add(item.Sample(r));
                return ListTree(items, minCount);
            });
        }

        /// <summary>Picks one generator at random. Shrinks within the picked one, never across.</summary>
        public static Gen<T> Choose<T>(params Gen<T>[] gens)
        {
            if (gens == null || gens.Length == 0) throw new ArgumentException("Choose needs at least one generator.");
            var copy = (Gen<T>[])gens.Clone();
            return new Gen<T>(r => copy[r.Next(copy.Length)].Sample(r));
        }

        /// <summary>A pair; shrinks the first value, then the second.</summary>
        public static Gen<(T1, T2)> Zip<T1, T2>(Gen<T1> first, Gen<T2> second) =>
            new Gen<(T1, T2)>(r => PairTree(first.Sample(r), second.Sample(r)));

        public static Gen<(T1, T2, T3)> Zip<T1, T2, T3>(Gen<T1> first, Gen<T2> second, Gen<T3> third) =>
            Zip(Zip(first, second), third).Select(t => (t.Item1.Item1, t.Item1.Item2, t.Item2));

        private static Shrinkable<(T1, T2)> PairTree<T1, T2>(Shrinkable<T1> a, Shrinkable<T2> b) =>
            new Shrinkable<(T1, T2)>((a.Value, b.Value), () => PairChildren(a, b));

        private static IEnumerable<Shrinkable<(T1, T2)>> PairChildren<T1, T2>(Shrinkable<T1> a, Shrinkable<T2> b)
        {
            foreach (var smallerA in a.Children) yield return PairTree(smallerA, b);
            foreach (var smallerB in b.Children) yield return PairTree(a, smallerB);
        }

        private static Shrinkable<IReadOnlyList<T>> ListTree<T>(List<Shrinkable<T>> items, int minCount)
        {
            var values = new List<T>(items.Count);
            for (var i = 0; i < items.Count; i++) values.Add(items[i].Value);
            return new Shrinkable<IReadOnlyList<T>>(values, () => ListChildren(items, minCount));
        }

        private static IEnumerable<Shrinkable<IReadOnlyList<T>>> ListChildren<T>(List<Shrinkable<T>> items, int minCount)
        {
            var count = items.Count;
            // Drop big chunks first: long command sequences shrink in a few steps instead of one item at a time.
            for (var chunk = count / 2; chunk >= 1; chunk /= 2)
            {
                if (count - chunk < minCount) continue;
                for (var start = 0; start + chunk <= count; start += chunk)
                {
                    var rest = new List<Shrinkable<T>>(items);
                    rest.RemoveRange(start, chunk);
                    yield return ListTree(rest, minCount);
                }
            }
            for (var i = 0; i < count; i++)
            {
                foreach (var smaller in items[i].Children)
                {
                    var copy = new List<Shrinkable<T>>(items) { [i] = smaller };
                    yield return ListTree(copy, minCount);
                }
            }
        }
    }
}
