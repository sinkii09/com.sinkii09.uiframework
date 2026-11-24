namespace Sinkii09.UIFramework
{
    // The default resolver: the bubble text is already the shown text.
    internal sealed class PassThroughTutorialTextResolver : ITutorialTextResolver
    {
        public string Resolve(string textOrKey) => textOrKey;
    }
}
