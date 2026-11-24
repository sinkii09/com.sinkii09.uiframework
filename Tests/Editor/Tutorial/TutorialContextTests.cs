using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Contexts, navigation, Enabled, priority, prerequisites and eligibility.
    public class TutorialContextTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        [Test]
        public void ContextChangeToDisallowed_InterruptsToSafeStep_ResumesWhenAllowedAgain()
        {
            var definition = _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true), TutorialSteps.Tap("b"));
            definition.AllowedContexts.Add("map");
            _h.Build().SetContext("map");
            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");
            _h.TapTarget();
            _h.RunUntilShowing("b");

            _h.Service.SetContext("level");
            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Presenter.IsVisible);
            _h.Run(3);
            Assert.IsTrue(_h.Runner.IsIdle, "Must not start in a context it does not allow.");

            _h.Service.SetContext("map");
            _h.RunUntilShowing("a");
            CollectionAssert.Contains(_h.Analytics.Events, "interrupted intro b");
        }

        [Test]
        public void ContextChangeToAllowed_KeepsRunning()
        {
            var definition = _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            definition.AllowedContexts.Add("map");
            definition.AllowedContexts.Add("shop");
            _h.Build().SetContext("map");
            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");

            _h.Service.SetContext("shop");
            _h.Step();

            Assert.IsTrue(_h.ShowingStep("a"));
        }

        [Test]
        public void NavigatorTransitioning_TutorialWaits_ThenStarts()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Navigation.IsTransitioning = true;
            _h.Build().Signal("boot");
            _h.Run(2);
            Assert.AreEqual(0, _h.Presenter.ShowCount);

            _h.Navigation.IsTransitioning = false;
            _h.RunUntilShowing("a");
        }

        [Test]
        public void ScreenChangeMidStep_HidesThenShowsAgain_WithoutCompleting()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Navigation.CurrentScreen = "shop";
            _h.Step();
            Assert.IsFalse(_h.Presenter.IsVisible);

            _h.RunUntilShowing("a");
            Assert.AreEqual(2, _h.Presenter.ShowCount);
            Assert.IsFalse(_h.Service.IsCompleted("intro"));
        }

        [Test]
        public void Disabled_InterruptsAndHoldsEverything_EnabledResumes()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Service.Enabled = false;
            Assert.IsFalse(_h.Presenter.IsVisible);
            _h.Run(3);
            Assert.IsTrue(_h.Runner.IsIdle);

            _h.Service.Enabled = true;
            _h.RunUntilShowing("a");
        }

        [Test]
        public void HigherPriority_StartsFirst()
        {
            _h.AddTutorial("low", "boot", TutorialSteps.Tap("l", safe: true));
            _h.AddTutorial("high", "boot", TutorialSteps.Tap("h", safe: true)).Priority = 5;
            _h.Build().Signal("boot");

            _h.RunUntilShowing("h");
            _h.Service.SkipActive();
            _h.RunUntilShowing("l");
        }

        [Test]
        public void Prerequisite_NotDone_DoesNotQueue()
        {
            var definition = _h.AddTutorial("second", "boot", TutorialSteps.Tap("a", safe: true));
            definition.Prerequisites.Add("first");
            _h.Build().Signal("boot");

            _h.Run(2);

            Assert.AreEqual(0, _h.Service.QueuedCount);
            Assert.AreEqual(0, _h.Presenter.ShowCount);
        }

        [Test]
        public void EligibilityFalseAtStart_DropsTheEntry()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true)).EligibilityPredicate = "new-player";
            _h.Build().RegisterPredicate("new-player", () => false);
            _h.Service.Signal("boot");

            _h.Run(2);

            Assert.AreEqual(0, _h.Presenter.ShowCount);
            Assert.AreEqual(0, _h.Service.QueuedCount);
        }

        [Test]
        public void RepeatedTrigger_WhileRunning_DoesNotQueueTwice()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            _h.Service.Signal("boot");

            Assert.AreEqual(0, _h.Service.QueuedCount);
        }

        [Test]
        public void ResetProgress_ClearsEverything_AndReplays()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");
            _h.Service.SkipActive();
            _h.Step();

            _h.Service.ResetProgress();

            Assert.IsFalse(_h.Service.IsCompleted("intro"));
            _h.Reload().Signal("boot");
            _h.RunUntilShowing("a");
        }
    }
}
