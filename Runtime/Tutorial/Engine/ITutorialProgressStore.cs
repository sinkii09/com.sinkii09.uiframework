namespace Sinkii09.UIFramework
{
    /// <summary>Where tutorial progress lives. The default keeps it per device in PlayerPrefs.</summary>
    /// <remarks>
    /// Calls are guarded: a Load that throws starts fresh, a Save that throws is logged and retried at the
    /// next commit. Load returns a new <see cref="TutorialProgress"/> when nothing is saved.
    /// </remarks>
    public interface ITutorialProgressStore
    {
        TutorialProgress Load();
        void Save(TutorialProgress progress);
    }
}
