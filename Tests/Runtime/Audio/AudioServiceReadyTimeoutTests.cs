using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Sinkii09.UIFramework.Tests
{
    // The resident-bank ready timeout against stalled frames (#10): a cold Editor boot runs seconds per frame,
    // and a bank that lands a few frames in must not be reported as timed out. A bank that never lands still is.
    public class AudioServiceReadyTimeoutTests
    {
        private AudioPlayModeFixture _fixture;
        private AudioService _service;

        [SetUp]
        public void SetUp() => _fixture = new AudioPlayModeFixture();

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
            _service = null;
            _fixture.Destroy();
            AudioListener.pause = false;
        }

        // Completes a load after a number of frames, or only when released.
        private sealed class FrameCountedLoader : IAssetLoader
        {
            private readonly Dictionary<string, Object> _assets = new();
            private readonly UniTaskCompletionSource _release = new();

            public int FramesToLoad = -1; // -1: only Release completes it

            public void Add(string key, Object asset) => _assets[key] = asset;

            public void Release() => _release.TrySetResult();

            public async UniTask<T> LoadAssetAsync<T>(string key, CancellationToken ct = default) where T : Object
            {
                if (FramesToLoad < 0) await _release.Task.AttachExternalCancellation(ct);
                else
                    for (int i = 0; i < FramesToLoad; i++) await UniTask.Yield(PlayerLoopTiming.Update, ct);
                return (T)_assets[key];
            }

            public UniTask UnloadAsync(string key, CancellationToken ct = default) => UniTask.CompletedTask;
        }

        private (FrameCountedLoader loader, SoundEvent click) Boot(float timeoutSeconds, int framesToLoad)
        {
            var click = _fixture.Event("ui/click", _fixture.Group(AudioBus.Ui));
            var loader = new FrameCountedLoader { FramesToLoad = framesToLoad };
            loader.Add("ui", _fixture.Bank("ui", click));
            _fixture.Audio.ResidentBankKeys = new[] { "ui" };
            _fixture.Audio.ReadyTimeoutSeconds = timeoutSeconds;
            _fixture.Audio.MaxTickDeltaSeconds = 0.1f;
            _service = new AudioService(_fixture.Config, loader, _fixture.Signals);
            _service.Initialize();
            return (loader, click);
        }

        [UnityTest, Invariant("UIF-AUDIO-01")]
        public IEnumerator BankLandingAfterStalledFrames_IsNotReportedAsTimedOut()
        {
            // 5 frames of 0.5 s: ~2.5 s of realtime against a 1 s timeout, but only ~0.5 s of capped frame time.
            var (_, click) = Boot(timeoutSeconds: 1f, framesToLoad: 5);
            var ready = _service.ReadyAsync();

            float start = Time.realtimeSinceStartup;
            for (int frame = 0; frame < 30 && ready.Status == UniTaskStatus.Pending; frame++)
            {
                Thread.Sleep(500);
                yield return null;
            }

            Assert.AreEqual(UniTaskStatus.Succeeded, ready.Status, "ReadyAsync completed once the bank landed.");
            Assert.Greater(Time.realtimeSinceStartup - start, 1f, "The stall really exceeded the timeout in realtime.");
            Assert.IsTrue(_service.Play(click.Id).IsValid, "The resident bank is registered.");
            // An unexpected "[Audio] Resident banks still loading" error fails this test on its own.
        }

        [UnityTest, Invariant("UIF-AUDIO-01")]
        public IEnumerator BankThatNeverLands_StillTimesOut_AndRegistersWhenItLandsLate()
        {
            var (loader, click) = Boot(timeoutSeconds: 0.3f, framesToLoad: -1);
            LogAssert.Expect(LogType.Error, new Regex(@"\[Audio\] Resident banks still loading after"));
            var ready = _service.ReadyAsync();

            float deadline = Time.realtimeSinceStartup + 10f;
            while (ready.Status == UniTaskStatus.Pending && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(UniTaskStatus.Succeeded, ready.Status, "ReadyAsync is released by the timeout.");

            loader.Release();
            var bank = _service.LoadBankAsync("ui"); // joins the resident load: completes once that bank is in
            deadline = Time.realtimeSinceStartup + 10f;
            while (bank.Status == UniTaskStatus.Pending && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(UniTaskStatus.Succeeded, bank.Status, "The late resident load completed.");
            Assert.IsTrue(_service.Play(click.Id).IsValid, "A late resident bank still registers.");
        }
    }
}
