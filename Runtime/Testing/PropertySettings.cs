using System;
using System.IO;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// Seed and case count for one property run.
    /// Default: a stable seed from the test's file and method name, so CI runs are repeatable.
    /// <c>UIF_PBT_SEED=&lt;int&gt;</c> reproduces a reported failure; <c>UIF_PBT_EXPLORE=1</c> uses a fresh seed and
    /// 10× the cases, to hunt for new failures locally.
    /// </summary>
    public readonly struct PropertySettings
    {
        public const string SeedVariable = "UIF_PBT_SEED";
        public const string ExploreVariable = "UIF_PBT_EXPLORE";

        public PropertySettings(int seed, int iterations, bool explore)
        {
            Seed = seed;
            Iterations = iterations;
            Explore = explore;
        }

        public int Seed { get; }
        public int Iterations { get; }
        public bool Explore { get; }

        public static PropertySettings Resolve(string callerFile, string callerMember, int iterations)
        {
            if (iterations < 1) throw new ArgumentOutOfRangeException(nameof(iterations), "At least one case.");
            var explore = Environment.GetEnvironmentVariable(ExploreVariable) == "1";
            // Explore runs 10× the cases; a fixed seed keeps that count, so a failure found past case N reproduces.
            var count = explore ? iterations * 10 : iterations;
            var fixedSeed = Environment.GetEnvironmentVariable(SeedVariable);
            if (!string.IsNullOrEmpty(fixedSeed) && int.TryParse(fixedSeed, out var seed))
                return new PropertySettings(seed, count, explore);
            var name = TestName(callerFile, callerMember);
            return explore
                ? new PropertySettings(Fnv1a(name) ^ Environment.TickCount, count, true)
                : new PropertySettings(Fnv1a(name), count, false);
        }

        /// <summary>File name (no folder, so the seed is the same on every machine) plus member name.</summary>
        public static string TestName(string callerFile, string callerMember) =>
            $"{Path.GetFileNameWithoutExtension(callerFile ?? string.Empty)}.{callerMember}";

        /// <summary>FNV-1a 32-bit. <see cref="string.GetHashCode"/> is not stable across runtimes, this is.</summary>
        public static int Fnv1a(string text)
        {
            unchecked
            {
                var hash = 2166136261u;
                foreach (var c in text ?? string.Empty)
                {
                    hash ^= c;
                    hash *= 16777619u;
                }
                return (int)hash;
            }
        }
    }
}
