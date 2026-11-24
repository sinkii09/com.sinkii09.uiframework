using UnityEngine;

namespace Sinkii09.UIFramework
{
    // Per-frame placement: safe panel, target proxy, hand points, skip corner. All rects are in the overlay
    // root's local space (reference pixels, origin at the centre), which is also the cutout graphic's space.
    internal sealed partial class TutorialOverlayRoot
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        private Rect ScreenToLocal(Rect screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen.min, null, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen.max, null, out var max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // The bubble is placed against the hole plus its ring, so it never covers the pulse.
        private void SetProxy(Rect target)
        {
            Rect around = Grow(target, _style.HolePadding + _style.PulseTravel + _style.PulseWidth);
            _targetProxy.anchoredPosition = around.center;
            _targetProxy.sizeDelta = around.size;
        }

        private void PlaceHand(bool found)
        {
            if (!_hand.IsPlaying) return;
            int count = found ? CollectHandPoints() : 0;
            _hand.Place(_handPoints, count);
        }

        // Point 0 is the step target; a drag adds HandPath (empty TargetId = the step target, plus Offset).
        // Returns 0 when a path target is missing this frame: half a path would point at the wrong place.
        private int CollectHandPoints()
        {
            var path = _hand.Mode == TutorialHandMode.Drag ? _current.Step.HandPath : null;
            int needed = 1 + (path?.Count ?? 0);
            if (_handPoints.Length < needed) _handPoints = new Vector2[needed];

            _handPoints[0] = _lastTarget.center;
            if (path == null) return 1;

            for (int i = 0; i < path.Count; i++)
            {
                var point = path[i];
                Rect basis = _lastTarget;
                if (point != null && !string.IsNullOrEmpty(point.TargetId))
                {
                    if (!_registry.TryResolvePlaced(point.TargetId, out var screen)) return 0;
                    basis = ScreenToLocal(screen);
                }

                _handPoints[i + 1] = basis.center + (point != null ? point.Offset : Vector2.zero);
            }

            return needed;
        }

        // Corners tried in order: top-right, bottom-left, top-left, bottom-right.
        private static readonly Vector2[] SkipCorners = { new(1f, 1f), new(0f, 0f), new(0f, 1f), new(1f, 0f) };

        // The first safe-panel corner clear of the hole, so a tap on the target can never land on Skip. A target
        // covering all four hides Skip for that frame: the target itself is then the way out.
        private void PlaceSkip()
        {
            bool clear = true;
            for (int i = 0; i < SkipCorners.Length; i++)
            {
                SetSkipCorner(SkipCorners[i]);
                clear = !_hasLastTarget || !LocalRectOf(_skip).Overlaps(_lastTarget);
                if (clear) break;
            }

            if (_skip.gameObject.activeSelf != clear) _skip.gameObject.SetActive(clear);
        }

        private void SetSkipCorner(Vector2 corner)
        {
            float m = _style.EdgeMargin;
            _skip.anchorMin = _skip.anchorMax = _skip.pivot = corner;
            _skip.anchoredPosition = new Vector2(corner.x > 0.5f ? -m : m, corner.y > 0.5f ? -m : m);
        }

        private Rect LocalRectOf(RectTransform rt)
        {
            rt.GetWorldCorners(Corners);
            Vector2 min = _root.InverseTransformPoint(Corners[0]);
            Vector2 max = _root.InverseTransformPoint(Corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // Follows the UIRoot safe-area panel (notch plus the portrait aspect cap), so bubble and skip line up
        // with the game UI; the dim itself stays full screen.
        private void SyncLayout()
        {
            if (_sourceScaler != null && !Mathf.Approximately(_scaler.matchWidthOrHeight, _sourceScaler.matchWidthOrHeight))
                _scaler.matchWidthOrHeight = _sourceScaler.matchWidthOrHeight;

            float w = Screen.width;
            float h = Screen.height;
            if (w <= 0f || h <= 0f) return;

            Rect area = Screen.safeArea;
            if (_uiSafeArea != null && TutorialScreenRects.TryGetUi(_uiSafeArea, out var panel)) area = panel;

            var min = new Vector2(area.xMin / w, area.yMin / h);
            var max = new Vector2(area.xMax / w, area.yMax / h);
            if (_safePanel.anchorMin == min && _safePanel.anchorMax == max) return;
            _safePanel.anchorMin = min;
            _safePanel.anchorMax = max;
            _safePanel.offsetMin = _safePanel.offsetMax = Vector2.zero;
        }

        private void CopyScaler()
        {
            var s = _sourceScaler;
            if (s == null || _scaler == null) return;
            _scaler.uiScaleMode = s.uiScaleMode;
            _scaler.referenceResolution = s.referenceResolution;
            _scaler.screenMatchMode = s.screenMatchMode;
            _scaler.matchWidthOrHeight = s.matchWidthOrHeight;
            _scaler.scaleFactor = s.scaleFactor;
            _scaler.referencePixelsPerUnit = s.referencePixelsPerUnit;
            _scaler.physicalUnit = s.physicalUnit;
            _scaler.fallbackScreenDPI = s.fallbackScreenDPI;
            _scaler.defaultSpriteDPI = s.defaultSpriteDPI;
        }
    }
}
