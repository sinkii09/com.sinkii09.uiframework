using System;

namespace Sinkii09.UIFramework.Tests
{
    // A view whose next reset throws once: a cached re-create that fails inside UIViewFactory's FactoryReset.
    internal sealed class ThrowingCleanupView : UIView<TestViewModel>
    {
        internal const string Message = "test: cleanup failed";

        internal bool ThrowOnNextCleanup { get; set; }

        protected override void BindViewModel(TestViewModel vm) { }

        protected override void Cleanup()
        {
            if (ThrowOnNextCleanup)
            {
                ThrowOnNextCleanup = false;
                throw new InvalidOperationException(Message);
            }

            base.Cleanup();
        }
    }
}
