using System;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>A property found a failing case. The message holds the seed and the shrunk case.</summary>
    public sealed class PropertyFailedException : Exception
    {
        public PropertyFailedException(string message, Exception inner) : base(message, inner) { }
    }
}
