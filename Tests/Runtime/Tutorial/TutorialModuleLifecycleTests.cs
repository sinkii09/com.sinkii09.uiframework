using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sinkii09.UIFramework.Tests
{
    // Progress flushes on the app lifecycle, and a module that cannot build its overlay goes inert, never throws.
    public class TutorialModuleLifecycleTests
    {
        private TutorialModuleTestFixture _f;

        [SetUp]
        public void SetUp() => _f = new TutorialModuleTestFixture();

        [TearDown]
        public void TearDown() => _f.Destroy();

        [UnityTest]
        public IEnumerator Lifecycle_PauseHiddenQuit_EachCommitAndResumeDoesNot()
        {
            _f.NewModule();
            yield return null;
            int before = _f.Store.Saves;

            _f.Signals.SendMessage("OnApplicationPause", true);
            _f.Signals.SendMessage("OnApplicationPause", false);
            _f.Signals.RaiseHidden();
            _f.Signals.SendMessage("OnApplicationQuit");

            Assert.AreEqual(before + 3, _f.Store.Saves);
        }

        [UnityTest]
        public IEnumerator Dispose_Built_CommitsProgress()
        {
            var module = _f.NewModule();
            yield return null;
            int before = _f.Store.Saves;

            module.Dispose();

            Assert.AreEqual(before + 1, _f.Store.Saves);
        }

        [UnityTest]
        public IEnumerator Initialize_NonOverlayRoot_IsInertAndCallsDoNotThrow()
        {
            // WorldSpace, not ScreenSpaceCamera: a camera-less ScreenSpaceCamera canvas breaks the CLI test status.
            _f.Rig.UiRoot.renderMode = RenderMode.WorldSpace;
            LogAssert.Expect(LogType.Error, new Regex("must be Screen Space - Overlay"));
            var module = _f.NewModule();
            yield return null;

            Assert.IsNull(module.Overlay);
            Assert.DoesNotThrow(() =>
            {
                module.Signal("go");
                module.Tick();
                module.SkipActive();
            });
            Assert.IsTrue(module.Enabled);
        }

        [UnityTest]
        public IEnumerator Initialize_MissingScreenLayer_IsInert()
        {
            LogAssert.Expect(LogType.Error, new Regex("Screen is not assigned"));
            var module = _f.NewModule(new UIRootLayerRefs());
            yield return null;

            Assert.IsNull(module.Overlay);
            module.ReducedMotion = true;
            Assert.IsTrue(module.ReducedMotion, "inert still owns the setting");
        }
    }
}
