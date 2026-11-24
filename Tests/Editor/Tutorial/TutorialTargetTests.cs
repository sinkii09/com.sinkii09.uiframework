using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Targets that are late, missing, lost, flickering or covered; blocking and the skip button.
    public class TutorialTargetTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        private TutorialStep WithFallback(string id, string target, string fallback, TutorialTargetMissing onMissing)
        {
            var step = TutorialSteps.Tap(id, target, safe: true);
            step.FallbackTargetId = fallback;
            step.OnTargetMissing = onMissing;
            return step;
        }

        [Test]
        public void TargetNeverAppears_FallbackAppears_ShowsOnFallback()
        {
            _h.Probe.Valid("list");
            _h.AddTutorial("intro", "boot", WithFallback("a", "row", "list", TutorialTargetMissing.SkipStep));
            _h.Build().Signal("boot");

            _h.RunUntilShowing("a", timeout: TutorialStep.DefaultTargetTimeoutSeconds + 1);

            Assert.AreEqual("list", _h.Presenter.Last.TargetId);
            CollectionAssert.Contains(_h.Analytics.Events, "fallback intro a");
        }

        [Test]
        public void TargetAndFallbackMissing_SkipStep_ShowsNextStep()
        {
            _h.AddTutorial("intro", "boot", WithFallback("a", "row", "list", TutorialTargetMissing.SkipStep), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");

            _h.RunUntilShowing("b", timeout: 2 * TutorialStep.DefaultTargetTimeoutSeconds + 1);

            CollectionAssert.Contains(_h.Analytics.Events, "skipped intro a");
            CollectionAssert.DoesNotContain(_h.Presenter.ShownSteps, "a");
        }

        [Test]
        public void TargetAndFallbackMissing_End_EndsAndRecordsLikeASkip()
        {
            _h.AddTutorial("intro", "boot", WithFallback("a", "row", "list", TutorialTargetMissing.End), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");

            _h.Run(2 * TutorialStep.DefaultTargetTimeoutSeconds + 1);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
            CollectionAssert.Contains(_h.Analytics.Events, "ended intro TargetMissing");
        }

        [Test]
        public void TargetLostWhileShowing_HidesAndStopsBlocking_ThenShowsAgain()
        {
            _h.Probe.Valid("btn");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true, blocking: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");
            Assert.IsTrue(_h.Runner.IsBlocking);

            _h.Probe.Invalid("btn");
            _h.Step();
            Assert.IsFalse(_h.Presenter.IsVisible);
            Assert.IsFalse(_h.Runner.IsBlocking, "A missing target must never leave a blocking dim.");

            _h.Probe.Valid("btn");
            _h.RunUntilShowing("a");
        }

        [Test]
        public void FlickeringTarget_WatchdogBoundsTheTotalSearch()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");

            // Valid for 0.2 s every 2 s: each search stays under the 3 s timeout, but their total does not.
            for (double t = 0; t < 30 && !_h.ShowingStep("b"); t += TutorialHarness.Frame)
            {
                if (t % 2 < 0.2) _h.Probe.Valid("btn"); else _h.Probe.Invalid("btn");
                _h.Step();
            }

            Assert.IsTrue(_h.ShowingStep("b"), "The watchdog must give up on a target that never stays.");
        }

        [Test]
        public void PopupOverTarget_HidesStep_AndDisabledLayerKeepsItHidden()
        {
            _h.Probe.Valid("btn");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true, blocking: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            // A popup opens: the screen changes and the target's layer raycaster is disabled (probe: invalid).
            _h.Navigation.CurrentScreen = "popup";
            _h.Probe.Invalid("btn");
            _h.Run(1);

            Assert.IsFalse(_h.Presenter.IsVisible);
            Assert.IsFalse(_h.Runner.IsBlocking);
        }

        [Test]
        public void BlockingStep_ShowsSkipAtOnce()
        {
            _h.Probe.Valid("btn");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true, blocking: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            Assert.IsTrue(_h.Presenter.SkipVisible);
        }

        [Test]
        public void NonBlockingStep_ShowsSkipAfterWatchdog()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.OnSignal("a", "never", safe: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");
            Assert.IsFalse(_h.Presenter.SkipVisible);

            _h.Run(_h.Timings.WatchdogSeconds + 0.1);

            Assert.IsTrue(_h.Presenter.SkipVisible);
        }

        [Test]
        public void BlockingWithoutDim_IsNotBlocking()
        {
            _h.Probe.Valid("btn");
            var step = TutorialSteps.Tap("a", "btn", safe: true, blocking: true);
            step.Dim = false;
            _h.AddTutorial("intro", "boot", step);
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            Assert.IsFalse(_h.Presenter.Last.Blocking);
        }
    }
}
