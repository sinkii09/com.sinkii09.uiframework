using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor.Verification
{
    /// <summary>
    /// Keeps <c>Tests/Verification/verification-map.md</c> honest, so no framework feature ships without its
    /// invariants: every Runtime folder has rows, covered rows have tests, tests point at real rows, and the
    /// baseline debt can only shrink. Rules: vault <c>UIFramework/Verification.md</c>.
    /// </summary>
    public class VerificationMapArchitectureTests
    {
        private const string Prefix = "UIF-";
        private static string _root;
        private static VerificationMap _map;
        private static VerificationBaseline _baseline;
        private static Dictionary<string, List<string>> _modules; // folder ("(root)" for the top) → .cs files

        [OneTimeSetUp]
        public void Load()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(VerificationMapArchitectureTests).Assembly);
            Assert.That(package, Is.Not.Null, "UIFramework package not found for this test assembly");
            _root = package.resolvedPath;
            _map = VerificationMap.Parse(File.ReadAllText(Path.Combine(_root, "Tests", "Verification", "verification-map.md")));
            _baseline = VerificationBaseline.Parse(File.ReadAllText(Path.Combine(_root, "Tests", "Verification", "verification-baseline.txt")));
            _modules = RuntimeModules(Path.Combine(_root, "Runtime"));
        }

        [Test]
        public void Map_HasValidStructure() =>
            Assert.That(_map.Errors, Is.Empty, string.Join("\n", _map.Errors));

        [Test]
        public void EveryRuntimeFolderWithCode_HasItsOwnRow()
        {
            var mapped = new HashSet<string>(_map.Rows.Select(r => r.Module));
            var missing = _modules.Keys.Where(m => !mapped.Contains(m)).ToList();
            Assert.That(missing, Is.Empty, "Add rows (covered, or none: <reason>) for: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryRow_PointsAtAnExistingFolder()
        {
            var stale = _map.Rows.Where(r => !_modules.ContainsKey(r.Module)).Select(r => $"{r.Id} → {r.Module}").ToList();
            Assert.That(stale, Is.Empty, "Rows for folders that no longer hold code: " + string.Join(", ", stale));
        }

        [Test]
        public void EveryCoveredRow_HasAMarkedTest_AndEveryMarkedTest_HasARow()
        {
            var index = InvariantIndex.FindInLoadedAssemblies();
            var untested = _map.Rows.Where(r => r.IsCovered && !index.ContainsKey(r.Id)).Select(r => r.Id).ToList();
            var known = new HashSet<string>(_map.Rows.Select(r => r.Id));
            var orphans = index.Where(p => p.Key.StartsWith(Prefix) && !known.Contains(p.Key))
                .Select(p => $"{p.Key} ({string.Join(", ", p.Value)})").ToList();
            Assert.That(untested, Is.Empty, "Covered rows with no [Invariant] test: " + string.Join(", ", untested));
            Assert.That(orphans, Is.Empty, "[Invariant] IDs missing from the map: " + string.Join(", ", orphans));
        }

        [Test]
        public void PendingRows_OnlyComeFromTheBaseline()
        {
            var added = _map.Rows.Where(r => r.IsPending && !_baseline.PendingIds.Contains(r.Id)).Select(r => r.Id).ToList();
            Assert.That(added, Is.Empty, "New code needs covered or 'none: <reason>' rows, never pending: " + string.Join(", ", added));
        }

        [Test]
        public void NewFilesInPendingFolders_EachBringANewRow()
        {
            var problems = new List<string>();
            foreach (var pendingFolder in _map.Rows.Where(r => r.IsPending).Select(r => r.Module).Distinct())
            {
                if (!_modules.TryGetValue(pendingFolder, out var files)) continue;
                var newFiles = files.Where(f => !_baseline.Files.Contains(f)).ToList();
                var newRows = _map.Rows.Count(r => r.Module == pendingFolder && (r.IsCovered || r.IsNone)
                    && !_baseline.PendingIds.Contains(r.Id) && !_baseline.ExistingIds.Contains(r.Id));
                if (newFiles.Count > newRows)
                    problems.Add($"{pendingFolder}: {newFiles.Count} new file(s) ({string.Join(", ", newFiles)}) but {newRows} new row(s)");
            }
            Assert.That(problems, Is.Empty, "New code in a not-yet-verified folder needs its invariants: " + string.Join("; ", problems));
        }

        private static Dictionary<string, List<string>> RuntimeModules(string runtime)
        {
            var modules = new Dictionary<string, List<string>>();
            foreach (var file in Directory.GetFiles(runtime, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(runtime, file).Replace('\\', '/');
                var folder = Path.GetDirectoryName(relative)?.Replace('\\', '/');
                var key = string.IsNullOrEmpty(folder) ? "(root)" : folder;
                if (!modules.TryGetValue(key, out var files)) modules[key] = files = new List<string>();
                files.Add(relative);
            }
            return modules;
        }
    }
}
