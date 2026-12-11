using System;
using Flummeri.Core.Library;
using Flummeri.Core.Storage;
using Newtonsoft.Json;

namespace Flummeri.Core.Session
{
    /// <summary>
    /// Keeps the signed-in session and this install's device id on the device.
    /// A saved session that can't be read is treated as signed out, never as
    /// an error: the user just signs in again.
    /// </summary>
    public sealed class SessionStore
    {
        internal const string SessionKey = "flummeri.session";
        internal const string DeviceIdKey = "flummeri.deviceId";

        private readonly IKeyValueStore _store;
        private readonly Func<Guid> _newGuid;

        public SessionStore(IKeyValueStore store, Func<Guid>? newGuid = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _newGuid = newGuid ?? Guid.NewGuid;
        }

        /// <summary>
        /// A stable id for this install. Jellyfin keeps one token per device
        /// id, so it must survive restarts.
        /// </summary>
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

        public SavedSession? Load()
        {
            var json = _store.Get(SessionKey);
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                var dto = JsonConvert.DeserializeObject<SessionDto>(json!);
                if (dto == null
                    || !Uri.TryCreate(dto.ServerUrl, UriKind.Absolute, out var url)
                    || string.IsNullOrEmpty(dto.ServerId)
                    || string.IsNullOrEmpty(dto.UserId)
                    || string.IsNullOrEmpty(dto.AccessToken))
                {
                    return null;
                }

                return new SavedSession(url, new AuthSession(dto.ServerId!, dto.UserId!, dto.UserName ?? string.Empty, dto.AccessToken!));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public void Save(SavedSession saved)
        {
            var dto = new SessionDto
            {
                ServerUrl = saved.ServerUrl.AbsoluteUri,
                ServerId = saved.Session.ServerId,
                UserId = saved.Session.UserId,
                UserName = saved.Session.UserName,
                AccessToken = saved.Session.AccessToken,
            };
            _store.Set(SessionKey, JsonConvert.SerializeObject(dto));
        }

        public void Clear() => _store.Remove(SessionKey);

        private sealed class SessionDto
        {
            public string? ServerUrl { get; set; }

            public string? ServerId { get; set; }

            public string? UserId { get; set; }

            public string? UserName { get; set; }

            public string? AccessToken { get; set; }
        }
    }
}
