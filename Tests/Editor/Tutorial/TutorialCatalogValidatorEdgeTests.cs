using NUnit.Framework;
using Sinkii09.UIFramework.Editor;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Validator rules a later edit could break silently: the prerequisite graph walk and the rarer field checks.
    public class TutorialCatalogValidatorEdgeTests
    {
        private TutorialHarness _h;

        [SetUp]
        public void SetUp() => _h = new TutorialHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        private TutorialDefinition Tutorial(string id) =>
            _h.AddTutorial(id, "go", TutorialSteps.Tap("s0", safe: true));

        private TutorialValidationReport Validate() => TutorialCatalogValidator.Validate(_h.Catalog);

        [Test]
        public void Validate_SelfPrerequisite_ReportsACycle()
        {
            Tutorial("a").Prerequisites.Add("a");

            var report = Validate();

            Assert.AreEqual(1, report.Errors.Count, report.ToString());
            StringAssert.Contains("a -> a", report.Errors[0].Message);
        }

        [Test]
        public void Validate_DiamondPrerequisites_IsNotACycle()
        {
            Tutorial("root");
            Tutorial("left").Prerequisites.Add("root");
            Tutorial("right").Prerequisites.Add("root");
            var top = Tutorial("top");
            top.Prerequisites.Add("left");
            top.Prerequisites.Add("right");

            Assert.AreEqual(0, Validate().Issues.Count, Validate().ToString());
        }

        [Test]
        public void Validate_NullPrerequisiteEntry_ErrorsWithoutThrowing()
        {
            Tutorial("a").Prerequisites.Add(null);

            var report = Validate();

            Assert.AreEqual(1, report.Errors.Count, report.ToString());
            StringAssert.Contains("not in the catalog", report.Errors[0].Message);
        }

        [Test]
        public void Validate_PredicateWithoutCompleteId_Errors()
        {
            var step = TutorialSteps.OnPredicate("s0", null);
            step.IsSafeResume = true;
            _h.AddTutorial("t", "go", step);

            var report = Validate();

            Assert.AreEqual(1, report.Errors.Count, report.ToString());
            StringAssert.Contains("CompleteOn Predicate needs a CompleteId", report.Errors[0].Message);
        }

        [Test]
        public void Validate_NullHintRung_Errors()
        {
            _h.AddHint("lesson", 0, TutorialSteps.Tap("r0"), null);

            var report = Validate();

            Assert.AreEqual(1, report.Errors.Count, report.ToString());
            StringAssert.Contains("Empty rung", report.Errors[0].Message);
        }

        // QA W3: a blocking dim lets only taps on the target through, so these steps can only be left by skip.
        [Test]
        public void Validate_BlockingDragStep_Warns()
        {
            var step = TutorialSteps.Tap("s0", "piece", safe: true, blocking: true);
            step.Hand = TutorialHandMode.Drag;
            step.HandPath.Add(new TutorialHandPoint { TargetId = "slot" });
            _h.AddTutorial("t", "go", step);

            var report = Validate();

            Assert.AreEqual(0, report.Errors.Count, report.ToString());
            Assert.AreEqual(1, report.Warnings.Count, report.ToString());
            StringAssert.Contains("IDropHandler", report.Warnings[0].Message);
        }

        [TestCase(TutorialCompleteOn.Signal)]
        [TestCase(TutorialCompleteOn.Predicate)]
        public void Validate_BlockingStepCompletedOffTarget_Warns(TutorialCompleteOn completeOn)
        {
            var step = TutorialSteps.Tap("s0", "shop", safe: true, blocking: true);
            step.CompleteOn = completeOn;
            step.CompleteId = "bought";
            _h.AddTutorial("t", "go", step);

            var report = Validate();

            Assert.AreEqual(0, report.Errors.Count, report.ToString());
            Assert.AreEqual(1, report.Warnings.Count, report.ToString());
            StringAssert.Contains("must follow from that tap", report.Warnings[0].Message);
        }
    }
}
