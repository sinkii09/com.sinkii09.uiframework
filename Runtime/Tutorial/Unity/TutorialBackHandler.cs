using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Sinkii09.UIFramework
{
    // Back during a blocking step skips the tutorial, like the skip button. Registered only while such a step
    // shows: the router calls the single highest-priority handler and never falls through, so a handler held
    // longer would swallow every Back press. A game handler registered earlier at int.MaxValue wins the tie.
    internal sealed class TutorialBackHandler : IBackButtonHandler
    {
        private readonly Action _skip;

        public TutorialBackHandler(Action skip) => _skip = skip ?? throw new ArgumentNullException(nameof(skip));

        public int Priority => int.MaxValue;

        // Synchronous on purpose: the router drops presses until the returned task completes.
        public UniTask HandleBackAsync(CancellationToken ct = default)
        {
            _skip();
            return UniTask.CompletedTask;
        }
    }
}
