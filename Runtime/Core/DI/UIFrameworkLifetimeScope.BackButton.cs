using VContainer;
using VContainer.Unity;

namespace Sinkii09.UIFramework
{
    public partial class UIFrameworkLifetimeScope
    {
        // AsSelf is the point. RegisterEntryPoint maps only the implemented interfaces (IInitializable,
        // IDisposable), and BackButtonRouter does not implement IBackButtonRouter, so without it nothing
        // could resolve the router to Register a handler: back presses reached no one. Same registration,
        // so the dispatcher and every resolver share one instance.
        // Static so a test can build a container around it without a scope.
        internal static void RegisterBackButton(IContainerBuilder builder)
        {
            builder.Register<IBackButtonSource, NewInputSystemBackButtonSource>(Lifetime.Singleton);
            builder.RegisterEntryPoint<BackButtonRouter>().AsSelf();
        }
    }
}
