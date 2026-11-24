using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Sinkii09.UIFramework.Tests
{
    // A UIRoot-shaped canvas (Screen 100, Popup 200, Notification 275, Overlay 300 layers, each an override
    // canvas with its own GraphicRaycaster), an EventSystem and the tutorial overlay built on top of it.
    // Constant pixel size at scale 1, so local positions are screen pixels. Torn down with DestroyImmediate:
    // the anchor set is static, and a deferred Destroy would leave last test's anchors in it.
    internal sealed class TutorialOverlayTestRig
    {
        internal const string ShaderName = "UIFramework/UI/Tutorial Cutout";

        private readonly List<Object> _owned = new();

        internal Canvas UiRoot { get; private set; }
        internal RectTransform Screen100 { get; private set; }
        internal RectTransform Popup200 { get; private set; }
        internal RectTransform Notification275 { get; private set; }
        internal RectTransform Overlay300 { get; private set; }
        internal TutorialTargetRegistry Registry { get; } = new();
        internal TutorialOverlayRoot Overlay { get; private set; }
        internal int TapCount { get; private set; }
        internal bool LastTapOnTarget { get; private set; }
        internal int SkipCount { get; private set; }

        internal static Vector2 ScreenSize => new(Screen.width, Screen.height);

        // withInputModule: only InputTestFixture tests, created after the fixture's Setup.
        internal TutorialOverlayTestRig(bool withInputModule = false, TutorialOverlayStyle style = null,
                                        bool withMaterial = true, bool buildOverlay = true)
        {
            var es = Own(new GameObject("TestEventSystem", typeof(EventSystem)));
            if (withInputModule) es.AddComponent<InputSystemUIInputModule>();

            var root = Own(new GameObject("TestUIRoot", typeof(RectTransform)));
            UiRoot = root.AddComponent<Canvas>();
            UiRoot.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            Screen100 = Layer("Screen", 100);
            Popup200 = Layer("Popup", 200);
            Notification275 = Layer("Notification", 275);
            Overlay300 = Layer("Overlay", 300);

            if (buildOverlay) BuildOverlay(style, withMaterial);
        }

        internal Material NewMaterial()
        {
            var shader = Shader.Find(ShaderName);
            return shader != null ? Own(new Material(shader)) : null;
        }

        internal void BuildOverlay(TutorialOverlayStyle style, bool withMaterial)
        {
            Overlay = TutorialOverlayRoot.Create(UiRoot, null, Notification275.GetComponent<Canvas>(),
                                                  withMaterial ? NewMaterial() : null, style, Registry);
            if (Overlay == null) return;
            Own(Overlay.gameObject);
            Overlay.Bind(onTarget => { TapCount++; LastTapOnTarget = onTarget; }, () => SkipCount++);
        }

        internal RectTransform Layer(string name, int order)
        {
            var rt = NewRect(name, UiRoot.transform);
            Stretch(rt);
            var canvas = rt.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
            rt.gameObject.AddComponent<GraphicRaycaster>();
            return rt;
        }

        // A button with an anchor, at a screen-pixel rect (layers fill the screen at scale 1).
        internal Button AddButton(Transform parent, string id, Rect screenRect, string dataKey = null)
        {
            var rt = NewRect(id, parent);
            Place(rt, screenRect);
            rt.gameObject.AddComponent<Image>();
            var button = rt.gameObject.AddComponent<Button>();
            // Added last: the anchor caches the raycast graphic when it enables.
            rt.gameObject.AddComponent<TutorialAnchor>().Configure(id, dataKey);
            return button;
        }

        // A full-screen raycast-blocking image (a popup or toast covering everything).
        internal Image AddBlocker(Transform parent)
        {
            var rt = NewRect("Blocker", parent);
            Stretch(rt);
            return rt.gameObject.AddComponent<Image>();
        }

        internal TutorialPresentation Present(TutorialStep step, string targetId, bool blocking, string text = null,
                                              string dataKey = null)
            => new("test-tutorial", step, targetId, dataKey, text, blocking, isHint: false);

        internal static TutorialStep Step(bool dim = true, bool pulse = false,
                                          TutorialHandMode hand = TutorialHandMode.None)
            => new() { Id = "s1", Dim = dim, Pulse = pulse, Hand = hand, Bubble = new TutorialBubble() };

        internal static Rect CentredRect(Vector2 size, Vector2 offset = default)
            => new(ScreenSize * 0.5f - size * 0.5f + offset, size);

        internal GameObject FirstHit(Vector2 screenPoint)
        {
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPoint }, results);
            return results.Count > 0 ? results[0].gameObject : null;
        }

        internal Sprite NewSprite()
        {
            var texture = Own(new Texture2D(4, 4));
            return Own(Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));
        }

        internal T Own<T>(T obj) where T : Object
        {
            _owned.Add(obj);
            return obj;
        }

        internal void DestroyAll()
        {
            for (int i = _owned.Count - 1; i >= 0; i--)
                if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
            _owned.Clear();
        }

        internal static RectTransform NewRect(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        internal static void Place(RectTransform rt, Rect screenRect)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = screenRect.position;
            rt.sizeDelta = screenRect.size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
