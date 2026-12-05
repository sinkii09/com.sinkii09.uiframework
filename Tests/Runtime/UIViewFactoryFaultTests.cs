using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sinkii09.UIFramework.Tests
{
    // UIViewFactory failure paths: who gets a failed create's exception, that UniTask never reports it as unobserved,
    // and that a failure never strands the in-flight entry for later creates.
    public sealed class UIViewFactoryFaultTests
    {
        private GameObjectTracker _gos;
        private FakeUILoader _loader;
        private UIViewFactory _factory;
        private Exception _watched;
        private Exception _reportedUnobserved;

        [SetUp]
        public void SetUp()
        {
            _gos = new GameObjectTracker();
            _loader = new FakeUILoader(_gos);
            _factory = new UIViewFactory(_loader, UITestHelpers.BuildContainer(), null);
            UniTaskScheduler.UnobservedTaskException += RecordUnobserved;
        }

        [TearDown]
        public void TearDown()
        {
            UniTaskScheduler.UnobservedTaskException -= RecordUnobserved;
            _loader.UnloadGate = null;
            _loader.UnloadError = null;
            _factory.Dispose();
            _gos.DestroyAll();
        }

        [UnityTest]
        [Invariant("UIF-CORE-MVVM-01")]
        public IEnumerator FailedCreate_NoJoiner_NotReportedAsUnobserved() => UniTask.ToCoroutine(async () =>
        {
            _watched = new InvalidOperationException("test: load failed");
            await CreateExpectingAsync(_watched);

            // The source becomes garbage once the create returns; its finalizer posts a report to the main thread.
            for (int round = 0; round < 3; round++)
            {
                await UniTask.DelayFrame(2);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                await UniTask.DelayFrame(2);
            }

            Assert.IsNull(_reportedUnobserved, "a failed create the caller already got must not be reported again as unobserved");
        });

        [UnityTest]
        [Invariant("UIF-CORE-MVVM-01")]
        public IEnumerator FailedCreate_JoinerDuringCleanup_GetsTheSameException() => UniTask.ToCoroutine(async () =>
        {
            _loader.RegisterPrefab<ThrowingBindView>(nameof(ThrowingBindView));
            _loader.UnloadGate = new UniTaskCompletionSource();

            // Bind throws synchronously, so the first create is already parked in its cleanup's unload here.
            var first = _factory.CreateAsync(typeof(ThrowingBindView), typeof(TestViewModel), nameof(ThrowingBindView));
            var joiner = _factory.CreateAsync(typeof(ThrowingBindView), typeof(TestViewModel), nameof(ThrowingBindView));
            Assert.AreEqual(UniTaskStatus.Pending, first.Status, "precondition: the first create waits in its cleanup");
            Assert.AreEqual(UniTaskStatus.Faulted, joiner.Status, "the joiner joined the already-faulted source");
            _loader.UnloadGate.TrySetResult();

            var fromFirst = await CatchAsync(first);
            var fromJoiner = await CatchAsync(joiner);
            Assert.AreEqual(ThrowingBindView.Message, fromFirst.Message);
            Assert.AreSame(fromFirst, fromJoiner, "a caller that joined the failed create gets the original exception");
        });

        [UnityTest]
        [Invariant("UIF-CORE-MVVM-01")]
        public IEnumerator FailedCleanup_CallerStillGetsTheOriginal() => UniTask.ToCoroutine(async () =>
        {
            _loader.RegisterPrefab<ThrowingBindView>(nameof(ThrowingBindView));
            _loader.UnloadError = new InvalidOperationException("test: unload failed");
            LogAssert.Expect(LogType.Exception, new Regex("test: unload failed"));

            var error = await CatchAsync(_factory.CreateAsync(typeof(ThrowingBindView), typeof(TestViewModel), nameof(ThrowingBindView)));

            Assert.AreEqual(ThrowingBindView.Message, error.Message, "a cleanup failure must not replace the create's own error");
        });

        [UnityTest]
        [Invariant("UIF-CORE-MVVM-02")]
        public IEnumerator FactoryResetThrows_LaterCreateRuns() => UniTask.ToCoroutine(async () =>
        {
            _loader.RegisterPrefab<ThrowingCleanupView>(nameof(ThrowingCleanupView));
            var view = (ThrowingCleanupView)await _factory.CreateAsync(typeof(ThrowingCleanupView), typeof(TestViewModel), nameof(ThrowingCleanupView));
            view.ThrowOnNextCleanup = true;

            var error = await CatchAsync(_factory.CreateAsync(typeof(ThrowingCleanupView), typeof(TestViewModel), nameof(ThrowingCleanupView)));
            Assert.AreEqual(ThrowingCleanupView.Message, error.Message);

            var again = _factory.CreateAsync(typeof(ThrowingCleanupView), typeof(TestViewModel), nameof(ThrowingCleanupView));
            await UniTask.DelayFrame(5);
            Assert.AreEqual(UniTaskStatus.Succeeded, again.Status, "a failed reset must not leave the view type in flight forever");
            Assert.AreSame(view, await again, "the cached instance is reused once the reset succeeds");
        });

        private void RecordUnobserved(Exception reported)
        {
            if (ReferenceEquals(reported, _watched)) _reportedUnobserved = reported;
        }

        // Not inlined, so no stack slot of the test keeps the factory's completion source alive for the GC.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private async UniTask CreateExpectingAsync(Exception loadError)
        {
            _loader.LoadError = loadError;
            var error = await CatchAsync(_factory.CreateAsync(typeof(TestView), typeof(TestViewModel), nameof(TestView)));
            _loader.LoadError = null;
            Assert.AreSame(loadError, error, "the creating caller gets the loader's exception");
        }

        private static async UniTask<InvalidOperationException> CatchAsync(UniTask<IUIView> create)
        {
            try
            {
                await create;
            }
            catch (InvalidOperationException e)
            {
                return e;
            }

            Assert.Fail("the create was expected to fail");
            return null;
        }
    }
}
