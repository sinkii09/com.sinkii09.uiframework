using UnityEngine;

namespace Sinkii09.UIFramework
{
    // Screen-pixel rects of anchors. Screen space, not canvas space, so a target under any canvas (overlay,
    // camera, world) or in the world compares directly with the tutorial overlay (same idea as TooltipPositioner).
    internal static class TutorialScreenRects
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        public static bool TryGet(TutorialAnchor anchor, out Rect rect)
            => anchor.IsWorld ? TryGetWorld(anchor, out rect) : TryGetUi(anchor.Rect, out rect);

        public static bool TryGetUi(RectTransform rt, out Rect rect)
        {
            rect = default;
            var canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null) return false;

            // ScreenSpaceOverlay must pass a null camera; the other modes their own. Read from the root canvas:
            // render mode and camera are root-canvas settings.
            var root = canvas.rootCanvas;
            Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            rt.GetWorldCorners(Corners);
            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, Corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        private static bool TryGetWorld(TutorialAnchor anchor, out Rect rect)
        {
            rect = default;
            Bounds bounds;
            if (anchor.WorldRenderer != null) bounds = anchor.WorldRenderer.bounds;
            else if (anchor.WorldCollider2D != null) bounds = anchor.WorldCollider2D.bounds;
            else if (anchor.WorldCollider != null) bounds = anchor.WorldCollider.bounds;
            else return false;

            var cam = anchor.WorldCamera;
            if (cam == null) return false;

            Vector3 c = bounds.center;
            Vector3 e = bounds.extents;
            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    c.x + ((i & 1) == 0 ? -e.x : e.x),
                    c.y + ((i & 2) == 0 ? -e.y : e.y),
                    c.z + ((i & 4) == 0 ? -e.z : e.z));
                Vector3 p = cam.WorldToScreenPoint(corner);
                // Behind the camera: the projection flips, so the rect would be nonsense.
                if (p.z <= 0f) return false;
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }
    }
}
