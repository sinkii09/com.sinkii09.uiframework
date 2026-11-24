using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework.Tests.Editor
{
    // Valid(id) makes the id valid for any key; Valid(id, key) only for that key.
    internal sealed class FakeTargetProbe : ITutorialTargetProbe
    {
        private readonly HashSet<string> _valid = new();
        public bool Throw;
        // Lets a test play game code that calls back into the service from inside a probe.
        public Action OnProbe;

        public void Valid(string id, string key = null) => _valid.Add(key == null ? id : id + "|" + key);
        public void Invalid(string id, string key = null) => _valid.Remove(key == null ? id : id + "|" + key);

        public bool IsValid(string targetId, string dataKey)
        {
            OnProbe?.Invoke();
            if (Throw) throw new InvalidOperationException("probe boom");
            return _valid.Contains(targetId) || (dataKey != null && _valid.Contains(targetId + "|" + dataKey));
        }
    }
}
