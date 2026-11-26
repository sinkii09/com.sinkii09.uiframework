using System;
using VContainer;
using VContainer.Unity;

namespace Sinkii09.UIFramework
{
    /// <summary>The built-in <see cref="ITutorialService"/>: the engine, its overlay and their framework wiring.</summary>
    /// <remarks>
    /// Registered as an entry point when <see cref="UIFrameworkConfig.Tutorial"/> has a catalog. Built on first use
    /// (Initialize or any call, whichever comes first), because entry points initialize in no fixed order and a game
    /// may signal from its own Initialize. When the overlay cannot be built (no Screen layer, UIRoot not Screen
    /// Space - Overlay) every call goes to an inert service and one error is logged. Wiring in TutorialModule.Wiring.cs.
    /// </remarks>
    public sealed partial class TutorialModule : ITutorialService, IInitializable, ITickable, IDisposable
    {
        private readonly TutorialConfig _config;
        private readonly UIRootLayerRefs _layers;
        private readonly AppLifecycleSignals _signals;
        private readonly IUINavigator _navigator;
        private readonly INotificationSuspender _suspender;
        private readonly BackButtonRouter _router;
        private readonly ITutorialTextResolver _text;
        private readonly ITutorialAnalytics _analytics;
        private readonly ITutorialProgressStore _store;
        private readonly float _maxSuspendSeconds;
        private readonly NullTutorialService _inert = new();

        private TutorialPreferences _preferences;
        private TutorialService _engine;
        private TutorialOverlayRoot _overlay;
        private TutorialPresenterHooks _hooks;
        private TutorialTargetRegistry _registry;
        private IDisposable _lifecycle;
        private bool _built;
        private bool _disposed;

        [Inject]
        public TutorialModule(UIFrameworkConfig config, UIRootLayerRefs layers, AppLifecycleSignals signals,
                              IUINavigator navigator, INotificationSuspender suspender, BackButtonRouter router,
                              ITutorialTextResolver text, ITutorialAnalytics analytics, ITutorialProgressStore store)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            _config = config.Tutorial != null && config.Tutorial.Catalog != null
                ? config.Tutorial
                : throw new ArgumentException("UIFrameworkConfig.Tutorial (with a Catalog) is not assigned.", nameof(config));
            _maxSuspendSeconds = config.NotificationMaxSuspendSeconds;
            _layers = layers;
            _signals = signals;
            _navigator = navigator;
            _suspender = suspender;
            _router = router;
            _text = text;
            _analytics = analytics;
            _store = store;
        }

        internal TutorialService Engine => _engine;
        internal TutorialOverlayRoot Overlay => _overlay;
        internal TutorialPresenterHooks Hooks => _hooks;
        internal TutorialTargetRegistry Registry => _registry;
        internal TutorialConfig Config => _config;

        // The engine once built, the inert service before a failed build and after Dispose.
        private ITutorialService Service
        {
            get
            {
                EnsureBuilt();
                return _engine != null ? _engine : _inert;
            }
        }

        private TutorialPreferences Preferences => _preferences ??= new TutorialPreferences();

        public bool Enabled
        {
            get => Service.Enabled;
            set => Service.Enabled = value;
        }

        public string Context => Service.Context;
        public string ActiveTutorialId => Service.ActiveTutorialId;
        public bool IsShowingHint => Service.IsShowingHint;

        // Owned here, not by the engine: it persists, and it applies even when the overlay could not be built.
        public bool ReducedMotion
        {
            get => Preferences.ReducedMotion;
            set
            {
                Preferences.ReducedMotion = value;
                if (_overlay != null) _overlay.ReducedMotion = value;
            }
        }

        public void SetContext(string context) => Service.SetContext(context);
        public void Signal(string signalId, string key = null) => Service.Signal(signalId, key);
        public void RegisterPredicate(string predicateId, Func<bool> predicate) => Service.RegisterPredicate(predicateId, predicate);
        public void UnregisterPredicate(string predicateId) => Service.UnregisterPredicate(predicateId);
        public bool IsCompleted(string tutorialId) => Service.IsCompleted(tutorialId);
        public bool RequestHint(string lessonId) => Service.RequestHint(lessonId);
        public void SkipActive() => Service.SkipActive();
        public void ResetProgress() => Service.ResetProgress();

        public void Initialize() => EnsureBuilt();

        public void Tick()
        {
            EnsureBuilt();
            if (_engine == null) return;
            _engine.Tick();
            _hooks.Tick();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _lifecycle?.Dispose();
            _lifecycle = null;
            _hooks?.Release();
            // Scope teardown (quit, or a test) is the last chance to flush what is in memory.
            _engine?.CommitProgress();
            _engine = null;
            DestroyOverlay();
        }
    }
}
