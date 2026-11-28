using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// Sequence (model-based) testing: runs random sequences of commands against a fresh system and a simple model,
    /// checking after every step. On failure the sequence shrinks to the fewest steps that still fail, and the
    /// message lists the steps that ran. For state machines, queues, pools, re-entrant services.
    /// </summary>
    public static class StatefulProperty
    {
        public const int DefaultSequences = 100;
        public const int DefaultMaxSteps = 30;

        public static void Check<TModel, TSystem>(Func<TModel> newModel, Func<TSystem> newSystem,
            Gen<StatefulCommand<TModel, TSystem>> command, int sequences = DefaultSequences, int maxSteps = DefaultMaxSteps,
            Action<TModel, TSystem> invariant = null,
            [CallerFilePath] string callerFile = "", [CallerMemberName] string callerMember = "")
        {
            if (newModel == null) throw new ArgumentNullException(nameof(newModel));
            if (newSystem == null) throw new ArgumentNullException(nameof(newSystem));
            if (command == null) throw new ArgumentNullException(nameof(command));
            Property.Run(Gen.ListOf(command, 1, maxSteps), steps => Execute(steps, newModel, newSystem, invariant),
                PropertySettings.Resolve(callerFile, callerMember, sequences), PropertySettings.TestName(callerFile, callerMember));
        }

        private static void Execute<TModel, TSystem>(IReadOnlyList<StatefulCommand<TModel, TSystem>> steps,
            Func<TModel> newModel, Func<TSystem> newSystem, Action<TModel, TSystem> invariant)
        {
            var model = newModel();
            var system = newSystem();
            var ran = new List<string>();
            try
            {
                for (var i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    if (!step.CanRun(model)) continue;
                    ran.Add(step.ToString());
                    try
                    {
                        step.Run(model, system);
                        step.Check(model, system);
                        invariant?.Invoke(model, system);
                    }
                    catch (Exception error) // Wrapped with the steps that ran, so the failure reads as a trace.
                    {
                        throw new StatefulStepFailedException(ran, error);
                    }
                }
            }
            finally
            {
                (system as IDisposable)?.Dispose();
            }
        }
    }
}
