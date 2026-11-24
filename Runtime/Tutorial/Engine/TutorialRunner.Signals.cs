using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    // Signals. They are kept until the end of the next Tick, so a step entered during that Tick still sees a
    // signal sent in the same frame as the tap that completed the step before it (CountEarly only).
    internal sealed partial class TutorialRunner
    {
        // Enough for any real frame; beyond it the oldest frame's extra signals are simply not buffered.
        private const int MaxBufferedSignals = 16;

        private readonly List<TutorialBufferedSignal> _bufferedSignals = new(MaxBufferedSignals);

        public void Signal(string signalId, string key)
        {
            if (_state == TutorialRunnerState.Idle) return;
            bool matched = MatchSignal(signalId, key);
            if (_bufferedSignals.Count < MaxBufferedSignals)
                _bufferedSignals.Add(new TutorialBufferedSignal(signalId, key, matched));
        }

        private bool MatchSignal(string signalId, string key)
        {
            var step = CurrentStep;
            if (step == null || _session.IsHint || step.CompleteOn != TutorialCompleteOn.Signal) return false;
            if (step.CompleteId != signalId) return false;
            if (!string.IsNullOrEmpty(step.DataKey) && step.DataKey != key) return false;
            // "Shown at least once", not "on screen now": a step hidden by navigation still counts the action.
            if (!_stepWasShown && step.EarlyAction == TutorialEarlyAction.SnapshotAtStart) return false;
            _signalSeen = true;
            return true;
        }

        private void ApplyBufferedSignals()
        {
            for (int i = 0; i < _bufferedSignals.Count; i++)
            {
                var signal = _bufferedSignals[i];
                if (!signal.Matched && MatchSignal(signal.Id, signal.Key)) _bufferedSignals[i] = signal.AsMatched();
            }
        }
    }
}
