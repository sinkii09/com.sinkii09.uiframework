using System;
using TMPro;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>Look of the tutorial overlay. Sizes are in the UIRoot canvas's reference pixels.</summary>
    /// <remarks>The package ships no hand, bubble or button art: games assign their own sprites.</remarks>
    [Serializable]
    public sealed class TutorialOverlayStyle
    {
        [Header("Dim and hole")]
        public Color DimColor = new(0f, 0f, 0f, 0.72f);
        [Min(0f)] public float HolePadding = 12f;
        [Min(0f)] public float CornerRadius = 16f;
        [Min(0.5f)] public float Feather = 6f;
        [Tooltip("Time for the hole to close in from the full screen to the target (unscaled).")]
        [Min(0f)] public float HoleLerpSeconds = 0.25f;

        [Header("Pulse ring")]
        public Color PulseColor = new(1f, 0.86f, 0.35f, 1f);
        [Min(0.5f)] public float PulseWidth = 4f;
        [Tooltip("How far the ring travels outward per pulse.")]
        [Min(0f)] public float PulseTravel = 14f;
        [Min(0.1f)] public float PulseSeconds = 1.2f;

        [Header("Bubble")]
        public Sprite BubbleSprite;
        public Color BubbleColor = Color.white;
        public Color TextColor = new(0.12f, 0.12f, 0.14f, 1f);
        [Tooltip("Empty = TMP's default font asset.")]
        public TMP_FontAsset Font;
        [Min(8f)] public float FontSize = 34f;
        [Min(100f)] public float BubbleMaxWidth = 640f;
        public Vector2 BubblePadding = new(28f, 20f);

        [Header("Ghost hand")]
        [Tooltip("Empty = no hand; the pulse ring is shown instead.")]
        public Sprite HandSprite;
        public Vector2 HandSize = new(120f, 120f);
        [Tooltip("Fingertip position inside the sprite (0..1); it lands on the target.")]
        public Vector2 HandTipPivot = new(0.3f, 0.9f);

        [Header("Skip button")]
        public Sprite SkipSprite;
        public Color SkipColor = new(1f, 1f, 1f, 0.9f);
        public string SkipText = "Skip";
        public Vector2 SkipSize = new(180f, 72f);
        [Tooltip("Gap between the safe-area edge and the skip button (or a Top bubble).")]
        [Min(0f)] public float EdgeMargin = 24f;
    }
}
