using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sinkii09.UIFramework
{
    /// <summary>Marks a UI element or a world object that tutorial steps can point at.</summary>
    /// <remarks>
    /// UI anchors sit on a RectTransform; world anchors use their Renderer, Collider2D or Collider bounds.
    /// Several anchors may share an id (list rows); <see cref="DataKey"/> tells them apart.
    /// </remarks>
    [DisallowMultipleComponent]
    [AddComponentMenu("UIFramework/Tutorial/Tutorial Anchor")]
    public sealed class TutorialAnchor : MonoBehaviour
    {
        [SerializeField, Tooltip("Matches TutorialStep.TargetId.")]
        private string _id;
        [SerializeField, Tooltip("Optional: tells apart anchors that share an id (e.g. a list row's data id).")]
        private string _dataKey;
        [SerializeField, Tooltip("World objects only. Empty = Camera.main.")]
        private Camera _worldCamera;

        // Shared scratch list: anchors enable on the main thread only.
        private static readonly List<Graphic> GraphicBuffer = new();

        public string Id => _id;

        /// <summary>Recycled list rows set this when they bind new data.</summary>
        public string DataKey
        {
            get => _dataKey;
            set => _dataKey = value;
        }

        internal int EnabledFrame { get; private set; } = int.MaxValue;
        // Null for world anchors.
        internal RectTransform Rect { get; private set; }
        internal bool IsWorld => Rect == null;
        // First raycast-target graphic of the subtree, cached at enable (GetComponentsInChildren allocates).
        // Children added later are not seen until the anchor is enabled again.
        internal Graphic RaycastGraphic { get; private set; }
        internal Selectable Selectable { get; private set; }
        internal Renderer WorldRenderer { get; private set; }
        internal Collider2D WorldCollider2D { get; private set; }
        internal Collider WorldCollider { get; private set; }
        internal Camera WorldCamera => _worldCamera != null ? _worldCamera : Camera.main;

        /// <summary>For anchors added from code.</summary>
        /// <param name="worldCamera">World objects only; null = Camera.main.</param>
        public void Configure(string id, string dataKey = null, Camera worldCamera = null)
        {
            _id = id;
            _dataKey = dataKey;
            _worldCamera = worldCamera;
        }

        private void OnEnable()
        {
            Rect = transform as RectTransform;
            Selectable = GetComponent<Selectable>();
            RaycastGraphic = FindRaycastGraphic();
            if (IsWorld)
            {
                WorldRenderer = GetComponent<Renderer>();
                WorldCollider2D = GetComponent<Collider2D>();
                WorldCollider = GetComponent<Collider>();
            }

            // Valid from the next frame: layout and canvas positions are not final on the enabling frame.
            EnabledFrame = Time.frameCount;
            TutorialAnchorSet.Add(this);
        }

        private void OnDisable()
        {
            TutorialAnchorSet.Remove(this);
            EnabledFrame = int.MaxValue;
        }

        private Graphic FindRaycastGraphic()
        {
            if (Rect == null) return null;
            GraphicBuffer.Clear();
            GetComponentsInChildren(false, GraphicBuffer);
            Graphic found = null;
            for (int i = 0; i < GraphicBuffer.Count; i++)
            {
                if (!GraphicBuffer[i].raycastTarget) continue;
                found = GraphicBuffer[i];
                break;
            }

            GraphicBuffer.Clear();
            return found;
        }
    }
}
