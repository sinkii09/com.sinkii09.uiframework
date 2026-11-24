using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Sinkii09.UIFramework.Tests
{
    // The softlock invariant at the raycast level: only the hole lets taps through, and only when the step
    // blocks with a drawn hole over a reachable target. Real EventSystem.RaycastAll, no fakes.
    public class TutorialOverlayRaycastTests
    {
        private static readonly Vector2 ButtonSize = new(120f, 80f);
        private TutorialOverlayTestRig _rig;

        [TearDown]
        public void TearDown() => _rig?.DestroyAll();

        private IEnumerator ShowOver(string id, bool blocking, TutorialStep step = null)
        {
            _rig.AddButton(_rig.Screen100, id, TutorialOverlayTestRig.CentredRect(ButtonSize));
            yield return null; // anchor valid from the next frame, canvases sized
            _rig.Overlay.Show(_rig.Present(step ?? TutorialOverlayTestRig.Step(), id, blocking));
            yield return null;
        }

        private static Vector2 Centre => TutorialOverlayTestRig.ScreenSize * 0.5f;
        private static Vector2 OutsidePoint => new(20f, 20f);

        [UnityTest]
        public IEnumerator Blocking_InsideHole_RaycastReachesTarget()
        {
            _rig = new TutorialOverlayTestRig();
            yield return ShowOver("play", blocking: true);

            Assert.That(_rig.FirstHit(Centre).name, Is.EqualTo("play"));
            Assert.That(_rig.Overlay.Cutout.IsRaycastLocationValid(Centre, null), Is.False);
        }

        [UnityTest]
        public IEnumerator Blocking_OutsideHole_RaycastHitsDim()
        {
            _rig = new TutorialOverlayTestRig();
            yield return ShowOver("play", blocking: true);

            Assert.That(_rig.FirstHit(OutsidePoint), Is.SameAs(_rig.Overlay.Cutout.gameObject));
            Assert.That(_rig.Overlay.Cutout.IsRaycastLocationValid(OutsidePoint, null), Is.True);
        }

        [UnityTest]
        public IEnumerator NonBlocking_OutsideHole_ReachesOtherUi()
        {
            _rig = new TutorialOverlayTestRig();
            _rig.AddButton(_rig.Screen100, "other", new Rect(0f, 0f, 60f, 60f));
            yield return ShowOver("play", blocking: false);

            Assert.That(_rig.FirstHit(OutsidePoint).name, Is.EqualTo("other"));
            Assert.That(_rig.Overlay.Cutout.raycastTarget, Is.False);
        }

        // A full-screen toast over the target: the tap could not reach it, so the step must not block.
        [UnityTest]
        public IEnumerator Blocking_TargetCoveredByToast_DoesNotBlock()
        {
            _rig = new TutorialOverlayTestRig();
            _rig.AddBlocker(_rig.Notification275);
            yield return ShowOver("play", blocking: true);

            Assert.That(_rig.Overlay.Cutout.Blocking, Is.False);
            Assert.That(_rig.Overlay.GetComponent<Canvas>().sortingOrder, Is.EqualTo(TutorialOverlayRoot.SortingOrder));
        }

        [UnityTest]
        public IEnumerator Blocking_OutsideHole_DimWinsOverNotificationButLosesToOverlayLayer()
        {
            _rig = new TutorialOverlayTestRig();
            _rig.AddButton(_rig.Notification275, "toast", new Rect(0f, 0f, 60f, 60f));
            var curtain = _rig.AddButton(_rig.Overlay300, "curtain", new Rect(Screen.width - 60f, 0f, 60f, 60f));
            yield return ShowOver("play", blocking: true);

            Assert.That(_rig.FirstHit(new Vector2(30f, 30f)), Is.SameAs(_rig.Overlay.Cutout.gameObject));
            Assert.That(_rig.FirstHit(new Vector2(Screen.width - 30f, 30f)), Is.SameAs(curtain.gameObject));
        }

        [UnityTest]
        public IEnumerator Hide_OverlayNoLongerReceivesRaycasts()
        {
            _rig = new TutorialOverlayTestRig();
            yield return ShowOver("play", blocking: true);
            _rig.Overlay.Hide();
            yield return null;

            Assert.That(_rig.FirstHit(OutsidePoint), Is.Null);
            Assert.That(_rig.Overlay.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator TargetLost_BlockingDropsSameFrame()
        {
            _rig = new TutorialOverlayTestRig();
            yield return ShowOver("play", blocking: true);
            Assert.That(_rig.Overlay.Cutout.Blocking, Is.True);

            _rig.Screen100.Find("play").gameObject.SetActive(false);
            yield return null;

            Assert.That(_rig.Overlay.Cutout.Blocking, Is.False);
            Assert.That(_rig.FirstHit(OutsidePoint), Is.Null);
        }

        [UnityTest]
        public IEnumerator MaterialMissing_StepNeverBlocks()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"\[Tutorial\] Cutout material missing"));
            _rig = new TutorialOverlayTestRig(withMaterial: false);
            yield return ShowOver("play", blocking: true);

            Assert.That(_rig.Overlay.Cutout.Blocking, Is.False);
            Assert.That(_rig.FirstHit(OutsidePoint), Is.Null);
        }

        [UnityTest]
        public IEnumerator RingOnlyStep_MeshIsNotCulled()
        {
            _rig = new TutorialOverlayTestRig();
            yield return ShowOver("play", blocking: false, TutorialOverlayTestRig.Step(dim: false, pulse: true));

            var cutout = _rig.Overlay.Cutout;
            Assert.That(cutout.DimAlpha, Is.EqualTo(0f));
            Assert.That(cutout.RingAlpha, Is.GreaterThan(0f));
            Assert.That(cutout.canvasRenderer.cullTransparentMesh, Is.False);
            Assert.That(cutout.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator WorldTarget_BlockedOutsideHole_ReachableInside()
        {
            _rig = new TutorialOverlayTestRig();
            var cam = _rig.Own(new GameObject("TestCamera", typeof(Camera), typeof(Physics2DRaycaster))).GetComponent<Camera>();
            cam.orthographic = true;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            var tile = _rig.Own(new GameObject("tile", typeof(BoxCollider2D)));
            tile.AddComponent<TutorialAnchor>().Configure("tile", worldCamera: cam);
            yield return null;

            _rig.Overlay.Show(_rig.Present(TutorialOverlayTestRig.Step(), "tile", blocking: true));
            yield return null;

            Vector2 tileCentre = cam.WorldToScreenPoint(Vector3.zero);
            Assert.That(_rig.FirstHit(tileCentre), Is.SameAs(tile));
            Assert.That(_rig.FirstHit(OutsidePoint), Is.SameAs(_rig.Overlay.Cutout.gameObject));
        }

        [Test]
        public void Create_NonOverlayUiRoot_ReturnsNull()
        {
            _rig = new TutorialOverlayTestRig(buildOverlay: false);
            _rig.UiRoot.renderMode = RenderMode.WorldSpace;
            LogAssert.Expect(LogType.Error, new Regex(@"must be Screen Space - Overlay"));

            _rig.BuildOverlay(null, withMaterial: true);

            Assert.That(_rig.Overlay, Is.Null);
        }

        [Test]
        public void Create_UiRootInSceneOrDontDestroyOnLoad_OverlayFollowsIt()
        {
            _rig = new TutorialOverlayTestRig();
            Assert.That(_rig.Overlay.gameObject.scene, Is.EqualTo(_rig.UiRoot.gameObject.scene));

            Object.DontDestroyOnLoad(_rig.UiRoot.gameObject);
            var second = _rig.Own(TutorialOverlayRoot.Create(_rig.UiRoot, null, null, _rig.NewMaterial(), null,
                                                             new TutorialTargetRegistry()).gameObject);
            Assert.That(second.scene.name, Is.EqualTo("DontDestroyOnLoad"));
        }
    }
}
