namespace Sinkii09.UIFramework
{
    // Engine timings in unscaled seconds. Phase 3 fills them from TutorialConfig.
    internal sealed class TutorialTimings
    {
        // Total time a step may spend looking for its target (across losses) before it counts as missing,
        // and the time a non-blocking step is on screen before the skip button appears.
        public double WatchdogSeconds = 8;
        // Quiet time after a tutorial or hint ends before the next tutorial may start.
        public double StartGapSeconds = 1;
        // Pause between two steps, so a double tap on "next" cannot complete the following step.
        public double StepGapSeconds = 0.3;
        // Taps this soon after a step appears are ignored (the tap that opened it is still in flight).
        public double TapDebounceSeconds = 0.3;
        // A hint rung ends after this long even if nobody taps.
        public double HintSeconds = 6;
    }
}
