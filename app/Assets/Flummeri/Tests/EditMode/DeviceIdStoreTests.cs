using System;
using Flummeri.Core.Session;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class DeviceIdStoreTests
    {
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

            var first = new DeviceIdStore(memory, NewGuid).GetOrCreateDeviceId();
            var second = new DeviceIdStore(memory, NewGuid).GetOrCreateDeviceId();

            Assert.That(first, Is.EqualTo("00000000000000000000000000000001"));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(calls, Is.EqualTo(1));
        }
    }
}
