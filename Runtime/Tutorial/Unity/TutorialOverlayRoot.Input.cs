using UnityEngine;
using UnityEngine.InputSystem;

namespace Sinkii09.UIFramework
{
    // Taps count on RELEASE, like Button.onClick: counting on press let the step end and the next step's dim
    // cover the button before the release reached it, losing the game action. A tap is "on target" only when
    // both press and release fall in the hit rect (a drag off the button cancels its click, so it is no tap).
    internal sealed partial class TutorialOverlayRoot
    {
        private InputAction _press;
        private bool _pressActive;
        private bool _pressInHit;
        private bool _pressOnSkip;

        // Created at the first Show (EnsureResources), not in Awake or Create.
        private void InitInput()
        {
            // <Pointer>/press = mouse left button, primary touch or pen tip (same binding as TapEffectSpawner).
            _press = new InputAction("TutorialTap", InputActionType.Button, "<Pointer>/press");
            _press.performed += OnPressed;
            _press.canceled += OnReleased;
            if (isActiveAndEnabled) _press.Enable();
        }

        // A press made while the overlay was hidden is not this step's tap.
        private void OnEnable()
        {
            _pressActive = false;
            _press?.Enable();
        }

        private void OnDisable()
        {
            _pressActive = false;
            _press?.Disable();
        }

        private void OnDestroy()
        {
            if (_press != null)
            {
                _press.performed -= OnPressed;
                _press.canceled -= OnReleased;
                _press.Dispose();
                _press = null;
            }

            if (_material == null) return;
            if (Application.isPlaying) Destroy(_material);
            else DestroyImmediate(_material);
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            if (!_shown || !TryGetPosition(context, out var point)) return;
            _pressActive = true;
            _pressInHit = _cutout.ContainsInHit(point);
            _pressOnSkip = IsOverSkip(point);
        }

        private void OnReleased(InputAction.CallbackContext context)
        {
            if (!_pressActive) return;
            _pressActive = false;
            if (!_shown || !TryGetPosition(context, out var point)) return;
            // The skip button handles its own click; it is never also a tap.
            if (_pressOnSkip || IsOverSkip(point)) return;
            _onTap?.Invoke(_pressInHit && _cutout.ContainsInHit(point));
        }

        // From the device that pressed, not Pointer.current, so mouse and touch never mix positions.
        private static bool TryGetPosition(InputAction.CallbackContext context, out Vector2 point)
        {
            if (context.control?.device is Pointer pointer)
            {
                point = pointer.position.ReadValue();
                return true;
            }

            point = default;
            return false;
        }

        private bool IsOverSkip(Vector2 screenPoint)
            => _skip.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(_skip, screenPoint, null);
    }
}
