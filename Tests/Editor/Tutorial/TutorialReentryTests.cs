using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Game code inside a tutorial callback calling back into the service (review W1): deferred, never a crash.
    public class TutorialReentryTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        [Test]
        public void SetContext_FromStepShownCallback_InterruptsAfterTheTick()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true), TutorialSteps.Tap("b")).AllowedContexts.Add("map");
            _h.Analytics.OnEvent = e => { if (e.StartsWith("shown")) _h.Service.SetContext("level"); };
            _h.Build().SetContext("map");
            _h.Service.Signal("boot");

            _h.Run(1);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Presenter.IsVisible);
            CollectionAssert.Contains(_h.Analytics.Events, "interrupted intro a");
            Assert.AreEqual(1, _h.Service.QueuedCount);
        }

        [Test]
        public void EnabledFalse_FromStepSkippedCallback_InterruptsAfterTheTick()
        {
            var missing = TutorialSteps.Tap("a", "gone", safe: true);
            _h.AddTutorial("intro", "boot", missing, TutorialSteps.Tap("b"));
            _h.Analytics.OnEvent = e => { if (e.StartsWith("skipped")) _h.Service.Enabled = false; };
            _h.Build().Signal("boot");

            _h.Run(TutorialStep.DefaultTargetTimeoutSeconds + 1);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Service.IsCompleted("intro"));
        }

        [Test]
        public void RequestHint_FromStartedCallback_IsRefused_TutorialStillRuns()
        {
            _h.AddHint("level-1", 0, TutorialSteps.Tap("r0"));
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            bool? accepted = null;
            _h.Analytics.OnEvent = e => { if (e.StartsWith("start")) accepted = _h.Service.RequestHint("level-1"); };
            _h.Build().Signal("boot");

            _h.RunUntilShowing("a");

            Assert.AreEqual(false, accepted);
        }

        [Test]
        public void ResetProgress_FromEndedCallback_LeavesNothingCompleted()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Analytics.OnEvent = e => { if (e.StartsWith("ended")) _h.Service.ResetProgress(); };
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.TapTarget();
            _h.Run(0.5);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Service.IsCompleted("intro"));
        }

        // Re-review W1a, outside a Tick: the interrupt comes straight from SetContext.
        [Test]
        public void ResetProgress_FromInterruptedCallback_OutsideTick_DoesNotRequeue()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true)).AllowedContexts.Add("map");
            _h.Analytics.OnEvent = e => { if (e.StartsWith("interrupted")) _h.Service.ResetProgress(); };
            _h.Build().SetContext("map");
            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");

            _h.Service.SetContext("level");
            _h.Service.SetContext("map");
            _h.Run(3);

            Assert.AreEqual(0, _h.Service.QueuedCount);
            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.AreEqual(1, _h.Presenter.ShowCount);
        }

        // Re-review W1a, inside a Tick: the runner interrupts itself after navigating away too long.
        [Test]
        public void ResetProgress_FromInterruptedCallback_InsideTick_DoesNotRequeue()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true));
            _h.Probe.Valid("btn");
            _h.Analytics.OnEvent = e => { if (e.StartsWith("interrupted")) _h.Service.ResetProgress(); };
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Navigation.CurrentScreen = "shop";
            _h.Probe.Invalid("btn");
            _h.Run(TutorialStep.DefaultTargetTimeoutSeconds + 1);
            _h.Navigation.CurrentScreen = "home";
            _h.Probe.Valid("btn");
            _h.Run(3);

            Assert.AreEqual(0, _h.Service.QueuedCount);
            Assert.IsTrue(_h.Runner.IsIdle);
        }

        // Re-review W1b: the safe-step resume point must not be written onto the freshly reset save.
        [Test]
        public void ResetProgress_FromStepShownCallback_LeavesNoResumePointAfterRelaunch()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true), TutorialSteps.Tap("b"));
            _h.Analytics.OnEvent = e => { if (e.StartsWith("shown")) _h.Service.ResetProgress(); };
            _h.Build().Signal("boot");
            _h.Run(1);
            Assert.IsTrue(_h.Runner.IsIdle);

            _h.Analytics.OnEvent = null;
            _h.Reload();
            _h.Run(3);

            Assert.AreEqual(0, _h.Presenter.ShowCount, "A reset tutorial must not resume after relaunch.");
            Assert.AreEqual(0, _h.Service.QueuedCount);
        }

        // Re-review W1c: OnHintShown runs outside a Tick, so the runner must already be busy when it fires.
        [Test]
        public void RequestHint_FromHintShownCallback_IsRefused()
        {
            _h.AddHint("level-1", 0, TutorialSteps.Tap("r0"));
            bool? nested = null;
            _h.Analytics.OnEvent = e => { if (e.StartsWith("hint")) nested = _h.Service.RequestHint("level-1"); };
            _h.Build();

            bool outer = _h.Service.RequestHint("level-1");

            Assert.IsTrue(outer);
            Assert.AreEqual(false, nested);
            Assert.IsTrue(_h.Service.IsShowingHint);
        }
    }
}
