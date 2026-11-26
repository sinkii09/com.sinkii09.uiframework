using R3;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sinkii09.UIFramework
{
    // Building the overlay and engine, and hooking them to the app lifecycle.
    public sealed partial class TutorialModule
    {
        private void EnsureBuilt()
        {
            // Never after Dispose: a game OnDestroy that calls Signal must not rebuild an overlay nobody destroys.
            if (_built || _disposed) return;
            _built = true;

            var overlay = CreateOverlay();
            if (overlay == null) return;

            var clock = new UnscaledTutorialClock();
            _overlay = overlay;
            _hooks = new TutorialPresenterHooks(overlay, overlay.SetSkipText, _suspender, _router, _text,
                                                _config.Style != null ? _config.Style.SkipText : null, clock,
                                                _maxSuspendSeconds, SkipFromBack, LogError);
            _engine = new TutorialService(_config.Catalog, _store, clock, _registry, new UINavigatorTutorialProbe(_navigator),
                                          _hooks, _analytics, _text, _config.ToTimings(), LogError);
            overlay.Bind(_engine.NotifyTap, _engine.SkipActive);
            overlay.ReducedMotion = Preferences.ReducedMotion;
            SubscribeLifecycle();
            _engine.Initialize();
        }

        private TutorialOverlayRoot CreateOverlay()
        {
            // `!= null`, never `?.`: an unassigned serialized Unity reference is a fake null that `?.` walks into.
            var screen = _layers != null ? _layers.Screen : null;
            if (screen == null)
            {
                LogError("[Tutorial] UIRootLayerRefs.Screen is not assigned; tutorials are off.");
                return null;
            }

            var layerCanvas = screen.GetComponentInParent<Canvas>(true);
            if (layerCanvas == null)
            {
                LogError("[Tutorial] The Screen layer has no parent Canvas; tutorials are off.");
                return null;
            }

            var uiRoot = layerCanvas.rootCanvas;
            // The parent of the layers is the safe-area panel only on installer-built (or restructured) roots; on an
            // older root it is the canvas itself, and the overlay then falls back to Screen.safeArea.
            var safeArea = screen.parent != null && screen.parent != uiRoot.transform ? screen.parent as RectTransform : null;

            Canvas sortingReference = null;
            if (_layers.Notification != null) sortingReference = _layers.Notification.GetComponent<Canvas>();

            _registry = new TutorialTargetRegistry();
            // Create logs its own error (non-Overlay UIRoot) and returns null.
            return TutorialOverlayRoot.Create(uiRoot, safeArea, sortingReference, _config.CutoutMaterial, _config.Style,
                                              _registry);
        }

        // Pause (mobile), hidden (web: must finish before returning) and quit all flush progress. Focus is left
        // out on purpose: the Android keyboard raises focus(false) (see AppLifecycleSignals).
        private void SubscribeLifecycle()
        {
            if (_signals == null) return;
            _lifecycle = Disposable.Combine(
                _signals.OnPauseAsObservable.Where(paused => paused).Subscribe(_ => Commit()),
                _signals.OnHiddenAsObservable.Subscribe(_ => Commit()),
                _signals.OnQuitAsObservable.Subscribe(_ => Commit()));
        }

        private void Commit() => _engine?.CommitProgress();

        private void SkipFromBack() => _engine?.SkipActive();

        private void DestroyOverlay()
        {
            var overlay = _overlay;
            _overlay = null;
            if (overlay == null) return;
            // Destroy is deferred to the end of the frame; deactivating now stops its taps and Skip reaching anything.
            overlay.gameObject.SetActive(false);
            if (Application.isPlaying) Object.Destroy(overlay.gameObject);
            else Object.DestroyImmediate(overlay.gameObject);
        }

        private static void LogError(string message) => Debug.LogError(message);
    }
}
