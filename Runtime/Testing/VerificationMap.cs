using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// Parses a verification map (markdown table) and checks its structure. Used by the framework's
    /// <c>VerificationMapArchitectureTests</c> and by the studio's per-game invariants test, so both read one format.
    /// </summary>
    public sealed class VerificationMap
    {
        private static readonly string[] KindNames = { "property", "stateful", "example", "static" };
        public static IReadOnlyList<string> Kinds => KindNames;
        private static readonly Regex IdPattern = new Regex(@"^[A-Z][A-Z0-9]*(-[A-Z0-9]+)*-\d{2}$");

        private VerificationMap(List<VerificationRow> rows, List<string> errors)
        {
            Rows = rows;
            Errors = errors;
        }

        public IReadOnlyList<VerificationRow> Rows { get; }

        /// <summary>Structural problems: bad ID, duplicate ID, unknown kind or status, wrong cell count.</summary>
        public IReadOnlyList<string> Errors { get; }

        public static VerificationMap Parse(string markdown)
        {
            var rows = new List<VerificationRow>();
            var errors = new List<string>();
            var seen = new HashSet<string>();
            var lines = (markdown ?? string.Empty).Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (!line.StartsWith("|") || IsHeaderOrRule(line)) continue;
                var cells = line.Trim('|').Split('|');
                if (cells.Length != 5)
                {
                    errors.Add($"line {i + 1}: expected 5 cells (ID | Module | Invariant | Kind | Status), found {cells.Length}");
                    continue;
                }
                var row = new VerificationRow(Cell(cells, 0), Cell(cells, 1), Cell(cells, 2), Cell(cells, 3), Cell(cells, 4), i + 1);
                Check(row, seen, errors);
                rows.Add(row);
            }
            return new VerificationMap(rows, errors);
        }

        /// <summary>The <c>key: value</c> frontmatter field (e.g. a game's <c>prefix</c>), or null.</summary>
        public static string FrontmatterField(string markdown, string key)
        {
            var front = Regex.Match(markdown ?? string.Empty, @"^---\r?\n([\s\S]*?)\r?\n---");
            if (!front.Success) return null;
            var field = Regex.Match(front.Groups[1].Value, $@"^{Regex.Escape(key)}:\s*(\S+)\s*$", RegexOptions.Multiline);
            return field.Success ? field.Groups[1].Value : null;
        }

        private static bool IsHeaderOrRule(string line)
        {
            var first = line.Trim('|').Split('|')[0].Trim();
            return first == "ID" || first.StartsWith("-") || first.StartsWith(":");
        }

        private static string Cell(string[] cells, int index) => cells[index].Trim().Trim('`');

        private static void Check(VerificationRow row, HashSet<string> seen, List<string> errors)
        {
            var at = $"line {row.Line} ({row.Id})";
            if (!IdPattern.IsMatch(row.Id)) errors.Add($"{at}: ID must look like UIF-CORE-NAVIGATION-01");
            if (!seen.Add(row.Id)) errors.Add($"{at}: duplicate ID");
            if (string.IsNullOrEmpty(row.Module)) errors.Add($"{at}: empty Module");
            if (string.IsNullOrEmpty(row.Invariant)) errors.Add($"{at}: empty Invariant");
            if (Array.IndexOf(KindNames, row.Kind) < 0) errors.Add($"{at}: Kind '{row.Kind}' is not one of {string.Join(", ", KindNames)}");
            if (!row.IsCovered && !row.IsPending && !row.IsNone)
                errors.Add($"{at}: Status '{row.Status}' must be covered, pending or 'none: <reason>'");
        }
    }
}
