namespace Sinkii09.UIFramework
{
    // Whether a target can be pointed at right now: active, non-zero size, on screen, interactable, and its
    // canvas raycaster enabled (the navigator disables layers under a popup, which would leave a dead hole).
    internal interface ITutorialTargetProbe
    {
        bool IsValid(string targetId, string dataKey);
    }
}
