using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Kill and relaunch at every step, definition version bumps, commit policies, identical skip/finish progress.
    public class TutorialResumeTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        private TutorialDefinition FourSteps(TutorialCommitPolicy policy = TutorialCommitPolicy.OnEnd)
        {
            var definition = _h.AddTutorial("intro", "boot",
                TutorialSteps.Tap("s0", safe: true), TutorialSteps.Tap("s1"),
                TutorialSteps.Tap("s2", safe: true), TutorialSteps.Tap("s3"));
            definition.CommitPolicy = policy;
            return definition;
        }

        private void AdvanceTo(int stepIndex)
        {
            _h.Service.Signal("boot");
            for (int i = 0; i < stepIndex; i++)
            {
                _h.RunUntilShowing("s" + i);
                _h.TapTarget();
            }
            _h.RunUntilShowing("s" + stepIndex);
        }

        [TestCase(0, "s0")]
        [TestCase(1, "s0")]
        [TestCase(2, "s2")]
        [TestCase(3, "s2")]
        public void KillAtStep_Relaunch_ResumesAtNearestSafeStep(int killAt, string expected)
        {
            FourSteps();
            _h.Build();
            AdvanceTo(killAt);

            _h.Reload();
            _h.Run(1.5);

            Assert.AreEqual(expected, _h.Presenter.ShownSteps[0], "Resumes without a new trigger signal.");
            Assert.IsFalse(_h.Service.IsCompleted("intro"));
        }

        [Test]
        public void VersionBump_Relaunch_RestartsAtFirstStep()
        {
            var definition = FourSteps();
            _h.Build();
            AdvanceTo(2);

            definition.Version = 2;
            _h.Reload();
            _h.Run(1.5);

            Assert.AreEqual("s0", _h.Presenter.ShownSteps[0]);
        }

        [Test]
        public void SavedSafeStepRenamed_Relaunch_RestartsAtFirstStep()
        {
            var definition = FourSteps();
            _h.Build();
            AdvanceTo(2);

            definition.Steps[2].Id = "renamed";
            _h.Reload();
            _h.Run(1.5);

            Assert.AreEqual("s0", _h.Presenter.ShownSteps[0]);
        }

        [Test]
        public void OnStart_CompletedAtStart_NoResumePoint_NotReplayedAfterKill()
        {
            FourSteps(TutorialCommitPolicy.OnStart);
            _h.Build();
            AdvanceTo(2);
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
            Assert.AreEqual(0, _h.Service.Progress.Active.Count);

            _h.Reload();
            _h.Service.Signal("boot");
            _h.Run(2);

            Assert.AreEqual(0, _h.Presenter.ShowCount);
        }

        [Test]
        public void OnEnd_NotCompletedUntilTheEnd_ResumePointKept()
        {
            FourSteps();
            _h.Build();
            AdvanceTo(2);

            Assert.IsFalse(_h.Service.IsCompleted("intro"));
            Assert.AreEqual("s2", _h.Service.Progress.Active[0].SafeStepId);
        }

        [Test]
        public void SkipAndFullRun_SaveIdenticalProgress()
        {
            FourSteps();
            _h.Build();
            AdvanceTo(3);
            _h.TapTarget();
            _h.Run(0.5);
            string finished = _h.Store.Json;

            using var other = new TutorialHarness();
            other.AddTutorial("intro", "boot", TutorialSteps.Tap("s0", safe: true), TutorialSteps.Tap("s1"));
            other.Build().Signal("boot");
            other.RunUntilShowing("s0");
            other.Service.SkipActive();
            other.Step();

            Assert.AreEqual(finished, other.Store.Json);
            Assert.IsTrue(other.Service.IsCompleted("intro"));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SkipAtEveryStep_EndsAtOnce_HidesOverlay_MarksCompleted(int skipAt)
        {
            FourSteps();
            _h.Build();
            AdvanceTo(skipAt);

            _h.Service.SkipActive();
            _h.Step();

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Presenter.IsVisible);
            Assert.IsTrue(_h.Service.IsCompleted("intro"));
            Assert.AreEqual(0, _h.Service.Progress.Active.Count);
        }

        [Test]
        public void TwoInterruptedRuns_BothKeepTheirResumePoints()
        {
            var a = _h.AddTutorial("a", "go-a", TutorialSteps.Tap("a0", safe: true), TutorialSteps.Tap("a1"));
            a.AllowedContexts.Add("map");
            _h.AddTutorial("b", "go-b", TutorialSteps.Tap("b0", safe: true), TutorialSteps.Tap("b1"));
            _h.Build().SetContext("map");
            _h.Service.Signal("go-a");
            _h.RunUntilShowing("a0");

            _h.Service.SetContext("level");
            _h.Service.Signal("go-b");
            _h.RunUntilShowing("b0");

            Assert.AreEqual(2, _h.Service.Progress.Active.Count);
            _h.Reload();
            Assert.AreEqual(2, _h.Service.QueuedCount);
        }
    }
}
