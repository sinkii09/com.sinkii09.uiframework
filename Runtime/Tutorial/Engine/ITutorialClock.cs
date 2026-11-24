namespace Sinkii09.UIFramework
{
    // Unscaled seconds: timeScale 0 (a paused game) must not freeze target timeouts or the watchdog.
    internal interface ITutorialClock
    {
        double Now { get; }
    }
}
