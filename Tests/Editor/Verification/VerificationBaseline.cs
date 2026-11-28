using System.Collections.Generic;

namespace Sinkii09.UIFramework.Tests.Editor.Verification
{
    /// <summary>
    /// <c>Tests/Verification/verification-baseline.txt</c>: the verification debt frozen on 2026-11-28.
    /// Sections: <c>[pending]</c> IDs, <c>[existing]</c> covered rows of that day, <c>[files]</c> of pending folders.
    /// </summary>
    internal sealed class VerificationBaseline
    {
        public HashSet<string> PendingIds { get; } = new HashSet<string>();
        public HashSet<string> ExistingIds { get; } = new HashSet<string>();
        public HashSet<string> Files { get; } = new HashSet<string>();

        public static VerificationBaseline Parse(string text)
        {
            var baseline = new VerificationBaseline();
            HashSet<string> section = null;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                switch (line)
                {
                    case "[pending]": section = baseline.PendingIds; continue;
                    case "[existing]": section = baseline.ExistingIds; continue;
                    case "[files]": section = baseline.Files; continue;
                }
                section?.Add(line);
            }
            return baseline;
        }
    }
}
