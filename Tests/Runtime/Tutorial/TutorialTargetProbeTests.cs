using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Sinkii09.UIFramework.Tests
{
    // ITutorialTargetProbe: "valid" must mean a tap at the target's centre really reaches it, or a blocking
    // step would show a hole the player cannot use.
    public class TutorialTargetProbeTests
    {
        private static readonly Vector2 Size = new(120f, 80f);
        private TutorialOverlayTestRig _rig;

        [SetUp]
        public void SetUp() => _rig = new TutorialOverlayTestRig(buildOverlay: false);

        [TearDown]
        public void TearDown() => _rig.DestroyAll();

        private bool Valid(string id, string key = null) => _rig.Registry.IsValid(id, key);

        private Button AddCentred(string id, Transform parent = null)
            => _rig.AddButton(parent ?? _rig.Screen100, id, TutorialOverlayTestRig.CentredRect(Size));

        [UnityTest]
        public IEnumerator Anchor_ValidFromNextFrameNotTheEnablingFrame()
        {
            AddCentred("play");
            Assert.That(Valid("play"), Is.False);
            yield return null;
            Assert.That(Valid("play"), Is.True);
        }

        [UnityTest]
        public IEnumerator Anchor_SimulatedMissing_InvalidUntilRemoved()
        {
            AddCentred("play");
            yield return null;
            _rig.Registry.SimulatedMissing.Add("play");
            Assert.That(Valid("play"), Is.False);
            _rig.Registry.SimulatedMissing.Remove("play");
            Assert.That(Valid("play"), Is.True);
        }

        [UnityTest]
        public IEnumerator Anchor_Inactive_Invalid()
        {
            var button = AddCentred("play");
            yield return null;
            button.gameObject.SetActive(false);
            Assert.That(Valid("play"), Is.False);
        }

        [UnityTest]
        public IEnumerator Anchor_LayerRaycasterDisabled_Invalid()
        {
            AddCentred("play");
            yield return null;
            // What UIRootLayerRefs.BlockLayersBelow does under a popup.
            _rig.Screen100.GetComponent<GraphicRaycaster>().enabled = false;
            Assert.That(Valid("play"), Is.False);
        }

        [UnityTest]
        public IEnumerator Anchor_CanvasGroupNotBlockingRaycasts_Invalid()
        {
            var button = AddCentred("play");
            yield return null;
            button.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Assert.That(Valid("play"), Is.False);
        }

        [UnityTest]
        public IEnumerator Anchor_CoveredByPopup_Invalid()
        {
            AddCentred("play");
            yield return null;
            _rig.AddBlocker(_rig.Popup200);
            // A new graphic is raycast only after its canvas update gives it a depth: one frame later.
            yield return null;
            Assert.That(Valid("play"), Is.False);
        }

        [UnityTest]
        public IEnumerator Anchor_NonInteractableButton_Invalid()
        {
            var button = AddCentred("play");
            yield return null;
            button.interactable = false;
            Assert.That(Valid("play"), Is.False);
        }

        // The anchor is on the icon, but the button's badge is drawn over the icon's centre: the tap still
        // reaches the same button, so the target is valid.
        [UnityTest]
        public IEnumerator Anchor_OnButtonsIcon_CoveredBySameButtonsBadge_Valid()
        {
            var button = AddCentred("unused");
            var icon = TutorialOverlayTestRig.NewRect("icon", button.transform);
            icon.sizeDelta = Size * 0.5f;
            icon.gameObject.AddComponent<Image>();
            icon.gameObject.AddComponent<TutorialAnchor>().Configure("play-icon");
            var badge = TutorialOverlayTestRig.NewRect("badge", button.transform);
            badge.sizeDelta = Size * 0.5f;
            badge.gameObject.AddComponent<Image>();
            yield return null;

            Assert.That(Valid("play-icon"), Is.True);
        }

        [UnityTest]
        public IEnumerator Anchor_OnIconOfNonInteractableButton_Invalid()
        {
            var button = AddCentred("unused");
            var icon = TutorialOverlayTestRig.NewRect("icon", button.transform);
            icon.sizeDelta = Size * 0.5f;
            icon.gameObject.AddComponent<Image>();
            icon.gameObject.AddComponent<TutorialAnchor>().Configure("play-icon");
            yield return null;
            Assert.That(Valid("play-icon"), Is.True);

            button.interactable = false;
            Assert.That(Valid("play-icon"), Is.False, "a hole over a dead button would trap a blocking step");
        }

        [UnityTest]
        public IEnumerator Anchor_CoveredByAnotherButton_Invalid()
        {
            AddCentred("play");
            AddCentred("other");
            yield return null;

            Assert.That(Valid("play"), Is.False);
        }

        [UnityTest]
        public IEnumerator Anchor_LabelWithoutRaycastGraphic_ValidByGeometry()
        {
            var label = TutorialOverlayTestRig.NewRect("coins", _rig.Screen100);
            TutorialOverlayTestRig.Place(label, TutorialOverlayTestRig.CentredRect(Size));
            label.gameObject.AddComponent<TextMeshProUGUI>().raycastTarget = false;
            label.gameObject.AddComponent<TutorialAnchor>().Configure("coins");
            yield return null;

            Assert.That(Valid("coins"), Is.True);
        }

        [UnityTest]
        public IEnumerator Anchor_NestedCanvasWithoutRaycaster_Invalid()
        {
            var nested = TutorialOverlayTestRig.NewRect("nested", _rig.Screen100);
            nested.anchorMin = Vector2.zero;
            nested.anchorMax = Vector2.one;
            nested.offsetMin = nested.offsetMax = Vector2.zero;
            nested.gameObject.AddComponent<Canvas>();
            AddCentred("play", nested);
            yield return null;

            Assert.That(Valid("play"), Is.False);
        }

        [UnityTest]
        public IEnumerator SharedId_DataKeyPicksTheMatchingAnchor()
        {
            _rig.AddButton(_rig.Screen100, "row", new Rect(40f, 40f, 100f, 60f), dataKey: "a");
            var b = _rig.AddButton(_rig.Screen100, "row", new Rect(200f, 40f, 100f, 60f), dataKey: "b");
            yield return null;

            Assert.That(_rig.Registry.TryResolve("row", "b", out var anchor, out _), Is.True);
            Assert.That(anchor.gameObject, Is.SameAs(b.gameObject));
            Assert.That(Valid("row", "c"), Is.False);
        }

        [UnityTest]
        public IEnumerator WorldAnchor_OffScreenOrBehindCamera_Invalid()
        {
            var cam = _rig.Own(new GameObject("TestCamera", typeof(Camera))).GetComponent<Camera>();
            cam.orthographic = false;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            // A renderer, not only a collider: Renderer.bounds follows the transform at once, physics bounds
            // only after the next simulation sync.
            var box = _rig.Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
            box.AddComponent<TutorialAnchor>().Configure("box", worldCamera: cam);
            yield return null;
            Assert.That(Valid("box"), Is.True);

            box.transform.position = new Vector3(500f, 0f, 0f);
            Assert.That(Valid("box"), Is.False, "off screen");

            box.transform.position = new Vector3(0f, 0f, -20f);
            Assert.That(Valid("box"), Is.False, "behind the camera");
        }
    }
}
