using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sinkii09.UIFramework
{
    // Builds the overlay hierarchy in code (no prefab: the look comes from TutorialOverlayStyle).
    // Draw order: Dim, SafePanel (bubble, skip), TargetProxy, Hand.
    internal sealed partial class TutorialOverlayRoot
    {
        private static readonly int DimColorId = Shader.PropertyToID("_DimColor");
        private static readonly int RingColorId = Shader.PropertyToID("_RingColor");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int FeatherId = Shader.PropertyToID("_Feather");
        private static readonly int RingWidthId = Shader.PropertyToID("_RingWidth");

        /// <summary>Builds the overlay as a root object beside UIRoot. Null (module off) when UIRoot is not Screen Space - Overlay.</summary>
        /// <param name="uiSafeArea">UIRoot's safe-area panel; null = Screen.safeArea.</param>
        /// <param name="sortingReference">The Notification layer canvas, whose sorting layer the overlay shares; null = UIRoot's.</param>
        internal static TutorialOverlayRoot Create(Canvas uiRoot, RectTransform uiSafeArea, Canvas sortingReference,
                                                   Material cutoutMaterial, TutorialOverlayStyle style,
                                                   TutorialTargetRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            if (uiRoot == null || uiRoot.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                Debug.LogError("[Tutorial] The UIRoot canvas must be Screen Space - Overlay (as the installer builds it); " +
                               "the tutorial overlay is off.");
                return null;
            }

            var go = new GameObject("__TutorialOverlay", typeof(RectTransform)) { layer = uiRoot.gameObject.layer };
            // Inactive until the first Show: children's Awake/OnEnable wait for it.
            go.SetActive(false);
            KeepWithUiRoot(go, uiRoot.gameObject);

            var overlay = go.AddComponent<TutorialOverlayRoot>();
            overlay.Build(uiRoot, uiSafeArea, sortingReference, cutoutMaterial, style ?? new TutorialOverlayStyle(), registry);
            registry.IgnoreRoot = go.transform;
            return overlay;
        }

        private TMP_Text _skipLabel;

        // The module passes the label through the game's text resolver each time the button appears.
        internal void SetSkipText(string text)
        {
            if (_skipLabel != null && text != null) _skipLabel.text = text;
        }

        // Same lifetime as UIRoot. The DontDestroyOnLoad scene refuses MoveGameObjectToScene.
        private static void KeepWithUiRoot(GameObject overlay, GameObject uiRoot)
        {
            var scene = uiRoot.scene;
            if (scene.buildIndex == -1 && scene.name == "DontDestroyOnLoad") DontDestroyOnLoad(overlay);
            else if (scene.IsValid() && scene != overlay.scene) SceneManager.MoveGameObjectToScene(overlay, scene);
        }

        private void Build(Canvas uiRoot, RectTransform uiSafeArea, Canvas sortingReference, Material cutoutMaterial,
                           TutorialOverlayStyle style, TutorialTargetRegistry registry)
        {
            _registry = registry;
            _style = style;
            _uiSafeArea = uiSafeArea;
            _root = (RectTransform)transform;
            int layer = gameObject.layer;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var sorting = sortingReference != null ? sortingReference : uiRoot;
            canvas.sortingLayerID = sorting.sortingLayerID;
            if (sortingReference != null && sortingReference.sortingLayerID != uiRoot.sortingLayerID)
                Debug.LogWarning("[Tutorial] The Notification layer and UIRoot use different sorting layers; the overlay follows the Notification layer.");
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;

            _scaler = gameObject.AddComponent<CanvasScaler>();
            _sourceScaler = uiRoot.GetComponent<CanvasScaler>();
            CopyScaler();
            gameObject.AddComponent<GraphicRaycaster>();

            var dim = NewChild("Dim", _root, layer);
            Stretch(dim);
            _cutout = dim.gameObject.AddComponent<TutorialCutoutGraphic>();
            SetupMaterial(cutoutMaterial);

            _safePanel = NewChild("SafePanel", _root, layer);
            Stretch(_safePanel);
            _bubble = BuildBubble(layer);
            _skip = BuildSkip(layer);
            _targetProxy = NewChild("TargetProxy", _root, layer);
            _hand = BuildHand(layer);
        }

        private void SetupMaterial(Material source)
        {
            _materialOk = source != null && source.shader != null && source.shader.isSupported;
            if (_materialOk)
            {
                _materialSource = source;
                return;
            }

            Debug.LogError("[Tutorial] Cutout material missing or its shader is unsupported: no dim, hole or pulse " +
                           "is drawn and no step blocks input.");
            _cutout.enabled = false;
        }

        // The material instance and the InputAction are made at the first Show, never in Create: the overlay
        // starts inactive, and Unity skips OnDestroy (which releases both) on an object that was never active,
        // so an overlay destroyed before any tutorial showed would leak them.
        private void EnsureResources()
        {
            if (_resourcesReady) return;
            _resourcesReady = true;
            InitInput();
            if (!_materialOk) return;

            // One instance per overlay carries the style; per-step values go through vertex data.
            var source = _materialSource;
            _material = new Material(source) { name = source.name + " (Tutorial Overlay)" };
            _material.SetColor(DimColorId, _style.DimColor);
            _material.SetColor(RingColorId, _style.PulseColor);
            _material.SetFloat(RadiusId, _style.CornerRadius);
            _material.SetFloat(FeatherId, _style.Feather);
            _material.SetFloat(RingWidthId, _style.PulseWidth);
            _cutout.material = _material;
        }

        private TutorialCoachMarkView BuildBubble(int layer)
        {
            var rt = NewChild("Bubble", _safePanel, layer);
            var background = rt.gameObject.AddComponent<Image>();
            var text = NewChild("Text", rt, layer).gameObject.AddComponent<TextMeshProUGUI>();
            var view = rt.gameObject.AddComponent<TutorialCoachMarkView>();
            view.Initialize(background, text, _style);
            return view;
        }

        private RectTransform BuildSkip(int layer)
        {
            var rt = NewChild("Skip", _safePanel, layer);
            rt.sizeDelta = _style.SkipSize;
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = _style.SkipSprite;
            image.color = _style.SkipColor;
            if (_style.SkipSprite != null && _style.SkipSprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(OnSkipClicked);

            var label = NewChild("Label", rt, layer);
            Stretch(label);
            var text = label.gameObject.AddComponent<TextMeshProUGUI>();
            if (_style.Font != null) text.font = _style.Font;
            text.text = _style.SkipText;
            _skipLabel = text;
            text.fontSize = _style.FontSize * 0.8f;
            text.color = _style.TextColor;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;

            rt.gameObject.SetActive(false);
            return rt;
        }

        private TutorialGhostHandPresenter BuildHand(int layer)
        {
            var rt = NewChild("Hand", _root, layer);
            var image = rt.gameObject.AddComponent<Image>();
            var hand = rt.gameObject.AddComponent<TutorialGhostHandPresenter>();
            hand.Initialize(image, _style);
            return hand;
        }

        private void OnSkipClicked() => _onSkip?.Invoke();

        private static RectTransform NewChild(string name, Transform parent, int layer)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
