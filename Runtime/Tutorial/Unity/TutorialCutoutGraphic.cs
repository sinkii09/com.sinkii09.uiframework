using UnityEngine;
using UnityEngine.UI;

namespace Sinkii09.UIFramework
{
    // The full-screen dim with a rounded hole, plus the pulse ring around it (UIFramework/UI/Tutorial Cutout).
    // Two rects in this graphic's local space: the VISUAL hole (padded, animated) goes to the shader, the HIT
    // rect (the exact target) decides raycasts. Per-step values travel in UV1/UV2, so steps never touch the
    // material; vertex colour alpha stays 1 because CanvasRenderer culls a mesh whose vertex alpha is 0,
    // which would hide a ring-only pulse and stop raycasts (a culled graphic is skipped).
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TutorialCutoutGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        private Rect _hole;
        private float _dimAlpha;
        private float _ringAlpha;
        private float _ringOffset;
        private Rect _hit;
        private bool _hasHit;
        private bool _blocking;

        internal bool Blocking => _blocking;
        internal bool HasHit => _hasHit;
        internal Rect HitRect => _hit;
        internal Rect VisualHole => _hole;
        internal float DimAlpha => _dimAlpha;
        internal float RingAlpha => _ringAlpha;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            canvasRenderer.cullTransparentMesh = false;
        }

        // Blocking: only the hit rect lets taps through. Off: the dim never receives a raycast.
        internal void SetBlocking(bool blocking)
        {
            _blocking = blocking;
            raycastTarget = blocking;
        }

        internal void SetHit(bool hasHit, Rect hit)
        {
            _hasHit = hasHit;
            _hit = hasHit ? hit : default;
        }

        // hole: zero size = no hole (a centred message dims everything).
        internal void SetVisual(Rect hole, float dimAlpha, float ringAlpha, float ringOffset)
        {
            if (hole == _hole && Mathf.Approximately(dimAlpha, _dimAlpha) && Mathf.Approximately(ringAlpha, _ringAlpha)
                && Mathf.Approximately(ringOffset, _ringOffset))
                return;

            _hole = hole;
            _dimAlpha = dimAlpha;
            _ringAlpha = ringAlpha;
            _ringOffset = ringOffset;
            SetVerticesDirty();
        }

        internal bool ContainsInHit(Vector2 screenPoint)
        {
            if (!_hasHit) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, null, out var local)
                   && _hit.Contains(local);
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!_blocking || !_hasHit) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var local))
                return false;
            return !_hit.Contains(local);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            var white = new Color32(255, 255, 255, 255);
            var hole = new Vector4(_hole.center.x, _hole.center.y, _hole.width * 0.5f, _hole.height * 0.5f);
            var extra = new Vector4(_dimAlpha, _ringAlpha, _ringOffset, 0f);

            AddCorner(vh, new Vector2(r.xMin, r.yMin), white, hole, extra);
            AddCorner(vh, new Vector2(r.xMin, r.yMax), white, hole, extra);
            AddCorner(vh, new Vector2(r.xMax, r.yMax), white, hole, extra);
            AddCorner(vh, new Vector2(r.xMax, r.yMin), white, hole, extra);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        // UV0 carries the local position: canvas batching moves vertices into canvas space, so the shader
        // cannot rely on POSITION being in this graphic's space.
        private static void AddCorner(VertexHelper vh, Vector2 p, Color32 c, Vector4 hole, Vector4 extra)
            => vh.AddVert(new Vector3(p.x, p.y), c, new Vector4(p.x, p.y, 0f, 0f), hole, extra, Vector4.zero,
                          Vector3.back, new Vector4(1f, 0f, 0f, -1f));
    }
}
