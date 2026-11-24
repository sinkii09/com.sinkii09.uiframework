using NUnit.Framework;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // ResetProgress called from game code the service runs while taking or starting a run (review round 3):
    // a run taken before the reset never writes onto the fresh save, and the queue is never read past a change.
    public class TutorialResetOrderingTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        [Test]
        public void ResetProgress_FromEligibilityPredicate_RunNeverStartsOrWrites()
        {
            var definition = _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", safe: true));
            definition.EligibilityPredicate = "new-player";
            definition.CommitPolicy = TutorialCommitPolicy.OnStart;
            _h.Build().RegisterPredicate("new-player", () =>
            {
                _h.Service.ResetProgress();
                return true;
            });
            _h.Service.Signal("boot");

            _h.Run(1);

            Assert.IsFalse(_h.Service.IsCompleted("intro"), "OnStart must not mark completed on the reset save.");
            Assert.AreEqual(0, _h.Presenter.ShowCount);
            Assert.IsTrue(_h.Runner.IsIdle);
        }

        [Test]
        public void ResetProgress_FromReadinessProbe_ClearsTheQueueWithoutStarting()
        {
            _h.AddTutorial("intro", "boot", TutorialSteps.Tap("a", "btn", safe: true)).AllowedContexts.Add("map");
            _h.Probe.Valid("btn");
            _h.Build().SetContext("map");
            _h.Service.Signal("boot");
            _h.RunUntilShowing("a");
            _h.Service.SetContext("level");
            _h.Service.SetContext("map");
            Assert.AreEqual(1, _h.Service.QueuedCount);

            bool reset = false;
            _h.Probe.OnProbe = () =>
            {
                if (reset) return;
                reset = true;
                _h.Service.ResetProgress();
            };
            _h.Run(3);

            Assert.IsTrue(reset);
            Assert.AreEqual(0, _h.Service.QueuedCount);
            Assert.AreEqual(1, _h.Presenter.ShowCount);
            CollectionAssert.IsEmpty(_h.Errors);
        }

        [Test]
        public void RequestHint_EndedByItsShownCallback_ReturnsFalse()
        {
            _h.AddHint("level-1", 0, TutorialSteps.Tap("r0"));
            _h.Analytics.OnEvent = e => { if (e.StartsWith("hint")) _h.Service.SetContext("level"); };
            _h.Build();

            bool accepted = _h.Service.RequestHint("level-1");

            Assert.IsFalse(accepted);
            Assert.IsFalse(_h.Service.IsShowingHint);
        }
    }
}
