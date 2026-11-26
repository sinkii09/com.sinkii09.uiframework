using System.Collections.Generic;
using System.Text;

namespace Sinkii09.UIFramework.Editor
{
    public enum TutorialIssueSeverity { Warning, Error }

    public readonly struct TutorialIssue
    {
        public readonly TutorialIssueSeverity Severity;
        /// <summary>Where: an asset name, then the tutorial/step path, e.g. <c>Tutorial 'intro' > step 'tap'</c>.</summary>
        public readonly string Location;
        public readonly string Message;

        public TutorialIssue(TutorialIssueSeverity severity, string location, string message)
        {
            Severity = severity;
            Location = location;
            Message = message;
        }

        public override string ToString() => $"[{Severity}] {Location}: {Message}";
    }

    /// <summary>The tutorial validator's findings. A game's EditMode test asserts <see cref="Errors"/> is empty.</summary>
    public sealed class TutorialValidationReport
    {
        private readonly List<TutorialIssue> _issues = new();

        public IReadOnlyList<TutorialIssue> Issues => _issues;
        // Read-only: games assert on these, and a mutable list would let a caller edit the report it reads.
        public IReadOnlyList<TutorialIssue> Errors => Filter(TutorialIssueSeverity.Error);
        public IReadOnlyList<TutorialIssue> Warnings => Filter(TutorialIssueSeverity.Warning);

        internal void Error(string location, string message) =>
            _issues.Add(new TutorialIssue(TutorialIssueSeverity.Error, location, message));

        internal void Warning(string location, string message) =>
            _issues.Add(new TutorialIssue(TutorialIssueSeverity.Warning, location, message));

        public override string ToString()
        {
            var text = new StringBuilder($"{Errors.Count} error(s), {Warnings.Count} warning(s)");
            foreach (var issue in _issues) text.Append('\n').Append(issue);
            return text.ToString();
        }

        private List<TutorialIssue> Filter(TutorialIssueSeverity severity)
        {
            var result = new List<TutorialIssue>();
            foreach (var issue in _issues)
                if (issue.Severity == severity) result.Add(issue);
            return result;
        }
    }
}
