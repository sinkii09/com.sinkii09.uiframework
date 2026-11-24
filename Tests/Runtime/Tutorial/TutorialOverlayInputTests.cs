using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Sinkii09.UIFramework.Tests
{
    // Real mouse input through the Input System test fixture and the uGUI input module. The rig (and the
    // overlay's InputAction) is built inside each test, after base.Setup(), so nothing binds to the real devices.
    public class TutorialOverlayInputTests : InputTestFixture
    {
        private static readonly Vector2 Size = new(160f, 100f);
        private TutorialOverlayTestRig _rig;
        private Mouse _mouse;
        private int _clicks;

        public override void TearDown()
        {
            _rig?.DestroyAll();
            _rig = null;
            base.TearDown();
        }

        private IEnumerator ShowBlockingStep()
        {
            // NUnit reuses one fixture instance for every test in the class.
            _clicks = 0;
            _mouse = InputSystem.AddDevice<Mouse>();
            _rig = new TutorialOverlayTestRig(withInputModule: true);
            Button button = _rig.AddButton(_rig.Screen100, "play", TutorialOverlayTestRig.CentredRect(Size));
            button.onClick.AddListener(() => _clicks++);
            yield return null;
            _rig.Overlay.Show(_rig.Present(TutorialOverlayTestRig.Step(), "play", blocking: true));
            yield return null;
        }

        private IEnumerator PressAt(Vector2 at)
        {
            Set(_mouse.position, at);
            yield return null;
            Press(_mouse.leftButton);
            // Observed with Input System 1.19 in PlayMode: a fixture mouse press performs on the next frame.
            yield return null;
            yield return null;
        }

        private IEnumerator ReleaseAt(Vector2 at)
        {
            Set(_mouse.position, at);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        private static Vector2 Centre => TutorialOverlayTestRig.ScreenSize * 0.5f;

        [UnityTest]
        public IEnumerator ClickInsideHole_TapCountsOnReleaseAndButtonClicks()
        {
            yield return ShowBlockingStep();

            yield return PressAt(Centre);
            Assert.That(_rig.TapCount, Is.EqualTo(0), "a press alone is not a tap");

            yield return ReleaseAt(Centre);
            Assert.That(_rig.TapCount, Is.EqualTo(1));
            Assert.That(_rig.LastTapOnTarget, Is.True);
            Assert.That(_clicks, Is.EqualTo(1), "the tap reached the game's button");
        }

        [UnityTest]
        public IEnumerator ClickOutsideHole_BlockedAndNotOnTarget()
        {
            yield return ShowBlockingStep();
            _rig.AddButton(_rig.Screen100, "other", new Rect(0f, 0f, 80f, 80f))
                .onClick.AddListener(() => _clicks += 100);

            yield return PressAt(new Vector2(40f, 40f));
            yield return ReleaseAt(new Vector2(40f, 40f));

            Assert.That(_rig.TapCount, Is.EqualTo(1));
            Assert.That(_rig.LastTapOnTarget, Is.False);
            Assert.That(_clicks, Is.EqualTo(0), "the dim swallowed the click");
        }

        [UnityTest]
        public IEnumerator PressInsideReleaseOutside_NotATapOnTarget()
        {
            yield return ShowBlockingStep();

            yield return PressAt(Centre);
            yield return ReleaseAt(new Vector2(30f, 30f));

            Assert.That(_rig.TapCount, Is.EqualTo(1), "a tap off the target (a hint's 'tap anywhere' ends on it)");
            Assert.That(_rig.LastTapOnTarget, Is.False);
            Assert.That(_clicks, Is.EqualTo(0), "uGUI cancels the click on a drag-off too");
        }

        [UnityTest]
        public IEnumerator SkipButton_SkipsAndIsNotATap()
        {
            yield return ShowBlockingStep();
            _rig.Overlay.SetSkipVisible(true);
            yield return null;
            Assert.That(TutorialScreenRects.TryGetUi(_rig.Overlay.SkipButton, out var skip), Is.True);

            yield return PressAt(skip.center);
            yield return ReleaseAt(skip.center);

            Assert.That(_rig.SkipCount, Is.EqualTo(1));
            Assert.That(_rig.TapCount, Is.EqualTo(0));
        }

        // The press belonged to the previous step: the next step must not count its release.
        [UnityTest]
        public IEnumerator PressHeldAcrossStepChange_NotCountedForTheNextStep()
        {
            yield return ShowBlockingStep();

            yield return PressAt(Centre);
            _rig.Overlay.Hide();
            _rig.Overlay.Show(_rig.Present(TutorialOverlayTestRig.Step(), "play", blocking: true));
            yield return null;
            yield return ReleaseAt(Centre);

            Assert.That(_rig.TapCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator HideWhilePressed_ReleaseIsNotATap()
        {
            yield return ShowBlockingStep();

            yield return PressAt(Centre);
            _rig.Overlay.Hide();
            yield return ReleaseAt(Centre);

            Assert.That(_rig.TapCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator PressBeforeShow_ReleaseAfterShow_NotCounted()
        {
            _mouse = InputSystem.AddDevice<Mouse>();
            _rig = new TutorialOverlayTestRig(withInputModule: true);
            _rig.AddButton(_rig.Screen100, "play", TutorialOverlayTestRig.CentredRect(Size));
            yield return null;

            yield return PressAt(Centre);
            _rig.Overlay.Show(_rig.Present(TutorialOverlayTestRig.Step(), "play", blocking: true));
            yield return null;
            yield return ReleaseAt(Centre);

            Assert.That(_rig.TapCount, Is.EqualTo(0));
        }
    }
}
