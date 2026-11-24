using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sinkii09.UIFramework
{
    // The coach-mark bubble. Sized by hand (TMP preferred size at a capped width) rather than by a
    // ContentSizeFitter, whose preferred width is the unwrapped line and would ignore the max width.
    internal sealed class TutorialCoachMarkView : MonoBehaviour
    {
        private static readonly Vector2 Centre = new(0.5f, 0.5f);

        private RectTransform _rect;
        private TextMeshProUGUI _text;
        private Vector2 _padding;
        private float _maxWidth;
        private float _margin;
        private string _shownText;

        internal RectTransform Rect => _rect;
        internal string Text => _shownText;

        internal void Initialize(Image background, TextMeshProUGUI text, TutorialOverlayStyle style)
        {
            _rect = (RectTransform)transform;
            _text = text;
            _padding = style.BubblePadding;
            _maxWidth = style.BubbleMaxWidth;
            _margin = style.EdgeMargin;

            background.sprite = style.BubbleSprite;
            background.color = style.BubbleColor;
            background.type = style.BubbleSprite != null && style.BubbleSprite.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            background.raycastTarget = false;

            // No font in the style: TMP assigns its default font asset itself.
            if (style.Font != null) text.font = style.Font;
            text.fontSize = style.FontSize;
            text.color = style.TextColor;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;

            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = _padding;
            textRect.offsetMax = -_padding;
        }

        internal void SetText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                _shownText = null;
                return;
            }

            if (text == _shownText) return;
            _shownText = text;
            _text.text = text;

            float inner = Mathf.Max(1f, _maxWidth - 2f * _padding.x);
            float width = Mathf.Min(_text.GetPreferredValues(text, inner, 0f).x, inner);
            // Measured again at the final width: a narrower box wraps into more lines.
            float height = _text.GetPreferredValues(text, width, 0f).y;
            _rect.sizeDelta = new Vector2(width + 2f * _padding.x, height + 2f * _padding.y);
        }

        // bounds: the safe panel; target: a proxy rect around the hole (any canvas works, positions are screen space).
        internal void Place(TutorialBubblePlacement placement, RectTransform target, bool hasTarget, RectTransform bounds)
        {
            if (placement == TutorialBubblePlacement.Auto && hasTarget)
            {
                _rect.pivot = Centre;
                TooltipPositioner.Position(_rect, target, bounds, TooltipPlacement.Auto);
                return;
            }

            if (placement == TutorialBubblePlacement.Top)
            {
                _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(0.5f, 1f);
                _rect.anchoredPosition = new Vector2(0f, -_margin);
                return;
            }

            _rect.anchorMin = _rect.anchorMax = _rect.pivot = Centre;
            _rect.anchoredPosition = Vector2.zero;
        }
    }
}
