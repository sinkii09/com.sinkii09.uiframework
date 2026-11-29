using System.Collections.Generic;
using NUnit.Framework;
using R3;
using Sinkii09.UIFramework.Testing;
using UnityEngine;

namespace Sinkii09.UIFramework.Tests
{
    /// <summary>
    /// Locks down the <see cref="ISafeAreaProvider"/> contract of <c>Runtime/Core/Events</c>: the Null-Object fallback
    /// reports the full screen and emits once per subscriber then completes; the scene provider mirrors
    /// <see cref="Screen.safeArea"/> from Awake, replays it to late subscribers and completes them when destroyed.
    /// </summary>
    public sealed class SafeAreaProviderContractTests
    {
        private sealed class Recorder
        {
            public readonly List<Rect> Values = new();
            public int Completions;
            public int Errors;

            public System.IDisposable Attach(Observable<Rect> source) =>
                source.Subscribe(
                    v => Values.Add(v),
                    _ => Errors++,
                    result =>
                    {
                        // R3 delivers a terminal failure through OnCompleted(Result.Failure).
                        if (result.IsFailure) Errors++;
                        else Completions++;
                    });
        }

        [Test, Invariant("UIF-CORE-EVENTS-01")]
        public void NullProvider_SafeArea_IsFullScreenRect()
        {
            var provider = new NullSafeAreaProvider();

            Assert.AreEqual(new Rect(0, 0, Screen.width, Screen.height), provider.SafeArea);
            Assert.That(provider.SafeArea.width, Is.GreaterThan(0f), "Rect.zero would collapse the safe-area panel");
            Assert.That(provider.SafeArea.height, Is.GreaterThan(0f), "Rect.zero would collapse the safe-area panel");
        }

        [Test, Invariant("UIF-CORE-EVENTS-02")]
        public void NullProvider_OnChanged_EmitsSafeAreaOncePerSubscriber_ThenCompletes()
        {
            var provider = new NullSafeAreaProvider();
            var first = new Recorder();
            var second = new Recorder();

            using (first.Attach(provider.OnChanged))
            using (second.Attach(provider.OnChanged))
            {
                foreach (var r in new[] { first, second })
                {
                    Assert.AreEqual(new[] { provider.SafeArea }, r.Values.ToArray(), "each subscriber gets exactly one value");
                    Assert.AreEqual(1, r.Completions, "Null-Object stream completes after its single value");
                    Assert.AreEqual(0, r.Errors);
                }
            }
        }

        [Test, Invariant("UIF-CORE-EVENTS-03")]
        public void SceneProvider_AfterAwake_MirrorsScreenSafeArea_AndReplaysItToSubscribers()
        {
            var go = new GameObject("SafeAreaProviderContract");
            try
            {
                var provider = go.AddComponent<SafeAreaProvider>(); // Awake runs here in PlayMode
                Assert.AreEqual(Screen.safeArea, provider.SafeArea);

                var first = new Recorder();
                var second = new Recorder();
                using (first.Attach(provider.OnChanged))
                using (second.Attach(provider.OnChanged))
                {
                    foreach (var r in new[] { first, second })
                    {
                        Assert.AreEqual(new[] { Screen.safeArea }, r.Values.ToArray(), "current value replayed on subscribe, once");
                        Assert.AreEqual(0, r.Completions, "stream stays open while the provider lives");
                        Assert.AreEqual(0, r.Errors);
                    }
                }
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        [Test, Invariant("UIF-CORE-EVENTS-04")]
        public void SceneProvider_OnDestroy_CompletesExistingSubscribers()
        {
            var go = new GameObject("SafeAreaProviderContract");
            try
            {
                var provider = go.AddComponent<SafeAreaProvider>();
                var recorder = new Recorder();

                using (recorder.Attach(provider.OnChanged))
                {
                    Object.DestroyImmediate(go);

                    Assert.AreEqual(1, recorder.Completions, "destroying the provider completes its stream");
                    Assert.AreEqual(0, recorder.Errors);
                    Assert.AreEqual(1, recorder.Values.Count, "no extra value is pushed on destroy");
                }
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        [Test, Invariant("UIF-CORE-EVENTS-05")]
        public void SceneProvider_DimensionChange_WithUnchangedSafeArea_EmitsNothing_AndStaysOpen()
        {
            var go = new GameObject("SafeAreaProviderContract");
            try
            {
                var provider = go.AddComponent<SafeAreaProvider>();
                var recorder = new Recorder();

                using (recorder.Attach(provider.OnChanged))
                {
                    for (var i = 0; i < 3; i++)
                        go.SendMessage("OnRectTransformDimensionsChange", SendMessageOptions.RequireReceiver);

                    Assert.AreEqual(Screen.safeArea, provider.SafeArea, "re-measure keeps mirroring Screen.safeArea");
                    Assert.AreEqual(new[] { Screen.safeArea }, recorder.Values.ToArray(),
                        "re-measuring an unchanged safe area must not re-emit (no spurious layout passes)");
                    Assert.AreEqual(0, recorder.Completions);
                    Assert.AreEqual(0, recorder.Errors);
                }
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }
    }
}
