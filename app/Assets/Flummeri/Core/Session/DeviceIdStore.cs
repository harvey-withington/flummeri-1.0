using System;
using Flummeri.Core.Storage;

namespace Flummeri.Core.Session
{
    /// <summary>
    /// Keeps this install's device id on the device. Jellyfin keeps one token
    /// per device id, so it must survive restarts. (The servers and the users
    /// signed in to them are kept by <see cref="Servers.ServerDirectory"/>.)
    /// </summary>
    public sealed class DeviceIdStore
    {
        internal const string DeviceIdKey = "flummeri.deviceId";

        private readonly IKeyValueStore _store;
        private readonly Func<Guid> _newGuid;

        public DeviceIdStore(IKeyValueStore store, Func<Guid>? newGuid = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _newGuid = newGuid ?? Guid.NewGuid;
        }

        /// <summary>A stable id for this install, made the first time it's asked for.</summary>
        public string GetOrCreateDeviceId()
        {
            var existing = _store.Get(DeviceIdKey);
            if (!string.IsNullOrWhiteSpace(existing))
            {
                return existing!;
            }

            var created = _newGuid().ToString("N");
            _store.Set(DeviceIdKey, created);
            return created;
        }
    }
}
