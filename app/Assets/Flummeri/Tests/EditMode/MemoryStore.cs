using System.Collections.Generic;
using Flummeri.Core.Storage;

namespace Flummeri.Core.Tests
{
    /// <summary>A settings store in a dictionary, for tests.</summary>
    internal sealed class MemoryStore : IKeyValueStore
    {
        public Dictionary<string, string> Values { get; } = new Dictionary<string, string>();

        public string? Get(string key) => Values.TryGetValue(key, out var value) ? value : null;

        public void Set(string key, string value) => Values[key] = value;

        public void Remove(string key) => Values.Remove(key);
    }
}
