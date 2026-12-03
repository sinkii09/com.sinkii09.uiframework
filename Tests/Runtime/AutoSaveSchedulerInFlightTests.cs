using System;
using System.Collections;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sinkii09.UIFramework.Tests
{
    // A flush that arrives while Tick's write of the same key is still running. Two awaiters hold the
    // same in-flight task at once (Tick's failure logger and FlushAsync); with a single-continuation
    // task the second one threw "Already continuation registered". CountingSaveService.Gate holds the
    // write open, and the internal Tick(dt) seam starts it, so the interleaving is fixed.
    public class AutoSaveSchedulerInFlightTests
    {
        private const string Key = "AutoSaveInFlightKey";
        private const float Debounce = 2f;
        private const float MaxLatency = 15f;

        [UnityTest]
        [Invariant("UIF-CORE-PERSISTENCE-01")]
        public IEnumerator FlushAsync_WhileATickWriteIsInFlight_WaitsWithoutThrowingAndTheNextFlushWritesTheNewerState()
            => UniTask.ToCoroutine(async () =>
        {
            var saves = new CountingSaveService { Gate = new UniTaskCompletionSource() };
            var scheduler = new AutoSaveScheduler(saves, Debounce, MaxLatency);
            var older = new CountingSavePayload { Value = 1 };
            var newer = new CountingSavePayload { Value = 2 };
            var current = older;
            scheduler.Register(Key, () => current);
            scheduler.MarkDirty(Key);
            scheduler.Tick(Debounce); // starts the write of `older`, held open by the gate

            current = newer;
            scheduler.MarkDirty(Key);
            var flush = scheduler.FlushAsync();
            Assert.That(flush.Status, Is.EqualTo(UniTaskStatus.Pending), "the flush must wait for the in-flight write");

            saves.Gate.TrySetResult();
            await flush;

            Assert.That(saves.AsyncWrites, Is.EqualTo(1));
            Assert.That(saves.Payloads[0], Is.SameAs(older));

            await scheduler.FlushAsync();

            Assert.That(saves.AsyncWrites, Is.EqualTo(2), "the state marked during the write is written next");
            Assert.That(saves.Payloads[1], Is.SameAs(newer));
        });

        [UnityTest]
        [Invariant("UIF-CORE-PERSISTENCE-02")]
        public IEnumerator FlushAsync_InFlightTickWriteFails_FlushThrowsLoggerLogsAndTheRetryLands()
            => UniTask.ToCoroutine(async () =>
        {
            var saves = new CountingSaveService { Gate = new UniTaskCompletionSource(), FailNextAsyncWrite = true };
            var scheduler = new AutoSaveScheduler(saves, Debounce, MaxLatency);
            scheduler.Register(Key, () => new CountingSavePayload());
            scheduler.MarkDirty(Key);
            scheduler.Tick(Debounce);
            var flush = scheduler.FlushAsync();
            Assert.That(flush.Status, Is.EqualTo(UniTaskStatus.Pending), "the flush must wait for the in-flight write");

            // Tick's logger sees the failure too: it awaits the same write.
            LogAssert.Expect(LogType.Error, new Regex($"\\[AutoSave\\] Save of '{Key}' failed"));
            saves.Gate.TrySetResult();
            string error = null;
            try
            {
                await flush;
            }
            catch (InvalidOperationException ex)
            {
                error = ex.Message;
            }

            Assert.That(error, Is.EqualTo("simulated write failure"), "the flush surfaces the write's own failure");
            Assert.That(saves.AsyncWrites, Is.EqualTo(0));

            await scheduler.FlushAsync();

            Assert.That(saves.AsyncWrites, Is.EqualTo(1), "the failed write left the key dirty, so the retry lands");
        });
    }
}
