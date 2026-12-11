using System;
using System.Collections.Generic;
using Flummeri.Core.Library;
using Flummeri.Core.Session;
using Flummeri.Core.Storage;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class SessionStoreTests
    {
        private sealed class MemoryStore : IKeyValueStore
        {
            public Dictionary<string, string> Values { get; } = new Dictionary<string, string>();

            public string? Get(string key) => Values.TryGetValue(key, out var value) ? value : null;

            public void Set(string key, string value) => Values[key] = value;

            public void Remove(string key) => Values.Remove(key);
        }

        private static readonly SavedSession Saved = new SavedSession(
            new Uri("http://jellyfin.test:8096/"),
            new AuthSession("server-1", "user-1", "Viewer", "token-1"));

        [Test]
        public void A_saved_session_loads_back()
        {
            var store = new SessionStore(new MemoryStore());

            store.Save(Saved);

            Assert.That(store.Load(), Is.EqualTo(Saved));
        }

        [Test]
        public void Nothing_saved_or_cleared_means_signed_out()
        {
            var store = new SessionStore(new MemoryStore());
            Assert.That(store.Load(), Is.Null);

            store.Save(Saved);
            store.Clear();

            Assert.That(store.Load(), Is.Null);
        }

        [TestCase("not json")]
        [TestCase("{\"ServerUrl\":\"http://jellyfin.test\",\"UserId\":\"u\"}")]
        [TestCase("{\"ServerUrl\":\"nowhere\",\"ServerId\":\"s\",\"UserId\":\"u\",\"AccessToken\":\"t\"}")]
        public void An_unreadable_session_means_signed_out(string json)
        {
            var memory = new MemoryStore();
            memory.Set(SessionStore.SessionKey, json);

            Assert.That(new SessionStore(memory).Load(), Is.Null);
        }

        [Test]
        public void The_device_id_is_created_once_and_kept()
        {
            var memory = new MemoryStore();
            var calls = 0;
            Guid NewGuid()
            {
                calls++;
                return new Guid("00000000-0000-0000-0000-000000000001");
            }

            var first = new SessionStore(memory, NewGuid).GetOrCreateDeviceId();
            var second = new SessionStore(memory, NewGuid).GetOrCreateDeviceId();

            Assert.That(first, Is.EqualTo("00000000000000000000000000000001"));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(calls, Is.EqualTo(1));
        }
    }
}
