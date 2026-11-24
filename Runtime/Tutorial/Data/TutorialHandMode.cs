namespace Sinkii09.UIFramework
{
    /// <summary>The ghost hand animation of a step. Visual only: it never sends input.</summary>
    public enum TutorialHandMode
    {
        None = 0,
        /// <summary>Taps on the target.</summary>
        Tap = 1,
        /// <summary>Drags from the step target along <c>HandPath</c>; a swipe is a drag with one offset point.
        /// An empty path taps instead.</summary>
        Drag = 2,
    }
}
