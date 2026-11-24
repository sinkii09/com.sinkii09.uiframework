using System;

namespace Sinkii09.UIFramework.Tests.Editor
{
    internal sealed class ThrowingTextResolver : ITutorialTextResolver
    {
        public string Resolve(string textOrKey) => throw new InvalidOperationException("text boom");
    }
}
