namespace Sinkii09.UIFramework.Tests.Editor
{
    internal sealed class FakeTutorialClock : ITutorialClock
    {
        public double Now { get; set; } = 100;
    }
}
