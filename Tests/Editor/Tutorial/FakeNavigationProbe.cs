namespace Sinkii09.UIFramework.Tests.Editor
{
    internal sealed class FakeNavigationProbe : ITutorialNavigationProbe
    {
        public bool IsTransitioning { get; set; }
        public object CurrentScreen { get; set; } = "home";
    }
}
