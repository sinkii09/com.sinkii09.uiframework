namespace Sinkii09.UIFramework
{
    // The navigator as the engine sees it: busy while any of its navigation paths runs, and which screen is on top.
    internal sealed class UINavigatorTutorialProbe : ITutorialNavigationProbe
    {
        private readonly IUINavigator _navigator;

        public UINavigatorTutorialProbe(IUINavigator navigator) => _navigator = navigator;

        public bool IsTransitioning => _navigator != null && _navigator.IsTransitioning;
        public object CurrentScreen => _navigator?.Current;
    }
}
