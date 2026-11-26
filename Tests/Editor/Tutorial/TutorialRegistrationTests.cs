using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Calls the PRODUCTION registration method. The real branch is checked on the builder (the module needs the
    // whole scope to build); the PlayMode module tests cover it running.
    public class TutorialRegistrationTests
    {
        private UIFrameworkConfig _config;
        private TutorialConfig _tutorial;
        private TutorialCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<UIFrameworkConfig>();
            _tutorial = ScriptableObject.CreateInstance<TutorialConfig>();
            _catalog = ScriptableObject.CreateInstance<TutorialCatalog>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            Object.DestroyImmediate(_tutorial);
            Object.DestroyImmediate(_catalog);
            PlayerPrefs.DeleteKey("uifw.tests.tutorial.reducedMotion");
        }

        [Test]
        public void RegisterTutorial_NoConfig_ResolvesNullService()
        {
            var builder = new ContainerBuilder();
            UIFrameworkLifetimeScope.RegisterTutorial(builder, _config);

            using var container = builder.Build();
            Assert.IsInstanceOf<NullTutorialService>(container.Resolve<ITutorialService>());
        }

        [Test]
        public void RegisterTutorial_ConfigWithoutCatalog_WarnsAndResolvesNullService()
        {
            _config.Tutorial = _tutorial;
            var builder = new ContainerBuilder();
            LogAssert.Expect(LogType.Warning, new Regex("no Catalog"));
            UIFrameworkLifetimeScope.RegisterTutorial(builder, _config);

            using var container = builder.Build();
            Assert.IsInstanceOf<NullTutorialService>(container.Resolve<ITutorialService>());
        }

        [Test]
        public void RegisterTutorial_WithCatalog_RegistersModuleAndDefaultPorts()
        {
            _tutorial.Catalog = _catalog;
            _config.Tutorial = _tutorial;
            var builder = new ContainerBuilder();
            UIFrameworkLifetimeScope.RegisterTutorial(builder, _config);

            Assert.IsTrue(builder.Exists(typeof(TutorialModule)));
            Assert.IsTrue(builder.Exists(typeof(PassThroughTutorialTextResolver)));
            Assert.IsTrue(builder.Exists(typeof(NullTutorialAnalytics)));
            Assert.IsTrue(builder.Exists(typeof(PlayerPrefsTutorialProgressStore)));
        }

        [Test]
        public void RegisterTutorial_GamePortsRegisteredFirst_AreKept()
        {
            _tutorial.Catalog = _catalog;
            _config.Tutorial = _tutorial;
            var builder = new ContainerBuilder();
            builder.Register<ITutorialAnalytics, RecordingTutorialAnalytics>(Lifetime.Singleton);
            builder.Register<ITutorialProgressStore, MemoryTutorialProgressStore>(Lifetime.Singleton);
            UIFrameworkLifetimeScope.RegisterTutorial(builder, _config);

            Assert.IsFalse(builder.Exists(typeof(NullTutorialAnalytics)), "Register<TInterface, TImpl> must be seen");
            Assert.IsFalse(builder.Exists(typeof(PlayerPrefsTutorialProgressStore)));
        }

        [Test]
        public void RegisterTutorial_GameServiceRegisteredFirst_IsKept()
        {
            var builder = new ContainerBuilder();
            builder.Register<ITutorialService, NullTutorialService>(Lifetime.Singleton);
            _tutorial.Catalog = _catalog;
            _config.Tutorial = _tutorial;
            UIFrameworkLifetimeScope.RegisterTutorial(builder, _config);

            Assert.IsFalse(builder.Exists(typeof(TutorialModule)));
        }

        [Test]
        public void NullTutorialService_DefaultsMatchTheRealService()
        {
            var service = new NullTutorialService();
            Assert.IsTrue(service.Enabled);
            Assert.IsFalse(service.ReducedMotion);
        }

        [Test]
        public void TutorialPreferences_ReducedMotion_PersistsAcrossInstances()
        {
            const string key = "uifw.tests.tutorial.reducedMotion";
            var first = new TutorialPreferences(key);
            Assert.IsFalse(first.ReducedMotion);

            first.ReducedMotion = true;

            Assert.IsTrue(new TutorialPreferences(key).ReducedMotion);
        }
    }
}
