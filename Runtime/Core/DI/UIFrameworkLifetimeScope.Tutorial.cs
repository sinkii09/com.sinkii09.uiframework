using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Sinkii09.UIFramework
{
    public partial class UIFrameworkLifetimeScope
    {
        // ITutorialService is ALWAYS registered, for the same reason as IAudioService: VContainer ignores C#
        // default parameter values, so a consumer taking it would fail the container build without tutorials.
        //
        // Exists guards (includeInterfaceTypes, see Known Gotchas) let a game substitute the whole service, its
        // analytics, its text resolver (localization) or its progress store by registering BEFORE base.Configure.
        // For the three ports, one registered AFTER also wins (last-wins over a plain instance). The whole service
        // must come BEFORE: registered after, TutorialModule is still an entry point that builds its overlay, ticks
        // and takes Back next to the game's own service.
        //
        // Must run after RegisterPersistence (AppLifecycleSignals) and after the back router and notification
        // registrations in Configure. Static so a test can build a container around it without a scope.
        internal static void RegisterTutorial(IContainerBuilder builder, UIFrameworkConfig config)
        {
            if (builder.Exists(typeof(ITutorialService), includeInterfaceTypes: true)) return;

            var tutorial = config.Tutorial;
            if (tutorial == null || tutorial.Catalog == null)
            {
                if (tutorial != null)
                    Debug.LogWarning("[Tutorial] TutorialConfig has no Catalog assigned; tutorials are off.", tutorial);
                builder.RegisterInstance<ITutorialService>(new NullTutorialService());
                return;
            }

            if (!builder.Exists(typeof(ITutorialTextResolver), includeInterfaceTypes: true))
                builder.RegisterInstance<ITutorialTextResolver>(new PassThroughTutorialTextResolver());
            if (!builder.Exists(typeof(ITutorialAnalytics), includeInterfaceTypes: true))
                builder.RegisterInstance<ITutorialAnalytics>(new NullTutorialAnalytics());
            if (!builder.Exists(typeof(ITutorialProgressStore), includeInterfaceTypes: true))
                builder.RegisterInstance<ITutorialProgressStore>(new PlayerPrefsTutorialProgressStore());

            // AsSelf: the debug window and tests reach the engine through the concrete module.
            builder.RegisterEntryPoint<TutorialModule>(Lifetime.Singleton).AsSelf();
        }
    }
}
