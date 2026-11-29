using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;
using UnityEngine.TestTools;
using static Sinkii09.UIFramework.Tests.SaveTestHelpers;

namespace Sinkii09.UIFramework.Tests
{
    // Issue #5: a failed create completed its in-flight UniTaskCompletionSource with the exception
    // and rethrew it to the caller. With no joiner nobody read the source, so UniTask published the
    // exception from the ExceptionHolder finalizer and failed whichever test was running at GC time.
    public class UIViewFactoryUnobservedExceptionTests
    {
        private readonly GameObjectTracker _gos = new();
        private readonly List<Exception> _unobserved = new();
        private bool _savedDispatch;

        [SetUp]
        public void SetUp()
        {
            _unobserved.Clear();
            // Finalizers run off the main thread; with main-thread dispatch on, UniTask posts the
            // report to a later player-loop tick. Report inline so the assertion sees it.
            _savedDispatch = UniTaskScheduler.DispatchUnityMainThread;
            UniTaskScheduler.DispatchUnityMainThread = false;
            UniTaskScheduler.UnobservedTaskException += OnUnobserved;
        }

        [TearDown]
        public void TearDown()
        {
            UniTaskScheduler.UnobservedTaskException -= OnUnobserved;
            UniTaskScheduler.DispatchUnityMainThread = _savedDispatch;
            _gos.DestroyAll();
        }

        private void OnUnobserved(Exception ex)
        {
            lock (_unobserved) _unobserved.Add(ex);
        }

        [UnityTest, Invariant("UIF-CORE-MVVM-01")]
        public IEnumerator FailedCreate_NoJoiner_LeavesNoUnobservedException() => UniTask.ToCoroutine(async () =>
        {
            var boom = new InvalidOperationException("boom");
            var error = await FailOnceAsync(boom);
            Assert.AreSame(boom, error, "the creating caller must get the original exception");

            await CollectAsync();
            AssertNotPublished(boom);
        });

        [UnityTest, Invariant("UIF-CORE-MVVM-01")]
        public IEnumerator FailedCreate_TwoConcurrentCallers_BothSeeOriginal_NoUnobserved() => UniTask.ToCoroutine(async () =>
        {
            var boom = new InvalidOperationException("boom");
            var (first, second) = await FailTwiceConcurrentlyAsync(boom);
            Assert.AreSame(boom, first, "the creating caller must get the original exception");
            Assert.AreSame(boom, second, "the joined caller must get the original exception");

            await CollectAsync();
            AssertNotPublished(boom);
        });

        // Non-inlined so no local of the test body keeps the factory (and its completion source) alive.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private async UniTask<Exception> FailOnceAsync(Exception boom)
        {
            var loader = new FakeUILoader(_gos) { LoadError = boom };
            loader.RegisterPrefab<TestView>("TestView");
            var factory = new UIViewFactory(loader, UITestHelpers.BuildContainer(), null);
            return await CaptureAsync(async () =>
                await factory.CreateAsync(typeof(TestView), typeof(TestViewModel), "TestView"));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private async UniTask<(Exception, Exception)> FailTwiceConcurrentlyAsync(Exception boom)
        {
            var loader = new FakeUILoader(_gos) { LoadError = boom, LoadDelayFrames = 2 };
            loader.RegisterPrefab<TestView>("TestView");
            var factory = new UIViewFactory(loader, UITestHelpers.BuildContainer(), null);
            var t1 = CaptureAsync(async () =>
                await factory.CreateAsync(typeof(TestView), typeof(TestViewModel), "TestView"));
            var t2 = CaptureAsync(async () =>
                await factory.CreateAsync(typeof(TestView), typeof(TestViewModel), "TestView"));
            var first = await t1;
            var second = await t2;
            Assert.AreEqual(1, loader.LoadCount, "the second caller must join the in-flight create");
            return (first, second);
        }

        // Twice, with a frame between, because Unity's conservative GC can miss an object on the
        // first pass while a stale stack slot still points at it.
        private static async UniTask CollectAsync()
        {
            for (int i = 0; i < 2; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                await UniTask.Yield();
            }
        }

        private void AssertNotPublished(Exception boom)
        {
            lock (_unobserved)
            {
                foreach (var ex in _unobserved)
                    Assert.AreNotSame(boom, ex, "UniTask published the failed create as an unobserved exception");
            }
        }
    }
}
