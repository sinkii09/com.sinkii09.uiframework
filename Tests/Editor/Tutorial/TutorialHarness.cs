using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // A TutorialService on fakes with a hand-driven clock. Reload() simulates killing and relaunching the app:
    // a new service on the same saved JSON.
    internal sealed class TutorialHarness : IDisposable
    {
        public const double Frame = 0.05;

        public readonly FakeTutorialClock Clock = new();
        public readonly FakeTargetProbe Probe = new();
        public readonly FakeNavigationProbe Navigation = new();
        public readonly MemoryTutorialProgressStore Store = new();
        public readonly RecordingTutorialAnalytics Analytics = new();
        public readonly List<string> Errors = new();
        public readonly TutorialTimings Timings = new();
        public readonly TutorialCatalog Catalog;
        public FakeTutorialPresenter Presenter = new();
        public ITutorialTextResolver Text;
        public TutorialService Service;

        private readonly List<Object> _created = new();

        public TutorialHarness()
        {
            Catalog = Create<TutorialCatalog>();
        }

        public TutorialRunner Runner => Service.Runner;
        public string CurrentStepId => Runner.CurrentStep?.Id;
        public bool ShowingStep(string stepId) => Runner.State == TutorialRunnerState.Showing && CurrentStepId == stepId;

        public TutorialDefinition AddTutorial(string id, string trigger, params TutorialStep[] steps)
        {
            var definition = Create<TutorialDefinition>();
            definition.Id = id;
            definition.TriggerSignal = trigger;
            definition.Steps = new List<TutorialStep>(steps);
            Catalog.Tutorials.Add(definition);
            return definition;
        }

        public HintDefinition AddHint(string lessonId, int maxShows, params TutorialStep[] rungs)
        {
            var hint = Create<HintDefinition>();
            hint.LessonId = lessonId;
            hint.MaxShows = maxShows;
            hint.Rungs = new List<TutorialStep>(rungs);
            Catalog.Hints.Add(hint);
            return hint;
        }

        public TutorialService Build()
        {
            Service = new TutorialService(Catalog, Store, Clock, Probe, Navigation, Presenter, Analytics, Text, Timings,
                                          Errors.Add);
            Service.Initialize();
            return Service;
        }

        public TutorialService Reload()
        {
            Presenter = new FakeTutorialPresenter();
            return Build();
        }

        public void Run(double seconds)
        {
            int frames = (int)Math.Ceiling(seconds / Frame);
            for (int i = 0; i < frames; i++) Step();
        }

        public void Step()
        {
            Clock.Now += Frame;
            Service.Tick();
        }

        // Runs until the step is on screen; fails the test after the timeout.
        public void RunUntilShowing(string stepId, double timeout = 20)
        {
            for (double t = 0; t < timeout; t += Frame)
            {
                if (ShowingStep(stepId)) return;
                Step();
            }
            throw new InvalidOperationException($"Step '{stepId}' never showed (at '{CurrentStepId}', {Runner.State}).");
        }

        // A tap past the debounce, then one frame for the runner to read it.
        public void TapTarget(bool onTarget = true)
        {
            Run(Timings.TapDebounceSeconds);
            Service.NotifyTap(onTarget);
            Step();
        }

        public T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        public void Dispose()
        {
            foreach (var asset in _created) Object.DestroyImmediate(asset);
        }
    }
}
