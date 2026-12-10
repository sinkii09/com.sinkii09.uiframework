using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // The resident-bank ready timeout counts frame time with each frame capped, so stalled frames (a cold Editor
    // boot runs seconds per frame) cannot expire it before the load had a fair number of frames (#10).
    public class ReadyTimeoutClockTests
    {
        private const double Tolerance = 1e-3;

        // Mostly normal frames, some long stalls, a few negatives and zeros.
        private static readonly Gen<float> FrameDelta = Gen.Choose(
            Gen.Float(0f, 0.05f),
            Gen.Float(0f, 0.2f),
            Gen.Float(0.5f, 5f),
            Gen.Elements(0f, -0.1f, float.NaN));

        private static readonly Gen<IReadOnlyList<float>> Frames = Gen.ListOf(FrameDelta, 0, 120);

        [Test, Invariant("UIF-AUDIO-ENGINE-01")]
        public void Expired_TracksTheCappedSum_NeverBeforeTimeoutOverCapFrames_AndStaysExpired() =>
            Property.ForAll(Gen.Float(0.05f, 3f), Gen.Float(0.01f, 0.5f), Frames, (timeout, cap, deltas) =>
            {
                var clock = new ReadyTimeoutClock(timeout, cap);
                double capped = 0;
                bool wasExpired = false;
                for (int i = 0; i < deltas.Count; i++)
                {
                    float dt = deltas[i];
                    bool expired = clock.Advance(dt);
                    capped += dt > 0f ? Math.Min(dt, cap) : 0.0;
                    int frames = i + 1;

                    Assert.AreEqual(expired, clock.Expired, "Advance returns Expired");
                    if (wasExpired) Assert.IsTrue(expired, $"frame {frames}: an expired clock stays expired");
                    if (capped >= timeout + Tolerance)
                        Assert.IsTrue(expired, $"frame {frames}: capped sum {capped} >= timeout {timeout}");
                    if (capped <= timeout - Tolerance)
                        Assert.IsFalse(expired, $"frame {frames}: capped sum {capped} < timeout {timeout}");
                    if ((double)frames * cap <= timeout - Tolerance)
                        Assert.IsFalse(expired, $"frame {frames}: {frames} x cap {cap} < timeout {timeout}, however long the frames");
                    wasExpired = expired;
                }
            });

        [Test]
        public void StalledColdBootFrames_CountOneCapEach()
        {
            var clock = new ReadyTimeoutClock(5f, 0.1f);
            for (int i = 0; i < 10; i++) Assert.IsFalse(clock.Advance(3f), $"stalled frame {i + 1}");
            Assert.AreEqual(1f, clock.ElapsedSeconds, 1e-4f);
        }

        [Test]
        public void ZeroTimeout_IsExpiredAtOnce()
        {
            var clock = new ReadyTimeoutClock(0f, 0.1f);
            Assert.IsTrue(clock.Expired);
            Assert.IsTrue(clock.Advance(0f));
        }
    }
}
