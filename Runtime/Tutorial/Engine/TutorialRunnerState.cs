namespace Sinkii09.UIFramework
{
    internal enum TutorialRunnerState
    {
        Idle = 0,
        // Waiting for the navigator to settle and the gap between steps to pass. Nothing on screen.
        WaitingToShow = 1,
        // Looking for the target (then its fallback). Nothing on screen, so nothing blocks the player.
        WaitingForTarget = 2,
        // On screen, waiting for the step's completion.
        Showing = 3,
    }
}
