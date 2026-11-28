namespace Sinkii09.UIFramework.Testing
{
    /// <summary>One row of a verification map: <c>| ID | Module | Invariant | Kind | Status |</c>.</summary>
    public readonly struct VerificationRow
    {
        public VerificationRow(string id, string module, string invariant, string kind, string status, int line)
        {
            Id = id;
            Module = module;
            Invariant = invariant;
            Kind = kind;
            Status = status;
            Line = line;
        }

        public string Id { get; }

        /// <summary>Framework: folder under <c>Runtime/</c> (<c>(root)</c> for the top). Game: systems-index ID.</summary>
        public string Module { get; }

        public string Invariant { get; }

        /// <summary>property | stateful | example | static.</summary>
        public string Kind { get; }

        /// <summary>covered | pending | none: &lt;reason&gt;.</summary>
        public string Status { get; }

        /// <summary>1-based line in the map file, for error messages.</summary>
        public int Line { get; }

        public bool IsCovered => Status == "covered";
        public bool IsPending => Status == "pending";
        public bool IsNone => Status.StartsWith("none:") && Status.Substring("none:".Length).Trim().Length > 0;
    }
}
