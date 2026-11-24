using UnityEngine;

namespace Sinkii09.UIFramework
{
    // Real time since startup: a paused game (timeScale 0) must not freeze tutorial timeouts.
    internal sealed class UnscaledTutorialClock : ITutorialClock
    {
        public double Now => Time.unscaledTimeAsDouble;
    }
}
