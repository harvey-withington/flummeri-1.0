using System;
using System.Collections.Generic;
using System.Linq;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Storage;
using Newtonsoft.Json;

namespace Flummeri.Core.Servers
{
    /// <summary>
    /// The servers the user has connected to, kept on the device: each with
    /// its addresses and the user signed in to it, and which one is open.
    /// Servers are known by Jellyfin's id, so the same server reached at a
    /// home address and a Tailscale one is one server with two addresses.
    /// A list that can't be read is treated as empty, never as an error.
    /// </summary>
    public sealed class ServerDirectory
    {
        internal const string ServersKey = "flummeri.servers";

        // Before several servers, one signed-in session was kept here; it's moved over once.
        internal const string LegacySessionKey = "flummeri.session";

        private readonly IKeyValueStore _store;
        private List<SavedServer> _servers;
        private string? _currentId;

        public ServerDirectory(IKeyValueStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            (_servers, _currentId) = Read();
            if (MoveLegacySession())
            {
                Write();
            }
        }

        /// <summary>Raised after any change.</summary>
        public event Action? Changed;

        /// <summary>In the order they were added.</summary>
        public IReadOnlyList<SavedServer> Servers => _servers;

        /// <summary>The server the app opens, if it has one.</summary>
        public SavedServer? Current => _currentId == null ? null : Find(_currentId);

        public SavedServer? Find(string serverId) => _servers.FirstOrDefault(s => JellyfinIds.Same(s.Id, serverId));

        public SavedServer? FindByAddress(Uri address) => _servers.FirstOrDefault(s => s.Addresses.Any(a => SameAddress(a, address)));

        /// <summary>
        /// The server answered at <paramref name="address"/>: adds it, or adds
        /// the address to the one already known. A <paramref name="preferred"/>
        /// address (one just used) goes first; another (one found answering)
        /// goes last if it's new.
        /// </summary>
        public SavedServer Remember(ServerInfo info, Uri address, bool preferred = true)
        {
            var known = Find(info.Id);
            var name = string.IsNullOrWhiteSpace(info.Name) ? known?.Name ?? address.Host : info.Name;
            var others = known?.Addresses.Where(a => !SameAddress(a, address)) ?? Enumerable.Empty<Uri>();
            var addresses = preferred || known == null
                ? new[] { address }.Concat(others).ToArray()
                : known.Addresses.Any(a => SameAddress(a, address)) ? known.Addresses.ToArray() : others.Append(address).ToArray();
            if (known != null && known.Name == name && known.Addresses.SequenceEqual(addresses))
            {
                return known;
            }

            var server = new SavedServer(known?.Id ?? info.Id, name, addresses, known?.Session);
            Replace(known, server);
            return server;
        }

        /// <summary>The user signed in: keeps the session and makes this the open server.</summary>
        public void SignIn(string serverId, AuthSession session)
        {
            var server = Require(serverId);
            _currentId = server.Id;
            Replace(server, server with { Session = session });
        }

        /// <summary>Forgets the user's session on this server; the server stays on the list.</summary>
        public void SignOut(string serverId)
        {
            var server = Require(serverId);
            Replace(server, server with { Session = null });
        }

        public void Remove(string serverId)
        {
            var server = Require(serverId);
            _servers.Remove(server);
            if (_currentId != null && JellyfinIds.Same(_currentId, server.Id))
            {
                _currentId = null;
            }

            Save();
        }

        /// <summary>Which server the app opens at launch; null opens the server list.</summary>
        public void SetCurrent(string? serverId)
        {
            _currentId = serverId == null ? null : Require(serverId).Id;
            Save();
        }

