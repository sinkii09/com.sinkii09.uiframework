using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // The Back handler and toast suspension live exactly as long as a blocking step is on screen.
    public class TutorialPresenterHooksTests
    {
        private sealed class ManualBackSource : IBackButtonSource
        {
            public readonly Subject<Unit> Back = new();
            public Observable<Unit> OnBack => Back;
        }

        private sealed class PrefixResolver : ITutorialTextResolver
        {
            public string Resolve(string textOrKey) => "loc:" + textOrKey;
        }

        private FakeTutorialPresenter _inner;
        private CountingNotificationSuspender _suspender;
        private ManualBackSource _source;
        private BackButtonRouter _router;
        private FakeTutorialClock _clock;
        private List<string> _errors;
        private string _skipLabel;
        private int _skips;
        private ITutorialTextResolver _text;

        [SetUp]
        public void SetUp()
        {
            _inner = new FakeTutorialPresenter();
            _suspender = new CountingNotificationSuspender();
            _source = new ManualBackSource();
            _router = new BackButtonRouter(_source);
            _router.Initialize();
            _clock = new FakeTutorialClock();
            _errors = new List<string>();
            _skipLabel = null;
            _skips = 0;
            _text = null;
        }

        [TearDown]
        public void TearDown() => _router.Dispose();

        private TutorialPresenterHooks Hooks(double maxSuspend = 30) =>
            new(_inner, s => _skipLabel = s, _suspender, _router, _text, "Skip", _clock, maxSuspend, () => _skips++,
                _errors.Add);

        private static TutorialPresentation Present(bool blocking) =>
            new("t", TutorialSteps.Tap("s1", "target"), "target", null, null, blocking, isHint: false);

        [Test]
        public void Show_BlockingTwice_HoldsOneTokenAndRoutesBackToSkip()
        {
            var hooks = Hooks();
            hooks.Show(Present(blocking: true));
            hooks.Show(Present(blocking: true));

            Assert.AreEqual(1, _suspender.Active, "consecutive blocking steps share one token");
            _source.Back.OnNext(Unit.Default);
            Assert.AreEqual(1, _skips);
        }

        [Test]
        public void Show_NonBlockingAfterBlocking_ReleasesTokenAndBack()
        {
            var hooks = Hooks();
            hooks.Show(Present(blocking: true));
            hooks.Show(Present(blocking: false));

            Assert.AreEqual(0, _suspender.Active);
            Assert.IsFalse(hooks.IsBackRegistered);
            _source.Back.OnNext(Unit.Default);
            Assert.AreEqual(0, _skips, "Back belongs to the game during non-blocking steps");
        }

        [Test]
        public void Hide_Twice_ReleasesOnce()
        {
            var hooks = Hooks();
            hooks.Show(Present(blocking: true));
            hooks.Hide();
            hooks.Hide();

            Assert.AreEqual(1, _suspender.Disposals);
            Assert.AreEqual(0, _suspender.Active);
            Assert.IsFalse(hooks.IsBackRegistered);
            Assert.AreEqual(2, _inner.HideCount);
        }

        [Test]
        public void Show_InnerThrows_BlockingStillRoutesBack()
        {
            _inner.ThrowOnShow = true;
            var hooks = Hooks();
            Assert.Throws<InvalidOperationException>(() => hooks.Show(Present(blocking: true)));

            Assert.IsTrue(hooks.IsBackRegistered);
            Assert.AreEqual(1, _suspender.Active);
        }

        [Test]
        public void Tick_PastCapMinusOne_ReleasesTokenAndNextBlockingShowTakesANewOne()
        {
            var hooks = Hooks(maxSuspend: 30);
            hooks.Show(Present(blocking: true));

            _clock.Now += 28.9;
            hooks.Tick();
            Assert.AreEqual(1, _suspender.Active);

            _clock.Now += 0.2; // 29.1 s: past cap - 1
            hooks.Tick();
            Assert.AreEqual(0, _suspender.Active);
            Assert.IsTrue(hooks.IsBackRegistered, "only the toast hold ends early; Back still skips");

            hooks.Show(Present(blocking: true));
            Assert.AreEqual(2, _suspender.Taken);
        }

        [Test]
        public void Tick_OneSecondCap_ReleasesAtHalfNotAtOnce()
        {
            var hooks = Hooks(maxSuspend: 1);
            hooks.Show(Present(blocking: true));
            hooks.Tick();
            Assert.AreEqual(1, _suspender.Active);

            _clock.Now += 0.5;
            hooks.Tick();
            Assert.AreEqual(0, _suspender.Active);
        }

        [Test]
        public void SetSkipVisible_Resolver_SetsResolvedLabel()
        {
            _text = new PrefixResolver();
            Hooks().SetSkipVisible(true);

            Assert.AreEqual("loc:Skip", _skipLabel);
            Assert.IsTrue(_inner.SkipVisible);
        }

        [Test]
        public void SetSkipVisible_ThrowingResolver_ShowsRawLabelAndLogsOnce()
        {
            _text = new ThrowingTextResolver();
            var hooks = Hooks();
            hooks.SetSkipVisible(true);
            hooks.SetSkipVisible(true);

            Assert.AreEqual("Skip", _skipLabel);
            Assert.AreEqual(1, _errors.Count);
        }

        [Test]
        public void BackHandler_HandleBack_CompletesSynchronouslyWithTopPriority()
        {
            int skips = 0;
            var handler = new TutorialBackHandler(() => skips++);
            var task = handler.HandleBackAsync();

            Assert.AreEqual(UniTaskStatus.Succeeded, task.Status);
            Assert.AreEqual(1, skips);
            Assert.AreEqual(int.MaxValue, handler.Priority);
        }
    }
}
