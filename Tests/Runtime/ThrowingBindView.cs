using System;

namespace Sinkii09.UIFramework.Tests
{
    // A view whose binding always throws: a create that fails after the instance exists (so its cleanup unloads).
    internal sealed class ThrowingBindView : UIView<TestViewModel>
    {
        internal const string Message = "test: bind failed";

        protected override void BindViewModel(TestViewModel vm) => throw new InvalidOperationException(Message);
    }
}
