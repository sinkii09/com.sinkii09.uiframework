using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // State that must, or must not, carry over between steps, frames and launches (review W2-W5).
    public class TutorialCarryOverTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        [Test]
        public void StepAfterWatchdogSkip_GetsItsOwnFullSearchTime()
        {
            var gone = TutorialSteps.Tap("a", "gone", safe: true);
            gone.TargetTimeoutSeconds = 20; // the watchdog (8 s) ends this one
            _h.AddTutorial("intro", "boot", gone, TutorialSteps.Tap("b", "late"));
            _h.Build().Signal("boot");
            while (_h.CurrentStepId != "b") _h.Step();

            _h.Run(1);
            _h.Probe.Valid("late");

            _h.RunUntilShowing("b", timeout: 1);
        }

        [Test]
        public void SnapshotSignal_WhileHiddenByNavigation_Counts()
        {
            _h.AddTutorial("intro", "boot",
                TutorialSteps.OnSignal("a", "bought", safe: true, early: TutorialEarlyAction.SnapshotAtStart), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");
            _h.Navigation.CurrentScreen = "shop";
            _h.Step();
            Assert.IsFalse(_h.Presenter.IsVisible);

            _h.Service.Signal("bought");

            _h.RunUntilShowing("b");
        }

        [Test]
        public void NavigatedAwayLongerThanTimeout_InterruptsInsteadOfUsingTheStepUp()
        {
            var step = TutorialSteps.Tap("a", "btn", safe: true);
            step.OnTargetMissing = TutorialTargetMissing.End;
            _h.Probe.Valid("btn");
            _h.AddTutorial("intro", "boot", step);
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Navigation.CurrentScreen = "shop";
            _h.Probe.Invalid("btn");
            _h.Run(TutorialStep.DefaultTargetTimeoutSeconds + 3);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Service.IsCompleted("intro"), "Leaving the screen is not a missing target.");
            CollectionAssert.Contains(_h.Analytics.Events, "interrupted intro a");

            _h.Navigation.CurrentScreen = "home";
            _h.Probe.Valid("btn");
            _h.RunUntilShowing("a");
        }

        [Test]
        public void Resume_SafeStepWithoutTarget_StartsWithoutWaitingForTheInterruptedTarget()
        {
            // Re-review W4: welcome (no target) → tap Shop → tap Buy inside the Shop; the player leaves the Shop.
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("welcome", safe: true),
                TutorialSteps.Tap("shop", "shopBtn"), TutorialSteps.Tap("buy", "buyBtn"));
            _h.Probe.Valid("shopBtn");
            _h.Probe.Valid("buyBtn");
            _h.Build().Signal("boot");
            _h.RunUntilShowing("welcome");
            _h.TapTarget();
            _h.RunUntilShowing("shop");
            _h.TapTarget();
            _h.RunUntilShowing("buy");

            // The player is on the map: neither the Shop button nor the Buy button exists there.
            _h.Navigation.CurrentScreen = "map";
            _h.Probe.Invalid("buyBtn");
            _h.Probe.Invalid("shopBtn");
            _h.Run(TutorialStep.DefaultTargetTimeoutSeconds + 1);
            CollectionAssert.Contains(_h.Analytics.Events, "interrupted intro buy");

            _h.Run(3);
            Assert.IsTrue(_h.Runner.IsIdle, "Welcome must not restart where the Shop step cannot follow.");

            // Back inside the Shop: Buy is there, Shop is not. The run restarts at Welcome → Shop, so still no.
            _h.Navigation.CurrentScreen = "shop";
            _h.Probe.Valid("buyBtn");
            _h.Run(3);
            Assert.IsTrue(_h.Runner.IsIdle, "The interrupted step's target alone must not restart the run.");

            _h.Navigation.CurrentScreen = "home";
            _h.Probe.Invalid("buyBtn");
            _h.Probe.Valid("shopBtn");
            _h.RunUntilShowing("welcome");
            Assert.IsFalse(_h.Service.IsCompleted("intro"));
        }

        [Test]
        public void OnEnd_KilledBeforeFirstStepShows_ResumesAfterRelaunch()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().Signal("boot");
            _h.Step();
            _h.Navigation.IsTransitioning = true;
            _h.Run(1);
            Assert.AreEqual(0, _h.Presenter.ShowCount);

            _h.Reload();

            Assert.AreEqual(1, _h.Service.QueuedCount);
        }

        [Test]
        public void SignalInTheSameFrameAsTheTap_CountsForTheNextStep()
        {
            _h.AddTutorial("intro", "boot",
                TutorialSteps.Tap("a", safe: true), TutorialSteps.OnSignal("b", "bought"), TutorialSteps.Tap("c"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Run(_h.Timings.TapDebounceSeconds);
            _h.Service.NotifyTap(true);
            _h.Service.Signal("bought");
            _h.Step();

            _h.RunUntilShowing("c");
            CollectionAssert.DoesNotContain(_h.Presenter.ShownSteps, "b");
        }

        [Test]
        public void OneSignal_CompletesOnlyOneOfTwoStepsWaitingOnIt()
        {
            _h.AddTutorial("intro", "boot",
                TutorialSteps.OnSignal("a", "bought", safe: true), TutorialSteps.OnSignal("b", "bought"), TutorialSteps.Tap("c"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Service.Signal("bought");
            _h.Step();

            _h.RunUntilShowing("b");
            _h.Run(1);
            Assert.IsTrue(_h.ShowingStep("b"), "Two purchases are needed, not one.");
        }
    }
}
