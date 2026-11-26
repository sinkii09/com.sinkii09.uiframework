using System;
using System.Collections;
using System.Collections.Generic;
using R3;
using UnityEngine;

namespace Sinkii09.UIFramework.Tests
{
    // A TutorialModule on the phase 2 rig: real layers and overlay, a hand-driven Back source, counting store and
    // suspender. One blocking tap tutorial "module.first" triggered by "go" on the anchor TargetId.
    // The real ReducedMotion key is saved at construction and restored on Destroy: tests must not wipe the
    // developer's own Editor setting.
    internal sealed class TutorialModuleTestFixture
    {
        internal const string TargetId = "module.play";
        internal const string ReducedMotionKey = TutorialPreferences.DefaultKey;

        internal sealed class ManualBackSource : IBackButtonSource
        {
            public readonly Subject<Unit> Back = new();
            public Observable<Unit> OnBack => Back;
        }

        internal sealed class RecordingStore : ITutorialProgressStore
        {
            public int Saves;
            public TutorialProgress Load() => new();
            public void Save(TutorialProgress progress) => Saves++;
        }

        internal sealed class CountingSuspender : INotificationSuspender
        {
            public int Active;

            public IDisposable Suspend(string reason)
            {
                Active++;
                return Disposable.Create(() => Active--);
            }
        }

        private readonly List<UnityEngine.Object> _assets = new();
        private readonly bool _hadReducedMotion;
        private readonly int _savedReducedMotion;

        internal TutorialModuleTestFixture()
        {
            _hadReducedMotion = PlayerPrefs.HasKey(ReducedMotionKey);
            _savedReducedMotion = PlayerPrefs.GetInt(ReducedMotionKey, 0);
            PlayerPrefs.DeleteKey(ReducedMotionKey);

            Rig = new TutorialOverlayTestRig(buildOverlay: false);
            Signals = Rig.Own(new GameObject("TestSignals")).AddComponent<AppLifecycleSignals>();
            Router = new BackButtonRouter(Back);
            Router.Initialize();

            var catalog = Asset(ScriptableObject.CreateInstance<TutorialCatalog>());
            var definition = Asset(ScriptableObject.CreateInstance<TutorialDefinition>());
            definition.Id = "module.first";
            definition.TriggerSignal = "go";
            definition.Steps = new List<TutorialStep>
            {
                new() { Id = "tap", TargetId = TargetId, Dim = true, Blocking = true, IsSafeResume = true,
                        CompleteOn = TutorialCompleteOn.Tap, Bubble = new TutorialBubble() },
            };
            catalog.Tutorials.Add(definition);

            var tutorial = Asset(ScriptableObject.CreateInstance<TutorialConfig>());
            tutorial.Catalog = catalog;
            tutorial.CutoutMaterial = Rig.NewMaterial();
            tutorial.StartGapSeconds = 0f;
            Config = Asset(ScriptableObject.CreateInstance<UIFrameworkConfig>());
            Config.Tutorial = tutorial;
        }

        internal TutorialOverlayTestRig Rig { get; }
        internal AppLifecycleSignals Signals { get; }
        internal ManualBackSource Back { get; } = new();
        internal BackButtonRouter Router { get; }
        internal RecordingStore Store { get; } = new();
        internal CountingSuspender Suspender { get; } = new();
        internal UIFrameworkConfig Config { get; }
        internal TutorialModule Module { get; private set; }

        // initialize false: the module is used before its entry point runs (a game signalling from its own Initialize).
        internal TutorialModule NewModule(UIRootLayerRefs layers = null, bool initialize = true)
        {
            layers ??= new UIRootLayerRefs { Screen = Rig.Screen100, Notification = Rig.Notification275 };
            Module = new TutorialModule(Config, layers, Signals, null, Suspender, Router,
                                        new PassThroughTutorialTextResolver(), new NullTutorialAnalytics(), Store);
            if (initialize) Module.Initialize();
            return Module;
        }

        internal IEnumerator TickUntil(Func<bool> done, int maxFrames = 30)
        {
            for (int i = 0; i < maxFrames && !done(); i++)
            {
                Module.Tick();
                yield return null;
            }
        }

        internal IEnumerator StartBlockingStep()
        {
            Rig.AddButton(Rig.Screen100, TargetId, TutorialOverlayTestRig.CentredRect(new Vector2(200, 100)));
            yield return null;
            Module.Signal("go");
            yield return TickUntil(() => Module.Hooks != null && Module.Hooks.IsBackRegistered);
        }

        internal void Destroy()
        {
            Module?.Dispose();
            Router.Dispose();
            Rig.DestroyAll();
            for (int i = 0; i < _assets.Count; i++) UnityEngine.Object.DestroyImmediate(_assets[i]);
            _assets.Clear();

            if (_hadReducedMotion) PlayerPrefs.SetInt(ReducedMotionKey, _savedReducedMotion);
            else PlayerPrefs.DeleteKey(ReducedMotionKey);
            // The test already flushed its own value to disk.
            PlayerPrefs.Save();
        }

        private T Asset<T>(T asset) where T : UnityEngine.Object
        {
            _assets.Add(asset);
            return asset;
        }
    }
}
