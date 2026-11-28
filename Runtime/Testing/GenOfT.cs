using System;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// A generator of shrinkable values. Build them with the factory methods on <see cref="Gen"/>.
    /// </summary>
    public sealed class Gen<T>
    {
        private readonly Func<Random, Shrinkable<T>> _sample;

        public Gen(Func<Random, Shrinkable<T>> sample)
        {
            _sample = sample ?? throw new ArgumentNullException(nameof(sample));
        }

        /// <summary>Draws one value (with its shrink tree) from <paramref name="random"/>.</summary>
        public Shrinkable<T> Sample(Random random) => _sample(random);

        /// <summary>Maps generated values; shrinking still works through the source value.</summary>
        public Gen<TOut> Select<TOut>(Func<T, TOut> map) => new Gen<TOut>(r => _sample(r).Map(map));

        /// <summary>Alias of <see cref="Select{TOut}"/>.</summary>
        public Gen<TOut> Map<TOut>(Func<T, TOut> map) => Select(map);
    }
}
