using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // On-request hints: rungs, cap, how a rung ends, and how hints and tutorials exclude each other.
    public class TutorialHintTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        private void ThreeRungs(int maxShows = 0) =>
            _h.AddHint("level-1", maxShows,
                TutorialSteps.OnSignal("r0", "never"), TutorialSteps.OnSignal("r1", "never"), TutorialSteps.OnSignal("r2", "never"));

        private void ShowAndEndHint(string expectedRung)
        {
            Assert.IsTrue(_h.Service.RequestHint("level-1"));
            _h.RunUntilShowing(expectedRung);
            _h.TapTarget(onTarget: false);
            Assert.IsTrue(_h.Runner.IsIdle, "A tap anywhere ends a rung, whatever its CompleteOn.");
        }

        [Test]
        public void EachPress_ShowsNextRung_LastRungRepeats()
        {
            ThreeRungs();
            _h.Build();

            ShowAndEndHint("r0");
            ShowAndEndHint("r1");
            ShowAndEndHint("r2");
            ShowAndEndHint("r2");
        }

        // QA W4: a rung that never reaches the screen must not use up the lesson.
        [Test]
        public void RungThatNeverShows_IsNotCharged()
        {
            _h.AddHint("level-1", 1, TutorialSteps.Tap("r0", "piece"), TutorialSteps.Tap("r1"));
            _h.Build();

            Assert.IsTrue(_h.Service.RequestHint("level-1"));
            _h.Run(_h.Timings.WatchdogSeconds + 1);
            Assert.IsTrue(_h.Runner.IsIdle, "the rung's target never appeared");

            _h.Probe.Valid("piece");
            ShowAndEndHint("r0");
            Assert.IsFalse(_h.Service.RequestHint("level-1"), "the shown rung is what spends MaxShows");
        }

        [Test]
        public void RungReshownAfterNavigation_IsChargedOnce()
        {
            ThreeRungs();
            _h.Build();
            Assert.IsTrue(_h.Service.RequestHint("level-1"));
            _h.RunUntilShowing("r0");

            _h.Navigation.IsTransitioning = true;
            _h.Step();
            _h.Navigation.IsTransitioning = false;
            _h.RunUntilShowing("r0");
            _h.TapTarget(onTarget: false);

            ShowAndEndHint("r1");
        }

        [Test]
        public void ResetFromTheRungsShow_LeavesTheLessonUncharged()
        {
            ThreeRungs();
            _h.Build();
            _h.Presenter.OnShow = () => _h.Service.ResetProgress();

            Assert.IsTrue(_h.Service.RequestHint("level-1"));
            _h.Run(1);
            _h.Presenter.OnShow = null;
            _h.Run(_h.Timings.StartGapSeconds + 1);

            ShowAndEndHint("r0");
        }

        [Test]
        public void MaxShows_CapsPresses()
        {
            ThreeRungs(maxShows: 1);
            _h.Build();

            ShowAndEndHint("r0");

            Assert.IsFalse(_h.Service.RequestHint("level-1"));
        }

        [Test]
        public void RungNobodyTaps_EndsAfterHintSeconds()
        {
            ThreeRungs();
            _h.Build().RequestHint("level-1");
            _h.RunUntilShowing("r0");

            _h.Run(_h.Timings.HintSeconds + 0.1);

            Assert.IsTrue(_h.Runner.IsIdle);
        }

        [Test]
        public void HintWhileTutorialRuns_IsRefused()
        {
            ThreeRungs();
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().Signal("boot");
            _h.RunUntilShowing("a");

            Assert.IsFalse(_h.Service.RequestHint("level-1"));
        }

        [Test]
        public void TutorialTriggeredDuringHint_WaitsForTheHintAndTheGap()
        {
            ThreeRungs();
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            _h.Build().RequestHint("level-1");
            _h.RunUntilShowing("r0");
            _h.Service.Signal("boot");
            _h.Run(1);
            Assert.IsTrue(_h.Service.IsShowingHint);

            _h.TapTarget(onTarget: false);
            Assert.IsNull(_h.Service.ActiveTutorialId, "The start gap follows the hint.");
            _h.RunUntilShowing("a");
        }

        [Test]
        public void ContextChange_EndsHint()
        {
            ThreeRungs();
            _h.Build().RequestHint("level-1");
            _h.RunUntilShowing("r0");

            _h.Service.SetContext("map");

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.IsFalse(_h.Presenter.IsVisible);
        }

        [Test]
        public void HintTargetMissing_EndsHint()
        {
            _h.AddHint("level-1", 0, TutorialSteps.Tap("r0", "piece"));
            _h.Build().RequestHint("level-1");

            _h.Run(_h.Timings.WatchdogSeconds + 1);

            Assert.IsTrue(_h.Runner.IsIdle);
            Assert.AreEqual(0, _h.Presenter.ShowCount);
        }

        [Test]
        public void UnknownLesson_IsRefusedWithAnError()
        {
            _h.Build();

            Assert.IsFalse(_h.Service.RequestHint("nope"));
            Assert.IsNotEmpty(_h.Errors);
        }

        [Test]
        public void HintCount_SurvivesRelaunch()
        {
            ThreeRungs();
            _h.Build();
            ShowAndEndHint("r0");

            _h.Reload();

            ShowAndEndHint("r1");
        }
    }
}
