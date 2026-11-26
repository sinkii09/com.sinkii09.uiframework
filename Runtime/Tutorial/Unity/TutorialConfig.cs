using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>Turns the tutorial module on: assign it to <see cref="UIFrameworkConfig.Tutorial"/>.</summary>
    [CreateAssetMenu(menuName = "UIFramework/Tutorial/Tutorial Config", fileName = "TutorialConfig")]
    public sealed class TutorialConfig : ScriptableObject
    {
        // Same logical path for a file: pin and a git UPM install.
        internal const string DefaultMaterialPath =
            "Packages/com.sinkii09.uiframework/Runtime/Tutorial/Shaders/TutorialCutout.mat";

        [Tooltip("Every tutorial and hint of the game. Empty: the module stays off (NullTutorialService).")]
        public TutorialCatalog Catalog;

        [Tooltip("The package's TutorialCutout material (assigned on create). Referenced here, not found by name, " +
                 "so builds keep the shader. Missing: no dim, and steps never block input.")]
        public Material CutoutMaterial;

        public TutorialOverlayStyle Style = new();

        [Header("Timings (unscaled seconds)")]
        [Tooltip("Time a step may look for its target before it counts as missing; also when the skip button appears.")]
        [Min(0.5f)] public float WatchdogSeconds = 8f;
        [Tooltip("Quiet time after a tutorial or hint ends before the next tutorial may start.")]
        [Min(0f)] public float StartGapSeconds = 1f;
        [Tooltip("Pause between two steps, so a double tap cannot complete the next step.")]
        [Min(0f)] public float StepGapSeconds = 0.3f;
        [Tooltip("Taps this soon after a step appears are ignored.")]
        [Min(0f)] public float TapDebounceSeconds = 0.3f;
        [Tooltip("A hint ends after this long even if nobody taps.")]
        [Min(0.5f)] public float HintSeconds = 6f;

        internal TutorialTimings ToTimings() => new()
        {
            WatchdogSeconds = WatchdogSeconds,
            StartGapSeconds = StartGapSeconds,
            StepGapSeconds = StepGapSeconds,
            TapDebounceSeconds = TapDebounceSeconds,
            HintSeconds = HintSeconds,
        };

#if UNITY_EDITOR
        private void Reset()
        {
            if (CutoutMaterial == null)
                CutoutMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(DefaultMaterialPath);
        }
#endif
    }
}
