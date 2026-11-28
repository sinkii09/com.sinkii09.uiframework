using System.Linq;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor.PropertyTesting
{
    public class VerificationMapParserTests
    {
        private const string Header = "| ID | Module | Invariant | Kind | Status |\n|---|---|---|---|---|\n";

        [Test, Invariant("UIF-TESTING-04")]
        public void Parse_ValidRows_HasNoErrors()
        {
            var map = VerificationMap.Parse(Header +
                "| UIF-CORE-NAVIGATION-01 | Core/Navigation | Back returns to the previous view | stateful | covered |\n" +
                "| UIF-ROOT-00 | (root) | Attributes only | static | none: no behaviour |\n" +
                "| `LP-BATTLE-01` | S-001 | HP stays in [0, max] | property | pending |\n");
            Assert.That(map.Errors, Is.Empty, string.Join("\n", map.Errors));
            Assert.That(map.Rows.Select(r => r.Id), Is.EqualTo(new[] { "UIF-CORE-NAVIGATION-01", "UIF-ROOT-00", "LP-BATTLE-01" }));
            Assert.That(map.Rows[0].IsCovered && map.Rows[1].IsNone && map.Rows[2].IsPending);
        }

        [TestCase("| bad-id-01 | M | I | property | covered |", "ID must look like")]
        [TestCase("| UIF-A-01 | M | I | property | covered |\n| UIF-A-01 | M | I | property | covered |", "duplicate ID")]
        [TestCase("| UIF-A-01 | M | I | fuzzy | covered |", "Kind 'fuzzy'")]
        [TestCase("| UIF-A-01 | M | I | property | done |", "Status 'done'")]
        [TestCase("| UIF-A-01 | M | I | property | none: |", "Status 'none:'")]
        [TestCase("| UIF-A-01 | M | I | property |", "expected 5 cells")]
        [Invariant("UIF-TESTING-04")]
        public void Parse_BadRow_IsReported(string rows, string expected)
        {
            var map = VerificationMap.Parse(Header + rows + "\n");
            Assert.That(map.Errors.Any(e => e.Contains(expected)), Is.True, string.Join("\n", map.Errors));
        }

        [Test]
        public void FrontmatterField_ReadsTheGamePrefix() =>
            Assert.That(VerificationMap.FrontmatterField("---\nprefix: LP\n---\n# x", "prefix"), Is.EqualTo("LP"));
    }
}
