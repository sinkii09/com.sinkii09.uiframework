using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sinkii09.UIFramework
{
    // The tutorial presenter: its own root canvas (sorting 285, above Notification 275, below Overlay 300) with
    // the dim, bubble, hand and skip button. Every frame it re-reads the target through the same registry call
    // the engine probes with, so the hole follows a moving target and blocking drops the frame a target is lost.
    // Built in code (TutorialOverlayRoot.Build.cs); input in TutorialOverlayRoot.Input.cs.
    internal sealed partial class TutorialOverlayRoot : MonoBehaviour, ITutorialPresenter
    {
        internal const int SortingOrder = 285;

        private TutorialTargetRegistry _registry;
        private TutorialOverlayStyle _style;
        private RectTransform _root;
        private RectTransform _safePanel;
        private RectTransform _uiSafeArea;
        private RectTransform _targetProxy;
        private CanvasScaler _scaler;
        private CanvasScaler _sourceScaler;
        private TutorialCutoutGraphic _cutout;
        private TutorialCoachMarkView _bubble;
        private TutorialGhostHandPresenter _hand;
        private RectTransform _skip;
        private Material _materialSource;
        private Material _material;
        private bool _materialOk;
        private bool _resourcesReady;
        private Action<bool> _onTap;
        private Action _onSkip;

        private bool _shown;
        private TutorialPresentation _current;
        private float _shownAt;
        private bool _skipVisible;
        private bool _forceRing;
        private bool _warnedNoHand;
        private bool _hasLastTarget;
        private Rect _lastTarget;
        private Vector2[] _handPoints = new Vector2[8];

        /// <summary>Static hand, no hole animation, steady ring. Phase 3 reads it from TutorialPreferences.</summary>
        public bool ReducedMotion { get; set; }

        internal bool IsShown => _shown;
        internal TutorialCutoutGraphic Cutout => _cutout;
        internal TutorialCoachMarkView Bubble => _bubble;
        internal TutorialGhostHandPresenter Hand => _hand;
        internal RectTransform SkipButton => _skip;
        internal RectTransform SafePanel => _safePanel;
        internal bool HasCreatedResources => _resourcesReady;

        // onTap(onTarget): a tap released while a step shows. onSkip: the skip button.
        internal void Bind(Action<bool> onTap, Action onSkip)
        {
            _onTap = onTap;
            _onSkip = onSkip;
        }

        public void Show(in TutorialPresentation presentation)
        {
            // The overlay may be destroyed with its scene while the engine still holds it.
            if (this == null) return;
            _current = presentation;
            _shown = true;
            _shownAt = Time.unscaledTime;
            _hasLastTarget = false;
            CopyScaler();
            gameObject.SetActive(true);
            // After activation: OnDestroy (which releases them) only runs on objects that were active once.
            EnsureResources();

            var step = presentation.Step;
            var handMode = HandModeOf(step);
            bool wantsHand = handMode != TutorialHandMode.None && presentation.TargetId != null;
            if (wantsHand && !_hand.HasSprite && !_warnedNoHand)
            {
                Debug.LogWarning("[Tutorial] No hand sprite in TutorialOverlayStyle: showing the pulse ring instead.");
                _warnedNoHand = true;
            }

            _forceRing = wantsHand && (!_hand.HasSprite || ReducedMotion);
            if (wantsHand && _hand.HasSprite) _hand.Play(handMode, ReducedMotion);
            else _hand.Stop();

            _bubble.SetText(presentation.Text);
            Refresh();
        }

        public void Hide()
        {
            if (this == null) return;
            _shown = false;
            _hand.Stop();
            _cutout.SetBlocking(false);
            _cutout.SetHit(false, default);
            _cutout.SetVisual(Rect.zero, 0f, 0f, 0f);
            gameObject.SetActive(false);
        }

        public void SetSkipVisible(bool visible)
        {
            if (this == null) return;
            _skipVisible = visible;
            _skip.gameObject.SetActive(visible);
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (!_shown) return;
            SyncLayout();

            bool hasTarget = !string.IsNullOrEmpty(_current.TargetId);
            bool found = false;
            Rect target = default;
            if (hasTarget && _registry.TryResolve(_current.TargetId, _current.DataKey, out _, out var screen))
            {
                found = true;
                target = ScreenToLocal(screen);
                _lastTarget = target;
                _hasLastTarget = true;
            }

            // Never block without a drawn hole over a reachable target: that would trap the player.
            _cutout.SetBlocking(_current.Blocking && found && _materialOk);
            _cutout.SetHit(found, target);
            UpdateHole(hasTarget, found);
            if (found) SetProxy(target);

            bool bubbleVisible = !string.IsNullOrEmpty(_current.Text) && (found || !hasTarget);
            _bubble.gameObject.SetActive(bubbleVisible);
            if (bubbleVisible)
            {
                var placement = _current.Step?.Bubble != null ? _current.Step.Bubble.Placement : default;
                _bubble.Place(placement, _targetProxy, found, _safePanel);
            }

            PlaceHand(found);
            // Against the last known target, so a one-frame loss does not let Skip jump onto it.
            if (_skipVisible) PlaceSkip();
        }

        private void UpdateHole(bool hasTarget, bool found)
        {
            var step = _current.Step;
            float now = Time.unscaledTime;
            Rect hole = Rect.zero;
            if (hasTarget && _hasLastTarget)
            {
                float t = ReducedMotion || _style.HoleLerpSeconds <= 0f ? 1f : Mathf.Clamp01((now - _shownAt) / _style.HoleLerpSeconds);
                // Closes in from beyond the screen edges, so the first frame shows no dim corners.
                Rect start = Grow(_root.rect, _style.CornerRadius + _style.Feather);
                hole = LerpRect(start, Grow(_lastTarget, _style.HolePadding), 1f - (1f - t) * (1f - t));
            }

            float dim = step != null && step.Dim ? 1f : 0f;
            float ringAlpha = 0f;
            float ringOffset = 0f;
            if (found && ((step != null && step.Pulse) || _forceRing))
            {
                if (ReducedMotion) ringAlpha = 0.9f;
                else
                {
                    // [Min] only guards the Inspector; a style built in code could pass 0.
                    float period = Mathf.Max(0.1f, _style.PulseSeconds);
                    float phase = Mathf.Repeat(now - _shownAt, period) / period;
                    ringAlpha = 1f - phase;
                    ringOffset = phase * _style.PulseTravel;
                }
            }

            _cutout.SetVisual(hole, dim, ringAlpha, ringOffset);
        }

        private static TutorialHandMode HandModeOf(TutorialStep step)
        {
            if (step == null || step.Hand == TutorialHandMode.None) return TutorialHandMode.None;
            // A drag starts on the step target and follows HandPath; no path means nothing to drag along.
            bool hasPath = step.HandPath != null && step.HandPath.Count > 0;
            return step.Hand == TutorialHandMode.Drag && hasPath ? TutorialHandMode.Drag : TutorialHandMode.Tap;
        }

        private static Rect Grow(Rect r, float by) => new(r.x - by, r.y - by, r.width + 2f * by, r.height + 2f * by);

        private static Rect LerpRect(Rect a, Rect b, float t) => Rect.MinMaxRect(
            Mathf.Lerp(a.xMin, b.xMin, t), Mathf.Lerp(a.yMin, b.yMin, t),
            Mathf.Lerp(a.xMax, b.xMax, t), Mathf.Lerp(a.yMax, b.yMax, t));
    }
}
