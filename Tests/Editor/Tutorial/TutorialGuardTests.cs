using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Every game callback throwing: the run still ends, the overlay is hidden, the resume point is cleared.
    public class TutorialGuardTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        private void RunToEnd()
        {
            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");
            _h.TapTarget();
            _h.RunUntilShowing("b");
            _h.TapTarget();
            _h.Run(0.5);
        }

        private void TwoSteps() =>
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true), TutorialSteps.Tap("b"));

        [Test]
        public void AnalyticsThrowsOnEveryCall_RunCompletes()
        {
            TwoSteps();
            _h.Analytics.Throw = true;
            _h.Build();

            RunToEnd();

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Presenter.IsVisible);
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
            Assert.AreEqual(0, _h.Service.Progress.Active.Count);
            Assert.IsNotEmpty(_h.Errors);
        }

        [Test]
        public void StoreSaveThrows_RunCompletes_InMemoryProgressRight()
        {
            TwoSteps();
            _h.Store.ThrowOnSave = true;
            _h.Build();

            RunToEnd();

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Presenter.IsVisible);
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
            Assert.That(_h.Errors, Has.Some.Contains("Save threw"));
        }

        [Test]
        public void StoreLoadThrows_StartsFresh()
        {
            TwoSteps();
            _h.Store.ThrowOnLoad = true;
            _h.Build();

            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");
            Assert.That(_h.Errors, Has.Some.Contains("Load threw"));
        }

        [Test]
        public void TextResolverThrows_ShowsRawText()
        {
            TwoSteps();
            _h.Text = new ThrowingTextResolver();
            _h.Build().Signal("boot");

            _h.RunUntilShowing("a");

            Assert.AreEqual("text a", _h.Presenter.Last.Text);
            Assert.IsNotEmpty(_h.Errors);
        }

        [Test]
        public void PresenterShowThrows_SkipStillEndsTheRun()
        {
            TwoSteps();
            _h.Presenter.ThrowOnShow = true;
            _h.Build().Signal("boot");
            _h.Run(1);

            _h.Service.SkipActive();
            _h.Step();

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
        }

        [Test]
        public void ProbeThrows_TargetReadsMissing_StepSkipped_ErrorLoggedOnce()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true), TutorialSteps.Tap("b"));
            _h.Probe.Throw = true;
            _h.Build().Signal("boot");

            _h.RunUntilShowing("b", timeout: TutorialStep.DefaultTargetTimeoutSeconds + 1);

            Assert.AreEqual(1, _h.Errors.FindAll(e => e.Contains("probe threw")).Count);
        }

        [Test]
        public void PredicateThrows_ReadsFalse_LoggedOnce_SkipStillWorks()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.OnPredicate("a", "boom"), TutorialSteps.Tap("b"));
            _h.Build().RegisterPredicate("boom", () => throw new System.InvalidOperationException("predicate boom"));
            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");
            _h.Run(2);

            Assert.AreEqual(1, _h.Errors.FindAll(e => e.Contains("'boom' threw")).Count);
            _h.Service.SkipActive();
            _h.Step();
            Assert.IsTrue(_h.Runner.IsIdle);
        }

        [Test]
        public void MissingPredicate_ReadsFalse_LoggedOnce()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.OnPredicate("a", "nobody-registered"));
            _h.Build().Signal("boot");

            _h.RunUntilShowing("a");
            _h.Run(1);

            Assert.AreEqual(1, _h.Errors.FindAll(e => e.Contains("not registered")).Count);
        }
    }
}
