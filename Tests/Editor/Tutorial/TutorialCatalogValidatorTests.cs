using System.Collections.Generic;
using NUnit.Framework;
using Sinkii09.UIFramework.Editor;
using UnityEngine;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // One test per rule, plus a clean catalog with no issues.
    public class TutorialCatalogValidatorTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        private static readonly string[] Anchors = { "shop", "play" };

        private TutorialValidationReport Validate(ICollection<string> anchors = null) =>
            TutorialCatalogValidator.Validate(_h.Catalog, anchors ?? Anchors);

        private static void AssertOneError(TutorialValidationReport report, string fragment)
        {
            Assert.AreEqual(1, report.Errors.Count, report.ToString());
            StringAssert.Contains(fragment, report.Errors[0].Message);
        }

        private TutorialDefinition Clean(string id = "t", string trigger = "go") =>
            _h.AddTutorial(id, trigger, TutorialSteps.Tap("s0", "shop", safe: true, blocking: true),
                           TutorialSteps.OnSignal("s1", "bought"));

        [Test]
        public void Validate_CleanCatalog_HasNoIssues()
        {
            Clean();
            _h.AddHint("level1", 3, TutorialSteps.Tap("r0", "play"));

            var report = Validate();

            Assert.AreEqual(0, report.Issues.Count, report.ToString());
        }

        [Test]
        public void Validate_DuplicateTutorialId_Errors()
        {
            Clean();
            Clean();
            AssertOneError(Validate(), "Duplicate tutorial id");
        }

        [Test]
        public void Validate_EmptyTutorialEntry_Errors()
        {
            Clean();
            _h.Catalog.Tutorials.Add(null);
            AssertOneError(Validate(), "Empty entry");
        }

        [Test]
        public void Validate_FirstStepNotSafe_Errors()
        {
            _h.AddTutorial("t", "go", TutorialSteps.Tap("s0"));
            AssertOneError(Validate(), "must be IsSafeResume");
        }

        [Test]
        public void Validate_NoSteps_Errors()
        {
            _h.AddTutorial("t", "go");
            AssertOneError(Validate(), "No steps");
        }

        [Test]
        public void Validate_DuplicateStepId_Errors()
        {
            _h.AddTutorial("t", "go", TutorialSteps.Tap("s0", safe: true), TutorialSteps.Tap("s0"));
            AssertOneError(Validate(), "Duplicate step id");
        }

        [Test]
        public void Validate_BlockingWithoutDim_Errors()
        {
            var step = TutorialSteps.Tap("s0", "shop", safe: true, blocking: true);
            step.Dim = false;
            _h.AddTutorial("t", "go", step);
            AssertOneError(Validate(), "Blocking needs Dim");
        }

        [Test]
        public void Validate_BlockingWithoutTarget_Errors()
        {
            _h.AddTutorial("t", "go", TutorialSteps.Tap("s0", safe: true, blocking: true));
            AssertOneError(Validate(), "Blocking needs a TargetId");
        }

        [Test]
        public void Validate_SignalWithoutCompleteId_Errors()
        {
            _h.AddTutorial("t", "go", TutorialSteps.OnSignal("s0", null, safe: true));
            AssertOneError(Validate(), "CompleteOn Signal needs a CompleteId");
        }

        [Test]
        public void Validate_TimerWithoutSeconds_Errors()
        {
            _h.AddTutorial("t", "go", TutorialSteps.Timer("s0", 0f, safe: true));
            AssertOneError(Validate(), "Seconds > 0");
        }

        [Test]
        public void Validate_UnknownTargetFallbackAndHandPoint_ErrorEach()
        {
            var step = TutorialSteps.Tap("s0", "nope", safe: true);
            step.FallbackTargetId = "gone";
            step.Hand = TutorialHandMode.Drag;
            step.HandPath.Add(new TutorialHandPoint { TargetId = "missing" });
            _h.AddTutorial("t", "go", step);

            Assert.AreEqual(3, Validate().Errors.Count);
        }

        [Test]
        public void Validate_NoKnownTargets_SkipsTargetCheck()
        {
            _h.AddTutorial("t", "go", TutorialSteps.Tap("s0", "anything", safe: true));
            Assert.AreEqual(0, TutorialCatalogValidator.Validate(_h.Catalog).Issues.Count);
        }

        [Test]
        public void Validate_UnknownPrerequisite_Errors()
        {
            Clean().Prerequisites.Add("ghost");
            AssertOneError(Validate(), "Prerequisite 'ghost'");
        }

        [Test]
        public void Validate_PrerequisiteCycle_ErrorsOnce()
        {
            Clean("a").Prerequisites.Add("b");
            Clean("b").Prerequisites.Add("c");
            Clean("c").Prerequisites.Add("a");
            AssertOneError(Validate(), "Prerequisite cycle");
        }

        [Test]
        public void Validate_NoTrigger_Warns()
        {
            Clean(trigger: null);
            var report = Validate();
            Assert.AreEqual(0, report.Errors.Count);
            Assert.AreEqual(1, report.Warnings.Count);
        }

        [Test]
        public void Validate_HintDuplicateLessonAndNoRungs_Error()
        {
            _h.AddHint("level1", 0, TutorialSteps.Tap("r0"));
            _h.AddHint("level1", 0);
            Assert.AreEqual(2, Validate().Errors.Count, "duplicate lesson + no rungs");
        }

        [Test]
        public void ValidateConfig_NoMaterialNoCatalog_ErrorsAndWarnsForHand()
        {
            var config = _h.Create<TutorialConfig>();
            config.CutoutMaterial = null; // Reset() may assign the package material in the Editor

            var report = TutorialCatalogValidator.ValidateConfig(config);

            Assert.AreEqual(2, report.Errors.Count, report.ToString());
            Assert.AreEqual(1, report.Warnings.Count);
        }

        [Test]
        public void PackageMaterial_LoadsFromTheDefaultPath()
        {
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(TutorialConfig.DefaultMaterialPath);
            Assert.IsNotNull(material, "the shipped TutorialCutout.mat must exist at the path Reset() assigns");
            Assert.AreEqual("UIFramework/UI/Tutorial Cutout", material.shader.name);
        }
    }
}
