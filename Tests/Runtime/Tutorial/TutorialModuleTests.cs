using System.Collections;
using NUnit.Framework;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sinkii09.UIFramework.Tests
{
    // The module end to end: config → overlay over the real layers → engine ticked by hand → Back and toasts.
    public class TutorialModuleTests
    {
        private TutorialModuleTestFixture _f;

        [SetUp]
        public void SetUp() => _f = new TutorialModuleTestFixture();

        [TearDown]
        public void TearDown() => _f.Destroy();

        [UnityTest]
        public IEnumerator Signal_BlockingStep_ShowsOverlayHoldsToastsAndRoutesBack()
        {
            var module = _f.NewModule();
            yield return _f.StartBlockingStep();

            Assert.IsTrue(module.Overlay.IsShown);
            Assert.AreEqual("module.first", module.ActiveTutorialId);
            Assert.AreEqual(1, _f.Suspender.Active);

            _f.Back.Back.OnNext(Unit.Default);
            yield return _f.TickUntil(() => module.ActiveTutorialId == null);

            Assert.IsNull(module.ActiveTutorialId);
            Assert.IsTrue(module.IsCompleted("module.first"), "Back skips, and a skip saves like a finish");
            Assert.IsFalse(module.Hooks.IsBackRegistered);
            Assert.AreEqual(0, _f.Suspender.Active);
        }

        [UnityTest]
        public IEnumerator Signal_BeforeInitialize_BuildsAndRuns()
        {
            var module = _f.NewModule(initialize: false);
            yield return _f.StartBlockingStep();

            Assert.IsNotNull(module.Overlay, "the first call builds the module");
            Assert.AreEqual("module.first", module.ActiveTutorialId);

            module.Initialize();
            Assert.AreEqual(1, Object.FindObjectsByType<TutorialOverlayRoot>(FindObjectsInactive.Include).Length,
                            "Initialize after a call must not build a second overlay");
        }

        [UnityTest]
        public IEnumerator Dispose_WhileBlocking_DestroysOverlayReleasesHoldsAndStaysInert()
        {
            var module = _f.NewModule();
            yield return _f.StartBlockingStep();
            var overlayObject = module.Overlay.gameObject;

            module.Dispose();
            yield return null;

            Assert.IsTrue(overlayObject == null);
            Assert.AreEqual(0, _f.Suspender.Active);
            Assert.IsFalse(module.Hooks.IsBackRegistered);
            module.Signal("go");
            module.Tick();
            Assert.IsNull(module.Overlay, "a call after Dispose must not rebuild the overlay");
            Assert.IsNull(module.ActiveTutorialId);
        }

        [UnityTest]
        public IEnumerator ReducedMotion_Set_AppliesToOverlayAndPersists()
        {
            var module = _f.NewModule();
            yield return null;

            module.ReducedMotion = true;

            Assert.IsTrue(module.Overlay.ReducedMotion);
            Assert.AreEqual(1, PlayerPrefs.GetInt(TutorialModuleTestFixture.ReducedMotionKey, 0));
        }
    }
}
