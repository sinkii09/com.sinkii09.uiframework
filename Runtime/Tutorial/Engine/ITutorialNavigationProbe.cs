namespace Sinkii09.UIFramework
{
    // The navigator as the engine needs it. CurrentScreen is compared by reference only.
    internal interface ITutorialNavigationProbe
    {
        bool IsTransitioning { get; }
        object CurrentScreen { get; }
    }
}
