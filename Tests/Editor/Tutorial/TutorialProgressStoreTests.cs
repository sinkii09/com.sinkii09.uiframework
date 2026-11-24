using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // The JsonUtility codec and the PlayerPrefs store (a test-only key, deleted after each test).
    public class TutorialProgressStoreTests
    {
        private const string TestKey = "uifw.tutorial.progress.tests";
        private PlayerPrefsTutorialProgressStore _store;

        [SetUp]
        public void SetUp()
        {
            _store = new PlayerPrefsTutorialProgressStore(TestKey);
            _store.DeleteForTests();
        }

        [TearDown]
        public void TearDown() => _store.DeleteForTests();

        private static TutorialProgress Sample()
        {
            var progress = new TutorialProgress();
            progress.Completed.Add("intro");
            progress.Active.Add(new TutorialActiveRun { TutorialId = "shop", DefVersion = 3, SafeStepId = "s2" });
            progress.HintShows.Add(new TutorialHintCount { LessonId = "level-1", Count = 2 });
            return progress;
        }

        [Test]
        public void Codec_RoundTrip_KeepsEveryField()
        {
            Assert.IsTrue(TutorialProgressCodec.TryDecode(TutorialProgressCodec.Encode(Sample()), out var back, out _));

            CollectionAssert.AreEqual(new[] { "intro" }, back.Completed);
            Assert.AreEqual("shop", back.Active[0].TutorialId);
            Assert.AreEqual(3, back.Active[0].DefVersion);
            Assert.AreEqual("s2", back.Active[0].SafeStepId);
            Assert.AreEqual(2, back.HintShows[0].Count);
        }

        [TestCase("")]
        [TestCase("not json {")]
        [TestCase("{\"SchemaVersion\":99}")]
        public void Codec_BadText_Fails(string json)
        {
            Assert.IsFalse(TutorialProgressCodec.TryDecode(json, out var progress, out string error));
            Assert.IsNull(progress);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Store_NothingSaved_LoadsFresh()
        {
            var progress = _store.Load();

            Assert.AreEqual(TutorialProgress.CurrentSchemaVersion, progress.SchemaVersion);
            Assert.IsEmpty(progress.Completed);
        }

        [Test]
        public void Store_SaveThenLoad_RoundTrips()
        {
            _store.Save(Sample());

            var progress = new PlayerPrefsTutorialProgressStore(TestKey).Load();

            CollectionAssert.AreEqual(new[] { "intro" }, progress.Completed);
            Assert.AreEqual("s2", progress.Active[0].SafeStepId);
        }

        [Test]
        public void Store_CorruptValue_LoadsFreshAndLogsError()
        {
            PlayerPrefs.SetString(TestKey, "{{{ broken");
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("unreadable"));

            var progress = _store.Load();

            Assert.IsEmpty(progress.Completed);
        }

        [Test]
        public void Store_NewerSchemaOnDisk_IsNotOverwritten()
        {
            const string newer = "{\"SchemaVersion\":99}";
            PlayerPrefs.SetString(TestKey, newer);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("newer build"));

            _store.Load();
            _store.Save(Sample());

            Assert.AreEqual(newer, PlayerPrefs.GetString(TestKey));
        }

        [Test]
        public void Book_NullListsInSave_AreTreatedAsEmpty()
        {
            var store = new MemoryTutorialProgressStore
            {
                Json = "{\"SchemaVersion\":1,\"Active\":[{\"TutorialId\":\"\"}]}",
            };
            var book = new TutorialProgressBook(store, null);

            book.Load();

            Assert.IsNotNull(book.Data.Completed);
            Assert.IsEmpty(book.Data.Active, "A resume entry without an id is dropped.");
        }
    }
}
