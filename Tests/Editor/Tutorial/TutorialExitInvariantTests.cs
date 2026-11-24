using System;
using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Property test of the module's invariant: from every state the player has a way out. Seeded random
    // tutorials and random world events (targets flicker, navigation, screen changes, stray taps and
    // signals) are run frame by frame on the fake clock, and after every frame:
    //   1. the player is never blocked without a visible skip button;
    //   2. nothing is drawn as blocking without a target;
    //   3. no step searches for its target longer than the watchdog allows;
    //   4. a skip request always ends the run within one frame, with the overlay hidden.
    public class TutorialExitInvariantTests
    {
        private const int Frames = 1200; // 60 s at the harness frame

        [Test]
        public void RandomRuns_PlayerAlwaysHasAWayOut([Range(1, 40)] int seed)
        {
            using var h = new TutorialHarness();
            var random = new Random(seed);
            h.AddTutorial("t", "boot", RandomSteps(random));
            h.Build().Signal("boot");

            double searchingSince = -1;
            for (int frame = 0; frame < Frames; frame++)
            {
                RandomWorldEvent(h, random);
                h.Step();

                if (h.Runner.IsBlocking) Assert.IsTrue(h.Presenter.SkipVisible, $"seed {seed} frame {frame}: blocked without skip.");
                if (h.Presenter.IsVisible && h.Presenter.Last.Blocking)
                    Assert.IsNotNull(h.Presenter.Last.TargetId, $"seed {seed} frame {frame}: blocking without a target.");

                bool searching = h.Runner.State == TutorialRunnerState.WaitingForTarget;
                if (!searching) searchingSince = -1;
                else if (searchingSince < 0) searchingSince = h.Clock.Now;
                else Assert.LessOrEqual(h.Clock.Now - searchingSince, h.Timings.WatchdogSeconds + TutorialHarness.Frame,
                                        $"seed {seed} frame {frame}: target search outlived the watchdog.");

                if (!h.Runner.IsIdle && random.NextDouble() < 0.002)
                {
                    h.Service.SkipActive();
                    h.Step();
                    Assert.IsTrue(h.Runner.IsIdle, $"seed {seed} frame {frame}: skip did not end the run.");
                    Assert.IsFalse(h.Presenter.IsVisible, $"seed {seed} frame {frame}: overlay left after skip.");
                    return;
                }
            }
        }

        private static TutorialStep[] RandomSteps(Random random)
        {
            var steps = new TutorialStep[random.Next(1, 6)];
            for (int i = 0; i < steps.Length; i++)
            {
                var kind = (TutorialCompleteOn)random.Next(0, 4);
                steps[i] = new TutorialStep
                {
                    Id = "s" + i,
                    TargetId = random.NextDouble() < 0.7 ? "target" + random.Next(0, 3) : null,
                    FallbackTargetId = random.NextDouble() < 0.3 ? "target" + random.Next(0, 3) : null,
                    TargetTimeoutSeconds = (float)(random.NextDouble() * 5),
                    OnTargetMissing = (TutorialTargetMissing)random.Next(0, 2),
                    Dim = random.NextDouble() < 0.8,
                    Blocking = random.NextDouble() < 0.5,
                    IsSafeResume = i == 0 || random.NextDouble() < 0.4,
                    CompleteOn = kind,
                    CompleteId = kind == TutorialCompleteOn.Predicate ? "unregistered" : "signal" + random.Next(0, 2),
                    Seconds = (float)(random.NextDouble() * 4),
                    EarlyAction = (TutorialEarlyAction)random.Next(0, 2),
                };
            }
            return steps;
        }

        private static void RandomWorldEvent(TutorialHarness h, Random random)
        {
            double roll = random.NextDouble();
            string target = "target" + random.Next(0, 3);
            if (roll < 0.04) h.Probe.Valid(target);
            else if (roll < 0.06) h.Probe.Invalid(target);
            else if (roll < 0.07) h.Navigation.IsTransitioning = !h.Navigation.IsTransitioning;
            else if (roll < 0.075) h.Navigation.CurrentScreen = "screen" + random.Next(0, 3);
            else if (roll < 0.09) h.Service.NotifyTap(random.NextDouble() < 0.5);
            else if (roll < 0.1) h.Service.Signal("signal" + random.Next(0, 2));

            // A navigation stuck transitioning forever is the navigator's bug, not the tutorial's: cap it.
            if (h.Navigation.IsTransitioning && random.NextDouble() < 0.05) h.Navigation.IsTransitioning = false;
        }
    }
}
