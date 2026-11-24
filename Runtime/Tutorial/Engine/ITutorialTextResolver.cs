namespace Sinkii09.UIFramework
{
    /// <summary>Turns a bubble's text field into what is shown, e.g. a localization lookup.</summary>
    /// <remarks>Guarded: an exception is logged and the raw text is shown instead.</remarks>
    public interface ITutorialTextResolver
    {
        string Resolve(string textOrKey);
    }
}
