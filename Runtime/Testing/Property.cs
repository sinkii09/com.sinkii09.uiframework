using System;
using System.Runtime.CompilerServices;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// Property-based checks: run a check against many generated cases; on the first failure, shrink to the
    /// simplest failing case and throw <see cref="PropertyFailedException"/> with the seed to reproduce it.
    /// The check fails by throwing (use NUnit <c>Assert</c>). Docs: vault <c>UIFramework/Verification.md</c>.
    /// </summary>
    public static class Property
    {
        public const int DefaultIterations = 200;
        private const int MaxShrinkAttempts = 2000;

        public static void ForAll<T>(Gen<T> gen, Action<T> check, int iterations = DefaultIterations,
            [CallerFilePath] string callerFile = "", [CallerMemberName] string callerMember = "")
        {
            Run(gen, check, PropertySettings.Resolve(callerFile, callerMember, iterations),
                PropertySettings.TestName(callerFile, callerMember));
        }

        public static void ForAll<T1, T2>(Gen<T1> first, Gen<T2> second, Action<T1, T2> check,
            int iterations = DefaultIterations, [CallerFilePath] string callerFile = "", [CallerMemberName] string callerMember = "")
        {
            Run(Gen.Zip(first, second), p => check(p.Item1, p.Item2),
                PropertySettings.Resolve(callerFile, callerMember, iterations), PropertySettings.TestName(callerFile, callerMember));
        }

        public static void ForAll<T1, T2, T3>(Gen<T1> first, Gen<T2> second, Gen<T3> third, Action<T1, T2, T3> check,
            int iterations = DefaultIterations, [CallerFilePath] string callerFile = "", [CallerMemberName] string callerMember = "")
        {
            Run(Gen.Zip(first, second, third), p => check(p.Item1, p.Item2, p.Item3),
                PropertySettings.Resolve(callerFile, callerMember, iterations), PropertySettings.TestName(callerFile, callerMember));
        }

        /// <summary>Runs with explicit settings. Public so tests of this helper can pin the seed.</summary>
        public static void Run<T>(Gen<T> gen, Action<T> check, PropertySettings settings, string name)
        {
            if (gen == null) throw new ArgumentNullException(nameof(gen));
            if (check == null) throw new ArgumentNullException(nameof(check));
            var random = new Random(settings.Seed);
            for (var i = 0; i < settings.Iterations; i++)
            {
                var sample = gen.Sample(random);
                var failure = TryCheck(check, sample.Value);
                if (failure == null) continue;
                var (minimal, cause, steps) = Shrink(sample, failure, check);
                throw new PropertyFailedException(
                    $"Property {name} failed on case {i + 1} of {settings.Iterations} (seed {settings.Seed}{(settings.Explore ? ", explore" : "")}).\n" +
                    $"Minimal case after {steps} shrink attempts: {ValueFormatter.Describe(minimal)}\n" +
                    $"Reproduce: set {PropertySettings.SeedVariable}={settings.Seed}" +
                    $"{(settings.Explore ? $" and {PropertySettings.ExploreVariable}=1" : "")} and rerun.\n" +
                    $"Cause: {cause.GetType().Name}: {cause.Message}", cause);
            }
        }

        private static (T value, Exception cause, int attempts) Shrink<T>(Shrinkable<T> failing, Exception cause, Action<T> check)
        {
            var current = failing;
            var attempts = 0;
            var improved = true;
            while (improved && attempts < MaxShrinkAttempts)
            {
                improved = false;
                foreach (var candidate in current.Children)
                {
                    if (++attempts > MaxShrinkAttempts) break;
                    var error = TryCheck(check, candidate.Value);
                    if (error == null) continue;
                    current = candidate;
                    cause = error;
                    improved = true;
                    break;
                }
            }
            return (current.Value, cause, Math.Min(attempts, MaxShrinkAttempts));
        }

        private static Exception TryCheck<T>(Action<T> check, T value)
        {
            try
            {
                check(value);
                return null;
            }
            catch (Exception error) // By design: any exception from the check is a failing case; it is rethrown wrapped.
            {
                return error;
            }
        }
    }
}
