using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // The debug window's force start: ends what runs, starts at the nearest safe step, wins over a queued entry.
    public class TutorialDebugStartTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        // prefix: distinct step ids per tutorial, so RunUntilShowing cannot pass on the wrong one.
        private void FourSteps(string id = "t", string trigger = "boot", string prefix = "s") =>
            _h.AddTutorial(id, trigger, TutorialSteps.Tap(prefix + "0", safe: true), TutorialSteps.Tap(prefix + "1"),
                           TutorialSteps.Tap(prefix + "2", safe: true), TutorialSteps.Tap(prefix + "3"));

        [Test]
        public void DebugStart_StepIndex_StartsAtNearestSafeStepAtOrBefore()
        {
            FourSteps();
            _h.Build();

            Assert.IsTrue(_h.Service.DebugStart("t", 3));

            _h.RunUntilShowing("s2");
        }

        [Test]
        public void DebugStart_CompletedTutorial_RunsAgain()
        {
            FourSteps();
            _h.Build();
            _h.Service.Signal("boot");
            _h.RunUntilShowing("s0");
            _h.Service.SkipActive();
            _h.Run(1);
            Assert.IsTrue(_h.Service.IsCompleted("t"));

            _h.Service.DebugStart("t", 0);

            _h.RunUntilShowing("s0");
        }

        [Test]
        public void DebugStart_AlreadyQueued_UsesTheNewIndex()
        {
            FourSteps();
            _h.Navigation.IsTransitioning = true; // holds the triggered entry in the queue
            _h.Build();
            _h.Service.Signal("boot");
            _h.Run(0.5);
            Assert.AreEqual(1, _h.Service.QueuedCount);

            _h.Service.DebugStart("t", 2);
            _h.Navigation.IsTransitioning = false;

            _h.RunUntilShowing("s2");
            Assert.AreEqual(0, _h.Service.QueuedCount);
        }

        [Test]
        public void DebugStart_WhileAnotherRuns_EndsItAndStartsTheChosenOne()
        {
            FourSteps("a", "go-a", "a");
            FourSteps("b", "go-b", "b");
            _h.Build();
            _h.Service.Signal("go-a");
            _h.RunUntilShowing("a0");

            _h.Service.DebugStart("b", 0);
            _h.RunUntilShowing("b0");

            Assert.AreEqual("b", _h.Service.ActiveTutorialId);
        }

        [Test]
        public void DebugStart_FromInsideACallback_IsRefused()
        {
            FourSteps();
            bool? accepted = null;
            _h.Analytics.OnEvent = entry =>
            {
                if (entry.StartsWith("shown")) accepted ??= _h.Service.DebugStart("t", 2);
            };
            _h.Build();
            _h.Service.Signal("boot");
            _h.RunUntilShowing("s0");

            Assert.AreEqual(false, accepted);
            Assert.AreEqual(1, _h.Errors.Count);
        }

        [Test]
        public void DebugStart_UnknownId_ReturnsFalseAndLogs()
        {
            _h.Build();

            Assert.IsFalse(_h.Service.DebugStart("nope", 0));
            Assert.AreEqual(1, _h.Errors.Count);
        }
    }
}
