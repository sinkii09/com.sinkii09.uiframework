using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;
using VContainer;
using VContainer.Unity;

namespace Sinkii09.UIFramework.Tests
{
    // The router must be resolvable as itself: it is the only way a game or module can register a handler.
    public class BackButtonRegistrationTests
    {
        private sealed class ManualBackSource : IBackButtonSource
        {
            public readonly Subject<Unit> Back = new();
            public Observable<Unit> OnBack => Back;
        }

        private sealed class CountingHandler : IBackButtonHandler
        {
            public int Calls;
            public int Priority => 0;

            public UniTask HandleBackAsync(CancellationToken ct = default)
            {
                Calls++;
                return UniTask.CompletedTask;
            }
        }

        [Test]
        public void RegisterBackButton_RouterResolvesAsSelf_AndIsTheInitializedEntryPoint()
        {
            var source = new ManualBackSource();
            var builder = new ContainerBuilder();
            UIFrameworkLifetimeScope.RegisterBackButton(builder);
            // Last-wins: the test drives Back by hand instead of the keyboard.
            builder.RegisterInstance<IBackButtonSource>(source);

            using var container = builder.Build();
            var router = container.Resolve<BackButtonRouter>();
            var handler = new CountingHandler();
            router.Register(handler);

            source.Back.OnNext(Unit.Default);

            // Only an initialized router (the entry point's Initialize subscribed to the source) reaches the handler.
            Assert.AreEqual(1, handler.Calls);
        }
    }
}
