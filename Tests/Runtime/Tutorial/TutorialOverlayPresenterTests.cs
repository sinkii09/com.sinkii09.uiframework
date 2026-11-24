using System.Collections;
using System.Text.RegularExpressions;
using DG.Tweening;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sinkii09.UIFramework.Tests
{
    // The visual parts: hand lifetime, unscaled time, reduced motion, bubble and skip placement, a target
    // that moves, and an overlay destroyed under the engine.
    public class TutorialOverlayPresenterTests
    {
        private static readonly Vector2 Size = new(120f, 80f);
        private TutorialOverlayTestRig _rig;

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            _rig?.DestroyAll();
        }

        private TutorialOverlayStyle StyleWithHand()
        {
            var style = new TutorialOverlayStyle();
            _rig = new TutorialOverlayTestRig(buildOverlay: false);
            style.HandSprite = _rig.NewSprite();
            _rig.BuildOverlay(style, withMaterial: true);
            return style;
        }

        private IEnumerator ShowOn(Rect rect, TutorialStep step, string text = null, bool blocking = false)
        {
            _rig.AddButton(_rig.Screen100, "play", rect);
            yield return null;
            _rig.Overlay.Show(_rig.Present(step, "play", blocking, text));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hide_KillsTheHandSequence()
        {
            StyleWithHand();
            yield return ShowOn(TutorialOverlayTestRig.CentredRect(Size), TutorialOverlayTestRig.Step(hand: TutorialHandMode.Tap));
            var hand = _rig.Overlay.Hand;
            // The sequence's target is the presenter (SetTarget(this)), not its GameObject.
            Assert.That(DOTween.IsTweening(hand), Is.True);

            _rig.Overlay.Hide();

            Assert.That(DOTween.IsTweening(hand), Is.False);
            Assert.That(hand.IsAnimating, Is.False);
        }

        [UnityTest]
        public IEnumerator DragHand_AdvancesWhileTimeScaleIsZero()
        {
            StyleWithHand();
            Time.timeScale = 0f;
            var step = TutorialOverlayTestRig.Step(hand: TutorialHandMode.Drag);
            step.HandPath.Add(new TutorialHandPoint { Offset = new Vector2(200f, 0f) });
            yield return ShowOn(TutorialOverlayTestRig.CentredRect(Size), step);

            yield return new WaitForSecondsRealtime(0.6f);

            Assert.That(_rig.Overlay.Hand.Progress, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator ReducedMotion_StaticHandAndSteadyRing()
        {
            StyleWithHand();
            _rig.Overlay.ReducedMotion = true;
            yield return ShowOn(TutorialOverlayTestRig.CentredRect(Size), TutorialOverlayTestRig.Step(hand: TutorialHandMode.Tap));

            Assert.That(_rig.Overlay.Hand.IsAnimating, Is.False);
            Assert.That(_rig.Overlay.Hand.IsDrawn, Is.True);
            Assert.That(_rig.Overlay.Cutout.RingAlpha, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator ReducedMotion_DragHandIsVisible()
        {
            StyleWithHand();
            _rig.Overlay.ReducedMotion = true;
            var step = TutorialOverlayTestRig.Step(hand: TutorialHandMode.Drag);
            step.HandPath.Add(new TutorialHandPoint { Offset = new Vector2(200f, 0f) });
            yield return ShowOn(TutorialOverlayTestRig.CentredRect(Size), step);

            Assert.That(_rig.Overlay.Hand.IsDrawn, Is.True);
            Assert.That(_rig.Overlay.Hand.DrawnAlpha, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator NoHandSprite_WarnsOnceAndShowsTheRing()
        {
            _rig = new TutorialOverlayTestRig();
            LogAssert.Expect(LogType.Warning, new Regex(@"No hand sprite"));
            yield return ShowOn(TutorialOverlayTestRig.CentredRect(Size), TutorialOverlayTestRig.Step(hand: TutorialHandMode.Tap));

            Assert.That(_rig.Overlay.Hand.IsDrawn, Is.False);
            Assert.That(_rig.Overlay.Cutout.RingAlpha, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator Bubble_TargetAtTopEdge_StaysInsideSafePanel()
        {
            _rig = new TutorialOverlayTestRig();
            var top = new Rect(Screen.width * 0.5f - 60f, Screen.height - 80f, 120f, 80f);
            yield return ShowOn(top, TutorialOverlayTestRig.Step(), text: "Tap here to start your first order");

            Assert.That(TutorialScreenRects.TryGetUi(_rig.Overlay.Bubble.Rect, out var bubble), Is.True);
            Assert.That(TutorialScreenRects.TryGetUi(_rig.Overlay.SafePanel, out var panel), Is.True);
            Assert.That(bubble.yMax, Is.LessThanOrEqualTo(panel.yMax + 0.5f));
            Assert.That(bubble.yMin, Is.GreaterThanOrEqualTo(panel.yMin - 0.5f));
            Assert.That(bubble.Overlaps(top), Is.False, "flipped below the target");
        }

        [UnityTest]
        public IEnumerator Hole_FollowsAMovedTargetNextFrame()
        {
            _rig = new TutorialOverlayTestRig();
            yield return ShowOn(TutorialOverlayTestRig.CentredRect(Size), TutorialOverlayTestRig.Step(), blocking: true);
            float before = _rig.Overlay.Cutout.HitRect.center.x;

            ((RectTransform)_rig.Screen100.Find("play")).anchoredPosition += new Vector2(150f, 0f);
            yield return null;

            Assert.That(_rig.Overlay.Cutout.HitRect.center.x - before, Is.EqualTo(150f).Within(0.5f));
        }

        [UnityTest]
        public IEnumerator Skip_OverlappingTheHole_MovesToTheOtherCorner()
        {
            _rig = new TutorialOverlayTestRig();
            var topRight = new Rect(Screen.width - 200f, Screen.height - 100f, 200f, 100f);
            yield return ShowOn(topRight, TutorialOverlayTestRig.Step(), blocking: true);
            _rig.Overlay.SetSkipVisible(true);
            yield return null;

            Assert.That(TutorialScreenRects.TryGetUi(_rig.Overlay.SkipButton, out var skip), Is.True);
            Assert.That(skip.Overlaps(topRight), Is.False);
            Assert.That(skip.center.x, Is.LessThan(Screen.width * 0.5f));
        }

        // A target covering every corner: no corner is safe, so Skip hides rather than sit on the hole.
        [UnityTest]
        public IEnumerator Skip_TargetCoversAllCorners_SkipHidden()
        {
            _rig = new TutorialOverlayTestRig();
            yield return ShowOn(new Rect(0f, 0f, Screen.width, Screen.height), TutorialOverlayTestRig.Step(), blocking: true);
            _rig.Overlay.SetSkipVisible(true);
            yield return null;

            Assert.That(_rig.Overlay.SkipButton.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator Resources_CreatedAtFirstShowNotAtCreate()
        {
            _rig = new TutorialOverlayTestRig();
            Assert.That(_rig.Overlay.HasCreatedResources, Is.False, "destroyed unshown, it must hold nothing to leak");

            yield return ShowOn(TutorialOverlayTestRig.CentredRect(Size), TutorialOverlayTestRig.Step());

            Assert.That(_rig.Overlay.HasCreatedResources, Is.True);
        }

        [UnityTest]
        public IEnumerator ShowAndHide_AfterOverlayDestroyed_DoNotThrow()
        {
            _rig = new TutorialOverlayTestRig();
            var overlay = _rig.Overlay;
            Object.DestroyImmediate(overlay.gameObject);
            yield return null;

            Assert.DoesNotThrow(() =>
            {
                overlay.Show(_rig.Present(TutorialOverlayTestRig.Step(), "play", blocking: true));
                overlay.SetSkipVisible(true);
                overlay.Hide();
            });
        }

        [UnityTest]
        public IEnumerator CentredMessage_DimsEverythingAndDoesNotBlock()
        {
            _rig = new TutorialOverlayTestRig();
            yield return null;
            _rig.Overlay.Show(_rig.Present(TutorialOverlayTestRig.Step(), targetId: null, blocking: false, text: "Welcome!"));
            yield return null;

            Assert.That(_rig.Overlay.Cutout.VisualHole.size, Is.EqualTo(Vector2.zero));
            Assert.That(_rig.Overlay.Cutout.Blocking, Is.False);
            Assert.That(_rig.Overlay.Bubble.gameObject.activeSelf, Is.True);
        }
    }
}
