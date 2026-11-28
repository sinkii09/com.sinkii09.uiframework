using System;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sinkii09.UIFramework.Testing;

namespace Sinkii09.UIFramework.Tests.Editor
{
    /// <summary>
    /// Locks down the time and badge helpers: <c>m:ss</c> / <c>h:mm:ss</c> always add back up to the whole seconds of the
    /// input, negatives clamp to zero, and badge counts above the cap print <c>{cap}+</c>.
    /// </summary>
    public class UIFormatUtilsTimeAndBadgeTests
    {
        private const float MaxSeconds = 359999f;
        private static readonly Regex MinSec = new Regex(@"^(\d+):(\d{2})$");
        private static readonly Regex HourMinSec = new Regex(@"^(\d+):(\d{2}):(\d{2})$");

        private static string Exact(float t) => t.ToString("R", CultureInfo.InvariantCulture);

        private static long WholeSeconds(float t) => (long)Math.Floor((double)t);

        /// <summary>The float one step below <paramref name="value"/> (positive values only).</summary>
        private static float StepBelow(float value) =>
            BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) - 1);

        private static void AssertMinSec(float t)
        {
            var text = UIFormatUtils.FormatTime(t);
            var match = MinSec.Match(text);
            Assert.IsTrue(match.Success, $"FormatTime({Exact(t)}) = \"{text}\" is not m:ss");
            var m = long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            var ss = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            Assert.That(ss, Is.InRange(0, 59), $"FormatTime({Exact(t)}) = \"{text}\": seconds out of range");
            Assert.AreEqual(WholeSeconds(t), m * 60 + ss, $"FormatTime({Exact(t)}) = \"{text}\"");
        }

        private static void AssertTimeLong(float t)
        {
            var text = UIFormatUtils.FormatTimeLong(t);
            if (WholeSeconds(t) < 3600)
            {
                Assert.AreEqual(UIFormatUtils.FormatTime(t), text, $"FormatTimeLong({Exact(t)}) below one hour");
                return;
            }

            var match = HourMinSec.Match(text);
            Assert.IsTrue(match.Success, $"FormatTimeLong({Exact(t)}) = \"{text}\" is not h:mm:ss");
            var h = long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            var mm = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            var ss = int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
            Assert.That(h, Is.GreaterThanOrEqualTo(1), $"FormatTimeLong({Exact(t)}) = \"{text}\"");
            Assert.That(mm, Is.InRange(0, 59), $"FormatTimeLong({Exact(t)}) = \"{text}\": minutes out of range");
            Assert.That(ss, Is.InRange(0, 59), $"FormatTimeLong({Exact(t)}) = \"{text}\": seconds out of range");
            Assert.AreEqual(WholeSeconds(t), h * 3600 + mm * 60 + ss, $"FormatTimeLong({Exact(t)}) = \"{text}\"");
        }

        [Test, Invariant("UIF-UTILITIES-01")]
        public void FormatTime_InRange_PrintsMinutesAndTwoDigitSecondsThatSumToWholeSeconds() =>
            Property.ForAll(Gen.Float(0f, MaxSeconds), AssertMinSec);

        // Fixed cases: one float step below a minute boundary, where float division can round up.
        [Test, Invariant("UIF-UTILITIES-01")]
        public void FormatTime_OneStepBelowMinuteBoundary_SumsToWholeSeconds(
            [Values(60f, 120f, 3600f, 60000f, 359940f)] float boundary)
        {
            AssertMinSec(boundary);
            AssertMinSec(StepBelow(boundary));
        }

        [Test, Invariant("UIF-UTILITIES-01")]
        public void FormatTime_Negative_PrintsZero([Values(-0.001f, -1f, -59.9f, -3600f, float.MinValue)] float t)
        {
            Assert.AreEqual("0:00", UIFormatUtils.FormatTime(t));
        }

        [Test, Invariant("UIF-UTILITIES-02")]
        public void FormatTimeLong_InRange_MatchesFormatTimeBelowAnHourAndHoursMinutesSecondsAbove() =>
            Property.ForAll(Gen.Float(0f, MaxSeconds), AssertTimeLong);

        // A uniform draw over [0, 359999] lands under one hour only ~1% of the time; this covers that branch densely.
        [Test, Invariant("UIF-UTILITIES-02")]
        public void FormatTimeLong_BelowAnHour_MatchesFormatTime() =>
            Property.ForAll(Gen.Float(0f, 3600f), AssertTimeLong);

        // Fixed cases: one float step below an hour or minute boundary, where float division can round up.
        [Test, Invariant("UIF-UTILITIES-02")]
        public void FormatTimeLong_OneStepBelowBoundary_SumsToWholeSeconds(
            [Values(3600f, 7200f, 36060f, 356400f, 359940f)] float boundary)
        {
            AssertTimeLong(boundary);
            AssertTimeLong(StepBelow(boundary));
        }

        [Test, Invariant("UIF-UTILITIES-03")]
        public void FormatBadgeCount_PrintsCountUpToCapAndCapPlusAbove() =>
            Property.ForAll(Gen.Int(1, 999), Gen.Int(0, 2000), (cap, count) =>
            {
                var expected = count <= cap
                    ? count.ToString(CultureInfo.InvariantCulture)
                    : cap.ToString(CultureInfo.InvariantCulture) + "+";
                Assert.AreEqual(expected, UIFormatUtils.FormatBadgeCount(count, cap), $"count {count}, cap {cap}");
            });

        [TestCase(0, "0")]
        [TestCase(99, "99")]
        [TestCase(100, "99+")]
        [TestCase(2000, "99+")]
        [Invariant("UIF-UTILITIES-03")]
        public void FormatBadgeCount_DefaultCap_Is99(int count, string expected)
        {
            Assert.AreEqual(expected, UIFormatUtils.FormatBadgeCount(count));
        }
    }
}
