using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // How a step completes: tap, signal, predicate, timer; early actions; data keys; debounce.
    public class TutorialStepFlowTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        [Test]
        public void Signal_TriggersTutorial_ShowsFirstStepWithResolvedText()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().Signal("boot");

            _h.RunUntilShowing("a");

            Assert.AreEqual("text a", _h.Presenter.Last.Text);
            Assert.AreEqual("intro", _h.Service.ActiveTutorialId);
        }

        [Test]
        public void TapStep_TapOnTarget_CompletesAndShowsNextStep()
        {
            _h.Probe.Valid("btn");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.TapTarget();

            _h.RunUntilShowing("b");
        }

        [Test]
        public void TapStep_TapOffTarget_DoesNotComplete()
        {
            _h.Probe.Valid("btn");
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.TapTarget(onTarget: false);
            _h.Run(1);

            Assert.IsTrue(_h.ShowingStep("a"));
        }

        [Test]
        public void Tap_WithinDebounce_IsIgnored()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Service.NotifyTap(true);
            _h.Step();

            Assert.IsTrue(_h.ShowingStep("a"), "The tap that opened the step must not complete it.");
        }

        [Test]
        public void DoubleTapNext_CompletesOnlyOneStep()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true), TutorialSteps.Tap("b"), TutorialSteps.Tap("c"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.TapTarget();
            _h.Service.NotifyTap(true);
            _h.Step();
            _h.RunUntilShowing("b");
            _h.Run(1);

            Assert.IsTrue(_h.ShowingStep("b"));
        }

        [Test]
        public void SignalStep_CountEarly_SignalBeforeShow_CompletesWithoutShowing()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true), TutorialSteps.OnSignal("b", "bought"), TutorialSteps.Tap("c"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.TapTarget();
            _h.Navigation.IsTransitioning = true;
            _h.Service.Signal("bought");
            _h.Step();
            _h.Navigation.IsTransitioning = false;

            _h.RunUntilShowing("c");
            CollectionAssert.DoesNotContain(_h.Presenter.ShownSteps, "b");
        }

        [Test]
        public void SignalStep_Snapshot_EarlySignalIgnored_LateSignalCompletes()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.OnSignal("a", "bought", safe: true, early: TutorialEarlyAction.SnapshotAtStart), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.Step();
            _h.Navigation.IsTransitioning = true;
            _h.Run(0.5);
            Assert.AreEqual(TutorialRunnerState.WaitingToShow, _h.Runner.State);
            _h.Service.Signal("bought");
            _h.Navigation.IsTransitioning = false;

            _h.RunUntilShowing("a");
            _h.Run(1);
            Assert.IsTrue(_h.ShowingStep("a"), "A signal sent before the step showed must not count.");

            _h.Service.Signal("bought");
            _h.RunUntilShowing("b");
        }

        [Test]
        public void SignalStep_WrongDataKey_IsIgnored()
        {
            var step = TutorialSteps.OnSignal("a", "bought", safe: true);
            step.DataKey = "coffee";
            _h.AddTutorial("intro", "boot", step, TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Service.Signal("bought", "tea");
            _h.Run(0.5);
            Assert.IsTrue(_h.ShowingStep("a"));

            _h.Service.Signal("bought", "coffee");
            _h.RunUntilShowing("b");
        }

        [Test]
        public void PredicateStep_CountEarly_AlreadyTrue_CompletesWithoutShowing()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.OnPredicate("a", "has-coin"), TutorialSteps.Tap("b", safe: true));
            _h.Build().RegisterPredicate("has-coin", () => true);
            _h.Service.Signal("boot");

            _h.RunUntilShowing("b");
            CollectionAssert.DoesNotContain(_h.Presenter.ShownSteps, "a");
        }

        [Test]
        public void PredicateStep_Snapshot_AlreadyTrue_NeedsFalseThenTrue()
        {
            bool value = true;
            _h.AddTutorial("intro", "boot", TutorialSteps.OnPredicate("a", "has-coin", TutorialEarlyAction.SnapshotAtStart), TutorialSteps.Tap("b"));
            _h.Build().RegisterPredicate("has-coin", () => value);
            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");
            _h.Run(1);
            Assert.IsTrue(_h.ShowingStep("a"));

            value = false;
            _h.Step();
            value = true;
            _h.RunUntilShowing("b");
        }

        [Test]
        public void TimerStep_CompletesAfterSeconds()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Timer("a", 2f, safe: true), TutorialSteps.Tap("b"));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Run(1.5);
            Assert.IsTrue(_h.ShowingStep("a"));
            _h.RunUntilShowing("b", timeout: 1);
        }
    }
}
