using System;
using System.Collections.Generic;
using System.Linq;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// A generated value plus a lazy list of simpler candidates (a rose tree). Shrinking walks this tree:
    /// because <see cref="Map{TOut}"/> maps the whole tree, a mapped generator still shrinks through its source.
    /// </summary>
    public readonly struct Shrinkable<T>
    {
        private readonly Func<IEnumerable<Shrinkable<T>>> _children;

        public Shrinkable(T value, Func<IEnumerable<Shrinkable<T>>> children = null)
        {
            Value = value;
            _children = children;
        }

        public T Value { get; }

        /// <summary>Simpler candidates, simplest first. Empty when the value cannot shrink.</summary>
        public IEnumerable<Shrinkable<T>> Children => _children?.Invoke() ?? Enumerable.Empty<Shrinkable<T>>();

        public Shrinkable<TOut> Map<TOut>(Func<T, TOut> map)
        {
            var self = this;
            return new Shrinkable<TOut>(map(Value), () => self.Children.Select(c => c.Map(map)));
        }
    }
}
