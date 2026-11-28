using System;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// Marks a test as the check for one or more invariants listed in a verification map
    /// (the framework's <c>Tests/Verification/verification-map.md</c>, or a game's <c>docs/games/&lt;G&gt;/invariants.md</c>).
    /// Architecture tests match these IDs against the map, so a listed invariant without a test, or a test
    /// pointing at an unlisted ID, fails the suite.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
    public sealed class InvariantAttribute : Attribute
    {
        public InvariantAttribute(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Invariant id must not be empty.", nameof(id));
            Id = id;
        }

        /// <summary>Map ID, e.g. <c>UIF-TUT-01</c>.</summary>
        public string Id { get; }
    }
}
