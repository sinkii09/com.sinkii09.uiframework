namespace Sinkii09.UIFramework
{
    // Counts frame time toward the resident-bank ready timeout, each frame's share capped. A stalled main thread
    // (a cold Editor boot can run ~3 s per frame) then adds at most one cap per frame, so the timeout measures
    // "the load is taking too long", not "the frames were slow". Expiry needs at least timeout / cap Advance calls.
    internal sealed class ReadyTimeoutClock
    {
        private const float MinStepSeconds = 0.001f;

        private readonly float _timeoutSeconds;
        private readonly float _maxStepSeconds;

        public ReadyTimeoutClock(float timeoutSeconds, float maxStepSeconds)
        {
            _timeoutSeconds = timeoutSeconds > 0f ? timeoutSeconds : 0f;
            _maxStepSeconds = maxStepSeconds >= MinStepSeconds ? maxStepSeconds : MinStepSeconds;
            Expired = _timeoutSeconds <= 0f;
        }

        public float ElapsedSeconds { get; private set; }

        public bool Expired { get; private set; }

        /// <summary>Adds one frame's delta, clamped to [0, max step] (NaN counts as 0). Returns <see cref="Expired"/>.</summary>
        public bool Advance(float deltaSeconds)
        {
            if (Expired) return true;
            float step = deltaSeconds > 0f ? deltaSeconds : 0f; // NaN and negatives fail the comparison
            if (step > _maxStepSeconds) step = _maxStepSeconds;
            ElapsedSeconds += step;
            Expired = ElapsedSeconds >= _timeoutSeconds;
            return Expired;
        }
    }
}
