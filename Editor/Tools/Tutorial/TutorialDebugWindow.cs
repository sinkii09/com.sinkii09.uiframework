using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VContainer;

namespace Sinkii09.UIFramework.Editor
{
    // Play mode only: what the tutorial engine is doing, plus the switches a designer needs to test a tutorial
    // without replaying the game up to it. Reaches the live module through the UIRoot's container.
    internal sealed class TutorialDebugWindow : EditorWindow
    {
        private const string ForceStartTooltip =
            "Ends the running tutorial and starts this one at the nearest safe step at or before the index, " +
            "waiting for its target. Real side effects: an OnStart tutorial is marked completed, an OnEnd one saves " +
            "its resume point, and an interrupted tutorial loses its in-memory resume. A tutorial whose AllowedContexts " +
            "exclude the current context waits in the queue until the context allows it.";

        private readonly List<string> _tutorialIds = new();
        private int _selected;
        private int _stepIndex;
        private string _missingId = string.Empty;
        private double _nextRepaint;

        [MenuItem("Tools/UIFramework/Tutorial/Debug Window")]
        private static void Open() => GetWindow<TutorialDebugWindow>("Tutorial Debug");

        private void Update()
        {
            // 4 repaints a second while playing: enough to follow a step, cheap enough to leave open.
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _nextRepaint) return;
            _nextRepaint = EditorApplication.timeSinceStartup + 0.25;
            Repaint();
        }

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter play mode to inspect tutorials.", MessageType.Info);
                return;
            }

            var module = FindModule();
            if (module == null)
            {
                EditorGUILayout.HelpBox("No TutorialModule: assign UIFrameworkConfig.Tutorial (with a Catalog), or the " +
                                        "game substituted its own ITutorialService.", MessageType.Warning);
                return;
            }

            var engine = module.Engine;
            if (engine == null)
            {
                EditorGUILayout.HelpBox("The module is inert (overlay could not be built; see the Console).",
                                        MessageType.Warning);
                return;
            }

            DrawState(module, engine);
            EditorGUILayout.Space();
            DrawActions(module, engine);
            EditorGUILayout.Space();
            DrawSimulatedMissing(module.Registry);
        }

        private static TutorialModule FindModule()
        {
            var scope = FindAnyObjectByType<UIFrameworkLifetimeScope>();
            if (scope == null || scope.Container == null) return null;
            return scope.Container.TryResolve<TutorialModule>(out var module) ? module : null;
        }

        private static void DrawState(TutorialModule module, TutorialService engine)
        {
            var runner = engine.Runner;
            EditorGUILayout.LabelField("State", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Enabled", module.Enabled.ToString());
            EditorGUILayout.LabelField("Context", module.Context ?? "(none)");
            EditorGUILayout.LabelField("Runner", runner.State.ToString());
            EditorGUILayout.LabelField("Running", runner.Session == null ? "(idle)"
                                           : (runner.Session.IsHint ? "hint " : "tutorial ") + runner.Session.Id);
            EditorGUILayout.LabelField("Step", runner.CurrentStep?.Id ?? "-");
            EditorGUILayout.LabelField("Blocking / skip shown", $"{runner.IsBlocking} / {runner.IsSkipVisible}");
            EditorGUILayout.LabelField("Queued", engine.QueuedCount.ToString());
            if (engine.QueuedCount > 0 && runner.IsIdle)
                EditorGUILayout.HelpBox("Queued but idle: waiting for the navigator, the start gap, a resume target, " +
                                        "or a context its AllowedContexts accept.", MessageType.None);
            EditorGUILayout.LabelField("Completed", string.Join(", ", engine.Progress.Completed));
        }

        private void DrawActions(TutorialModule module, TutorialService engine)
        {
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

            _tutorialIds.Clear();
            var tutorials = module.Config.Catalog.Tutorials;
            for (int i = 0; i < tutorials.Count; i++)
                if (tutorials[i] != null && !string.IsNullOrEmpty(tutorials[i].Id)) _tutorialIds.Add(tutorials[i].Id);

            if (_tutorialIds.Count > 0)
            {
                _selected = Mathf.Clamp(_selected, 0, _tutorialIds.Count - 1);
                _selected = EditorGUILayout.Popup("Tutorial", _selected, _tutorialIds.ToArray());
                _stepIndex = Mathf.Max(0, EditorGUILayout.IntField("Step index", _stepIndex));
                if (GUILayout.Button(new GUIContent("Force start", ForceStartTooltip)))
                    engine.DebugStart(_tutorialIds[_selected], _stepIndex);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Skip active")) module.SkipActive();
                if (GUILayout.Button(new GUIContent("Reset progress", "Forgets all tutorial progress on this device.")))
                    module.ResetProgress();
            }

            module.Enabled = EditorGUILayout.Toggle("Enabled", module.Enabled);
            module.ReducedMotion = EditorGUILayout.Toggle("Reduced motion", module.ReducedMotion);
        }

        private void DrawSimulatedMissing(TutorialTargetRegistry registry)
        {
            EditorGUILayout.LabelField(new GUIContent("Simulate missing targets",
                "Anchor ids listed here read as missing, to try fallbacks and timeouts."), EditorStyles.boldLabel);

            string remove = null;
            foreach (var id in registry.SimulatedMissing)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(id);
                    if (GUILayout.Button("x", GUILayout.Width(24))) remove = id;
                }
            }
            if (remove != null) registry.SimulatedMissing.Remove(remove);

            using (new EditorGUILayout.HorizontalScope())
            {
                _missingId = EditorGUILayout.TextField(_missingId);
                if (GUILayout.Button("Add", GUILayout.Width(48)) && !string.IsNullOrEmpty(_missingId))
                {
                    registry.SimulatedMissing.Add(_missingId);
                    _missingId = string.Empty;
                }
            }
        }
    }
}
