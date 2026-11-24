using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sinkii09.UIFramework
{
    // Whether a tap at an anchor's centre would really reach it. A hole over a target that cannot be tapped
    // (layer raycaster off under a popup, CanvasGroup mid-transition, something on top) traps a blocking step,
    // so "visible" is not enough. The buffers are reused: this runs every frame while a step looks for its target.
    internal sealed class TutorialTargetReachability
    {
        private readonly List<RaycastResult> _results = new();
        private PointerEventData _pointer;
        private EventSystem _pointerOwner;
        private bool _warnedNoEventSystem;

        // The tutorial overlay: its own graphics never count as covering the target.
        public Transform IgnoreRoot { get; set; }

        public bool IsValid(TutorialAnchor anchor, out Rect screenRect)
        {
            screenRect = default;
            if (anchor == null || !anchor.isActiveAndEnabled) return false;
            if (Time.frameCount <= anchor.EnabledFrame) return false;
            if (!TutorialScreenRects.TryGet(anchor, out screenRect)) return false;
            if (screenRect.width <= 1f || screenRect.height <= 1f) return false;

            Vector2 centre = screenRect.center;
            if (centre.x < 0f || centre.y < 0f || centre.x > Screen.width || centre.y > Screen.height) return false;

            return anchor.IsWorld ? IsWorldReachable(anchor, centre) : IsUiReachable(anchor, centre);
        }

        private bool IsUiReachable(TutorialAnchor anchor, Vector2 centre)
        {
            // The control the tap would reach may be a parent (anchor on a button's icon): it must be live too.
            var anchorHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(anchor.gameObject);
            if (!IsInteractable(anchor.Selectable)) return false;
            if (anchorHandler != null && !IsInteractable(anchorHandler.GetComponent<Selectable>())) return false;

            // The raycaster of the graphic's OWN canvas: a nested canvas without one is never hit by its
            // parent's raycaster, and BlockLayersBelow switches the layer canvas's raycaster off.
            var canvas = anchor.RaycastGraphic != null ? anchor.RaycastGraphic.canvas : anchor.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            if (raycaster == null || !raycaster.isActiveAndEnabled) return false;

            // A label with no raycast graphic cannot be tapped anyway: geometry and raycaster are all we check.
            if (anchor.RaycastGraphic == null) return true;

            var hit = FirstHit(centre, out bool hasEventSystem);
            if (!hasEventSystem) return true;
            if (hit == null) return false;
            if (hit.transform.IsChildOf(anchor.transform)) return true;

            // An anchor on a button's icon: the hit is the button, which is what the tap reaches.
            return anchorHandler != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) == anchorHandler;
        }

        private static bool IsInteractable(Selectable selectable) => selectable == null || selectable.IsInteractable();

        // Position only, for points a step merely points at (ghost-hand path): a covered drop slot is still a place.
        public bool IsPlaced(TutorialAnchor anchor, out Rect screenRect)
        {
            screenRect = default;
            if (anchor == null || !anchor.isActiveAndEnabled || Time.frameCount <= anchor.EnabledFrame) return false;
            return TutorialScreenRects.TryGet(anchor, out screenRect) && screenRect.width > 1f && screenRect.height > 1f;
        }

        private bool IsWorldReachable(TutorialAnchor anchor, Vector2 centre)
        {
            var hit = FirstHit(centre, out bool hasEventSystem);
            // No EventSystem, or nothing hit (a game without physics raycasters): geometry decides.
            if (!hasEventSystem || hit == null) return true;
            // A HUD panel or another object in front of the target.
            return hit.transform.IsChildOf(anchor.transform);
        }

        private GameObject FirstHit(Vector2 screenPoint, out bool hasEventSystem)
        {
            var eventSystem = EventSystem.current;
            hasEventSystem = eventSystem != null;
            if (!hasEventSystem)
            {
                if (!_warnedNoEventSystem)
                    Debug.LogWarning("[Tutorial] No EventSystem: tutorial targets are checked by position only.");
                _warnedNoEventSystem = true;
                return null;
            }

            if (_pointer == null || _pointerOwner != eventSystem)
            {
                _pointer = new PointerEventData(eventSystem);
                _pointerOwner = eventSystem;
            }

            _pointer.position = screenPoint;
            _results.Clear();
            eventSystem.RaycastAll(_pointer, _results);

            GameObject first = null;
            for (int i = 0; i < _results.Count; i++)
            {
                var go = _results[i].gameObject;
                if (go == null) continue;
                if (IgnoreRoot != null && go.transform.IsChildOf(IgnoreRoot)) continue;
                first = go;
                break;
            }

            _results.Clear();
            return first;
        }
    }
}
