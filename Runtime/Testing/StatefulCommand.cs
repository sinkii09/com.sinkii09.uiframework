namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// One step of a sequence test: it acts on the real system and updates the simple model the same way.
    /// Instances are reused across sequences, so keep them immutable (parameters set in the constructor).
    /// </summary>
    public abstract class StatefulCommand<TModel, TSystem>
    {
        /// <summary>False skips the step (e.g. "Hide" when nothing is shown). Re-checked while shrinking.</summary>
        public virtual bool CanRun(TModel model) => true;

        /// <summary>Do the action on <paramref name="system"/> and apply the expected effect to <paramref name="model"/>.</summary>
        public abstract void Run(TModel model, TSystem system);

        /// <summary>Assert the system agrees with the model after this step. Throw (NUnit Assert) on mismatch.</summary>
        public virtual void Check(TModel model, TSystem system) { }

        /// <summary>Shown in the failure trace; override to include parameters.</summary>
        public override string ToString() => GetType().Name;
    }
}
