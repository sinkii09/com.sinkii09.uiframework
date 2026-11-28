using System;
using System.Collections.Generic;
using System.Text;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>A sequence step failed; the message numbers the steps that ran, the last one failed.</summary>
    public sealed class StatefulStepFailedException : Exception
    {
        public StatefulStepFailedException(IReadOnlyList<string> ran, Exception inner) : base(Trace(ran, inner), inner)
        {
            Steps = ran;
        }

        public IReadOnlyList<string> Steps { get; }

        private static string Trace(IReadOnlyList<string> ran, Exception inner)
        {
            var text = new StringBuilder("Steps that ran:");
            for (var i = 0; i < ran.Count; i++) text.Append($"\n  {i + 1}. {ran[i]}");
            return text.Append($"\nStep {ran.Count} failed: {inner.GetType().Name}: {inner.Message}").ToString();
        }
    }
}
