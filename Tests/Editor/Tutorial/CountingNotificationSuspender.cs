using System;

namespace Sinkii09.UIFramework.Tests.Editor
{
    internal sealed class CountingNotificationSuspender : INotificationSuspender
    {
        public int Active;
        public int Taken;
        public int Disposals;

        public IDisposable Suspend(string reason)
        {
            Active++;
            Taken++;
            return new Token(this);
        }

        private sealed class Token : IDisposable
        {
            private CountingNotificationSuspender _owner;

            public Token(CountingNotificationSuspender owner) => _owner = owner;

            public void Dispose()
            {
                if (_owner == null) return;
                _owner.Active--;
                _owner.Disposals++;
                _owner = null;
            }
        }
    }
}