        /// <summary>Whether two addresses are the same, ignoring case and a trailing slash.</summary>
        public static bool SameAddress(Uri a, Uri b) =>
            string.Equals(a.AbsoluteUri.TrimEnd('/'), b.AbsoluteUri.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

        private SavedServer Require(string serverId) =>
            Find(serverId) ?? throw new InvalidOperationException("That server isn't on the list.");

        private void Replace(SavedServer? old, SavedServer updated)
        {
            var index = old == null ? -1 : _servers.IndexOf(old);
            if (index < 0)
            {
                _servers.Add(updated);
            }
            else
            {
                _servers[index] = updated;
            }

            Save();
        }

        private void Save()
        {
            Write();
            Changed?.Invoke();
        }

        private void Write()
        {
            var file = new FileDto
            {
                Current = _currentId,
                Servers = _servers.Select(s => (ServerDto?)new ServerDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Addresses = s.Addresses.Select(a => (string?)a.AbsoluteUri).ToList(),
                    UserId = s.Session?.UserId,
                    UserName = s.Session?.UserName,
                    AccessToken = s.Session?.AccessToken,
                }).ToList(),
            };
            _store.Set(ServersKey, JsonConvert.SerializeObject(file));
        }

        private (List<SavedServer> Servers, string? Current) Read()
        {
            var json = _store.Get(ServersKey);
            if (string.IsNullOrEmpty(json))
            {
                return (new List<SavedServer>(), null);
            }

            FileDto? file;
            try
            {
                file = JsonConvert.DeserializeObject<FileDto>(json!);
            }
            catch (JsonException)
            {
                return (new List<SavedServer>(), null);
            }

            var servers = (file?.Servers ?? new List<ServerDto?>()).Select(ToServer).OfType<SavedServer>().ToList();
            var current = servers.FirstOrDefault(s => file?.Current != null && JellyfinIds.Same(s.Id, file.Current))?.Id;
            return (servers, current);
        }

        private static SavedServer? ToServer(ServerDto? dto)
        {
            var addresses = (dto?.Addresses ?? new List<string?>())
                .Select(a => Uri.TryCreate(a, UriKind.Absolute, out var url) ? url : null)
                .OfType<Uri>()
                .ToArray();
            if (dto == null || string.IsNullOrEmpty(dto.Id) || addresses.Length == 0)
            {
                return null;
            }

            var session = string.IsNullOrEmpty(dto.UserId) || string.IsNullOrEmpty(dto.AccessToken)
                ? null
                : new AuthSession(dto.Id!, dto.UserId!, dto.UserName ?? string.Empty, dto.AccessToken!);
            return new SavedServer(dto.Id!, string.IsNullOrWhiteSpace(dto.Name) ? addresses[0].Host : dto.Name!, addresses, session);
        }

        // The one session kept before there were several servers becomes a server, open and signed in.
        private bool MoveLegacySession()
        {
            var json = _store.Get(LegacySessionKey);
            if (json == null)
            {
                return false;
            }

            _store.Remove(LegacySessionKey);
            LegacyDto? legacy;
            try
            {
                legacy = JsonConvert.DeserializeObject<LegacyDto>(json);
            }
            catch (JsonException)
            {
                return false;
            }

            if (legacy == null
                || !Uri.TryCreate(legacy.ServerUrl, UriKind.Absolute, out var url)
                || string.IsNullOrEmpty(legacy.ServerId)
                || string.IsNullOrEmpty(legacy.UserId)
                || string.IsNullOrEmpty(legacy.AccessToken)
                || Find(legacy.ServerId!) != null)
            {
                return false;
            }

            var session = new AuthSession(legacy.ServerId!, legacy.UserId!, legacy.UserName ?? string.Empty, legacy.AccessToken!);
            _servers.Add(new SavedServer(legacy.ServerId!, url.Host, new[] { url }, session));
            _currentId = legacy.ServerId;
            return true;
        }

        private sealed class FileDto
        {
            public string? Current { get; set; }

            public List<ServerDto?>? Servers { get; set; }
        }

        private sealed class ServerDto
        {
            public string? Id { get; set; }

            public string? Name { get; set; }

            public List<string?>? Addresses { get; set; }

            public string? UserId { get; set; }

            public string? UserName { get; set; }

            public string? AccessToken { get; set; }
        }

        private sealed class LegacyDto
        {
            public string? ServerUrl { get; set; }

            public string? ServerId { get; set; }

            public string? UserId { get; set; }

            public string? UserName { get; set; }

            public string? AccessToken { get; set; }
        }
    }
}
