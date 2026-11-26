using System.Linq;
using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // A step that was on screen and lost its target without navigation (scrolled away, dragged, covered): it waits
    // the watchdog time, then goes back to the queue at that same step once; a second loss uses it up (QA W1/W2).
    public class TutorialLostTargetTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        private double LostWait => _h.Timings.WatchdogSeconds + 1;

        // welcome (safe) → play (safe, blocking, on "btn") → drag (not safe, on "piece", completed by "placed").
        private void RunToDrag()
        {
            _h.Probe.Valid("btn");
            _h.Probe.Valid("piece");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("welcome", safe: true),
                           TutorialSteps.Tap("play", "btn", safe: true, blocking: true),
                           TutorialSteps.OnSignal("drag", "placed", "piece"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("welcome");
            _h.TapTarget();
            _h.RunUntilShowing("play");
            _h.TapTarget();
            _h.RunUntilShowing("drag");
        }

        private int Shows(string stepId) => _h.Presenter.ShownSteps.Count(id => id == stepId);

        [Test]
        public void LostInPlace_RequeuedAtTheSameStep_NotUsedUpAndSafeStepNotReplayed()
        {
            RunToDrag();

            _h.Probe.Invalid("piece");
            _h.Run(LostWait);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.AreEqual(1, _h.Service.QueuedCount);
            Assert.IsFalse(_h.Service.IsCompleted("intro"), "losing the last step's target must not finish the tutorial");
            CollectionAssert.DoesNotContain(_h.Analytics.Events, "skipped intro drag");

            _h.Probe.Valid("piece");
            _h.RunUntilShowing("drag");
            Assert.AreEqual(1, Shows("play"), "the blocking step the player already did is not shown again");

            _h.Service.Signal("placed");
            _h.Step();
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
        }

        [Test]
        public void DropSignalDuringTheLostWait_CompletesTheStep()
        {
            RunToDrag();

            _h.Probe.Invalid("piece");
            _h.Run(TutorialStep.DefaultTargetTimeoutSeconds + 1);
            _h.Service.Signal("placed");
            _h.Step();

            Assert.IsTrue(_h.Service.IsCompleted("intro"));
            Assert.AreEqual(0, _h.Service.QueuedCount);
            CollectionAssert.DoesNotContain(_h.Analytics.Events, "skipped intro drag", "completed by the drop, not skipped");
        }

        [Test]
        public void TwoStepsLostInPlace_EachGetsItsOwnRequeue()
        {
            _h.Probe.Valid("x");
            _h.Probe.Valid("y");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "x", safe: true), TutorialSteps.Tap("b", "y"),
                           TutorialSteps.Tap("c"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");
            _h.Probe.Invalid("x");
            _h.Run(LostWait);
            _h.Probe.Valid("x");
            _h.RunUntilShowing("a");
            _h.TapTarget();
            _h.RunUntilShowing("b");

            _h.Probe.Invalid("y");
            _h.Run(LostWait);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.AreEqual(1, _h.Service.QueuedCount);
            CollectionAssert.DoesNotContain(_h.Analytics.Events, "skipped intro b");
            _h.Probe.Valid("y");
            _h.RunUntilShowing("b");
        }

        [Test]
        public void LostThenPopupTransition_RestartsAtTheSafeStep()
        {
            RunToDrag();

            _h.Probe.Invalid("piece");
            _h.Step();
            _h.Navigation.IsTransitioning = true;
            _h.Step();
            _h.Navigation.IsTransitioning = false;
            _h.Run(TutorialStep.DefaultTargetTimeoutSeconds + 1);
            Assert.IsTrue(_h.Runner.IsIdle);

            _h.Probe.Valid("piece");
            _h.RunUntilShowing("play");
        }

        [Test]
        public void LostAgainAfterTheRequeue_UsesTheStepUp()
        {
            RunToDrag();
            _h.Probe.Invalid("piece");
            _h.Run(LostWait);
            _h.Probe.Valid("piece");
            _h.RunUntilShowing("drag");

            _h.Probe.Invalid("piece");
            _h.Run(LostWait);

            CollectionAssert.Contains(_h.Analytics.Events, "skipped intro drag");
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
            Assert.IsTrue(_h.Runner.IsIdle);
        }

        [Test]
        public void LostThenScreenChangesWithoutATransition_RestartsAtTheSafeStep()
        {
            RunToDrag();

            _h.Probe.Invalid("piece");
            _h.Step();
            _h.Navigation.CurrentScreen = "shop";
            _h.Run(TutorialStep.DefaultTargetTimeoutSeconds + 1);
            Assert.IsTrue(_h.Runner.IsIdle);

            _h.Navigation.CurrentScreen = "home";
            _h.Probe.Valid("piece");
            _h.RunUntilShowing("play");
        }

        [Test]
        public void LostBlockingStep_ResumesBlockingWithSkip()
        {
            _h.Probe.Valid("btn");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true, blocking: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Probe.Invalid("btn");
            _h.Run(LostWait);
            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Presenter.IsVisible);

            _h.Probe.Valid("btn");
            _h.RunUntilShowing("a");
            Assert.IsTrue(_h.Runner.IsBlocking);
            Assert.IsTrue(_h.Runner.IsSkipVisible);
        }

        [Test]
        public void ShownFallbackLost_RequeuedNotUsedUp()
        {
            _h.Probe.Valid("list");
            var step = TutorialSteps.Tap("a", "row", safe: true);
            step.FallbackTargetId = "list";
            _h.AddTutorial("intro", "boot", step, TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a", timeout: TutorialStep.DefaultTargetTimeoutSeconds + 1);

            _h.Probe.Invalid("list");
            _h.Run(LostWait);
            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.AreEqual(1, _h.Service.QueuedCount);

            _h.Probe.Valid("list");
            _h.RunUntilShowing("a");
        }

        [Test]
        public void ResetFromTheInterruptedCallback_DoesNotRequeue()
        {
            RunToDrag();
            _h.Analytics.OnEvent = e => { if (e.StartsWith("interrupted")) _h.Service.ResetProgress(); };

            _h.Probe.Invalid("piece");
            _h.Run(LostWait);
            _h.Probe.Valid("piece");
            _h.Run(3);

            Assert.AreEqual(0, _h.Service.QueuedCount);
            Assert.IsTrue(_h.Runner.IsIdle);
        }

        [Test]
        public void RequeuedRun_LeavesTheRunnerFreeForHints()
        {
            RunToDrag();
            _h.AddHint("level-1", 0, TutorialSteps.Tap("r0"));
            _h.Probe.Invalid("piece");
            _h.Run(LostWait + _h.Timings.StartGapSeconds);

            Assert.IsTrue(_h.Service.RequestHint("level-1"));
            _h.RunUntilShowing("r0");
        }

        [Test]
        public void KilledWhileRequeued_ResumesAtTheSafeStep()
        {
            RunToDrag();
            _h.Probe.Invalid("piece");
            _h.Run(LostWait);

            _h.Reload();
            _h.Probe.Valid("piece");

            _h.RunUntilShowing("play");
        }
    }
}
