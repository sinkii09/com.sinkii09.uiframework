using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Sinkii09.UIFramework
{
    // The animated hand. Visual only: it never sends input. The sequence animates plain values (progress,
    // scale, alpha); the overlay places the hand from LIVE target positions every frame, so a target that
    // scrolls keeps its hand. The sequence loops forever and is never awaited: Stop kills it.
    internal sealed class TutorialGhostHandPresenter : MonoBehaviour
    {
        private const float PressedScale = 0.85f;

        private RectTransform _rect;
        private Image _image;
        private Sequence _sequence;
        private TweenCallback _resetPose;
        private float _progress;
        private float _scale = 1f;
        private float _alpha = 1f;
        private TutorialHandMode _mode;
        private bool _playing;
        private bool _reducedMotion;

        internal bool HasSprite => _image != null && _image.sprite != null;
        internal bool IsPlaying => _playing;
        internal bool IsAnimating => _sequence != null && _sequence.IsActive();
        internal bool IsDrawn => _image != null && _image.enabled;
        internal TutorialHandMode Mode => _mode;
        internal Vector2 Position => _rect.anchoredPosition;
        internal float Progress => _progress;
        internal float DrawnAlpha => _image.color.a;

        internal void Initialize(Image image, TutorialOverlayStyle style)
        {
            _rect = (RectTransform)transform;
            _image = image;
            _image.sprite = style.HandSprite;
            _image.preserveAspect = true;
            _image.raycastTarget = false;
            _image.enabled = false;
            _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = style.HandSize;
            // The fingertip is the pivot, so anchoredPosition puts the tip on the point.
            _rect.pivot = style.HandTipPivot;
            _resetPose = ResetPose;
        }

        // Drag runs from the first point along the rest; anything shorter taps on the first point.
        internal void Play(TutorialHandMode mode, bool reducedMotion)
        {
            Stop();
            _mode = mode;
            _playing = true;
            _reducedMotion = reducedMotion;
            ResetPose();
            if (reducedMotion) return; // a static hand on the first point

            _sequence = mode == TutorialHandMode.Drag ? BuildDrag() : BuildTap();
            _sequence.SetLoops(-1, LoopType.Restart)
                     .SetUpdate(true) // timeScale 0 (pause menus) must not freeze the hint
                     .SetAutoKill(false)
                     .SetLink(gameObject)
                     .SetTarget(this);
        }

        internal void Stop()
        {
            // Never Kill(true): completing an infinite loop is meaningless.
            if (_sequence != null) _sequence.Kill();
            _sequence = null;
            _playing = false;
            if (_image != null) _image.enabled = false;
        }

        // points: overlay-local positions; count 0 hides the hand (its target is missing this frame).
        internal void Place(Vector2[] points, int count)
        {
            if (!_playing || count == 0)
            {
                _image.enabled = false;
                return;
            }

            _image.enabled = true;
            bool drag = _mode == TutorialHandMode.Drag && count >= 2;
            _rect.anchoredPosition = drag ? PointAlong(points, count, _progress) : points[0];
            _rect.localScale = new Vector3(_scale, _scale, 1f);
            var color = _image.color;
            color.a = drag ? _alpha : 1f;
            _image.color = color;
        }

        private void OnDisable() => Stop();

        private Sequence BuildTap()
        {
            var s = DOTween.Sequence();
            s.Append(DOVirtual.Float(1f, PressedScale, 0.18f, v => _scale = v).SetEase(Ease.OutQuad));
            s.Append(DOVirtual.Float(PressedScale, 1f, 0.22f, v => _scale = v).SetEase(Ease.OutBack));
            s.AppendInterval(0.6f);
            return s;
        }

        private Sequence BuildDrag()
        {
            var s = DOTween.Sequence();
            // Each loop starts from the first point: without this the hand would fade in where it ended.
            s.AppendCallback(_resetPose);
            s.Append(DOVirtual.Float(0f, 1f, 0.15f, v => _alpha = v));
            s.Append(DOVirtual.Float(1f, PressedScale, 0.12f, v => _scale = v));
            s.Append(DOVirtual.Float(0f, 1f, 0.9f, v => _progress = v).SetEase(Ease.InOutSine));
            s.Append(DOVirtual.Float(1f, 0f, 0.2f, v => _alpha = v));
            s.AppendInterval(0.35f);
            return s;
        }

        private void ResetPose()
        {
            _progress = 0f;
            _scale = 1f;
            // A drag fades in from 0; the static reduced-motion hand never fades, so it must start visible.
            _alpha = _mode == TutorialHandMode.Drag && !_reducedMotion ? 0f : 1f;
        }

        private static Vector2 PointAlong(Vector2[] points, int count, float t)
        {
            float total = 0f;
            for (int i = 1; i < count; i++) total += Vector2.Distance(points[i - 1], points[i]);
            if (total <= 0f) return points[0];

            float remaining = Mathf.Clamp01(t) * total;
            for (int i = 1; i < count; i++)
            {
                float segment = Vector2.Distance(points[i - 1], points[i]);
                if (remaining <= segment)
                    return segment > 0f ? Vector2.Lerp(points[i - 1], points[i], remaining / segment) : points[i];
                remaining -= segment;
            }

            return points[count - 1];
        }
    }
}
