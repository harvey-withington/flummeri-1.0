using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Servers;
using Flummeri.Platform;
using Flummeri.UI.Localization;
using Flummeri.UI.Screens;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.App
{
    /// <summary>
    /// Getting to a library: the Servers screen, finding where a server
    /// answers, adding one (found or by address), signing in (Quick Connect or
    /// a password), and signing out of or removing a server, after asking.
    /// The library itself, and the film under it, are the app's.
    /// </summary>
    public sealed class ServerFlow
    {
        private readonly UiKit _kit;
        private readonly Transform _content;
        private readonly ServerDirectory _servers;
        private readonly IReadOnlyList<KnownServer> _builtIn;
        private readonly ClientInfo _clientInfo;
        private readonly IHttpTransport _transport;
        private readonly Action<AppScreen> _show;
        private readonly Action<JellyfinClient, SavedServer> _openLibrary;
        private readonly CancellationToken _lifetime;

        public ServerFlow(
            UiKit kit,
            Transform content,
            ServerDirectory servers,
            IReadOnlyList<KnownServer> builtIn,
            ClientInfo clientInfo,
            IHttpTransport transport,
            Action<AppScreen> show,
            Action<JellyfinClient, SavedServer> openLibrary,
            CancellationToken lifetime)
        {
            _kit = kit;
            _content = content;
            _servers = servers;
            _builtIn = builtIn;
            _clientInfo = clientInfo;
            _transport = transport;
            _show = show;
            _openLibrary = openLibrary;
            _lifetime = lifetime;
        }

        /// <summary>At launch: the server that was open, if the user is still signed in to it; else the Servers screen.</summary>
        public void Start()
        {
            LearnBuiltInAddresses();
            if (_servers.Current is { IsSignedIn: true } current)
            {
                Open(current);
                return;
            }

            ShowServers();
        }

        public void ShowServers(string? message = null)
        {
            var open = _servers.Current;
            var actions = new ServerActions(
                Open,
                server => ConfirmThen("servers.signOut", server, SignOut),
                server => ConfirmThen("servers.remove", server, Remove),
                address => Connect(new[] { address }),
                ShowAddServer,
                open is { IsSignedIn: true } ? () => Open(open) : (Action?)null);
            _show(new ServersScreen(_kit, _content, _servers, _builtIn, ServerDiscovery.FindAsync, Ask, actions, message));
        }

        /// <summary>Opens a saved server: finds where it answers, then its library, or signing in if no one is.</summary>
        public void Open(SavedServer server) =>
            _show(new ConnectingScreen(
                _kit, _content, server.Name, server.Address,
                cancellation => AddressFinder.FindAsync(server.Addresses, server.Id, Ask, AddressFinder.DefaultTimeout, cancellation),
                answer => Reached(answer),
                () => ShowServers()));

        /// <summary>The open server rejected the user's token: signed out there, and told why.</summary>
        public void SignedOut(string reason)
        {
            if (_servers.Current is { } current)
            {
                _servers.SignOut(current.Id);
            }

            ShowServers(reason);
        }

        /// <summary>Signs out of the open server, after asking.</summary>
        public void SignOutOfCurrent()
        {
            if (_servers.Current is { } current)
            {
                ConfirmThen("servers.signOut", current, SignOut);
            }
        }

        private void ShowAddServer() => _show(new AddServerScreen(_kit, _content, Connect, () => ShowServers()));

        // A new server (found, built in or typed): the first of its addresses to answer.
        private void Connect(IReadOnlyList<Uri> addresses) =>
            _show(new ConnectingScreen(
                _kit, _content, addresses[0].Authority, addresses[0],
                cancellation => AddressFinder.FindAsync(addresses, null, Ask, AddressFinder.DefaultTimeout, cancellation),
                answer => Reached(answer),
                () => ShowServers()));

        // The server answered: kept, with that address first; then its library, or signing in.
        private void Reached(ServerAnswer answer)
        {
            var server = _servers.Remember(answer.Info, answer.Address);
            LearnBuiltInAddresses();
            var client = new JellyfinClient(answer.Address, _clientInfo, _transport, server.Session);
            if (server.Session != null)
            {
                _servers.SetCurrent(server.Id);
                _openLibrary(client, server);
                return;
            }

            ShowQuickConnect(client, server);
        }

        private void ShowQuickConnect(JellyfinClient client, SavedServer server) =>
            _show(new QuickConnectScreen(
                _kit, _content, client, server.Name,
                session => SignedIn(client, server, session),
                () => ShowPassword(client, server),
                () => ShowServers()));

        private void ShowPassword(JellyfinClient client, SavedServer server) =>
            _show(new PasswordSignInScreen(
                _kit, _content, client, server.Name,
                session => SignedIn(client, server, session),
                () => ShowQuickConnect(client, server),
                () => ShowServers()));

        private void SignedIn(JellyfinClient client, SavedServer server, AuthSession session)
        {
            _servers.SignIn(server.Id, session);
            _openLibrary(client.WithSession(session), _servers.Find(server.Id)!);
        }

        private void SignOut(SavedServer server)
        {
            EndSessionOnServer(server);
            var wasOpen = _servers.Current?.Id == server.Id;
            _servers.SignOut(server.Id);
            if (wasOpen)
            {
                ShowServers();
            }
        }

        private void Remove(SavedServer server)
        {
            EndSessionOnServer(server);
            var wasOpen = _servers.Current?.Id == server.Id;
            _servers.Remove(server.Id);
            if (wasOpen)
            {
                ShowServers();
            }
        }

        // Tells the server to drop this device's token. Forgetting it here doesn't wait on that, or need it to work.
        private void EndSessionOnServer(SavedServer server)
        {
            if (server.Session == null)
            {
                return;
            }

            var client = new JellyfinClient(server.Address, _clientInfo, _transport, server.Session);
            AsyncWork.Run(client.SignOutAsync, _lifetime, error =>
                Debug.LogWarning($"[FLUMMERI] {server.Name} wasn't told of the sign-out (its token is forgotten here anyway): {error.Message}"));
        }

        private void ConfirmThen(string action, SavedServer server, Action<SavedServer> act) =>
            AsyncWork.Run(async cancellation =>
            {
                var sure = await ConfirmDialog.AskAsync(
                    _kit, _content, Strings.Get(action + ".title", server.Name), Strings.Get(action + ".message", server.Name),
                    Strings.Get(action), danger: true, cancellation);
                if (sure)
                {
                    act(server);
                }
            }, _lifetime, error => Debug.LogException(error));

        // A built-in address that turns out to be a saved server joins it (last), so a server
        // added at home also knows its Tailscale address for when the user is away.
        private void LearnBuiltInAddresses()
        {
            foreach (var builtIn in _builtIn)
            {
                if (_servers.FindByAddress(builtIn.Url) != null)
                {
                    continue;
                }

                AsyncWork.Run(async cancellation =>
                {
                    var answer = await AddressFinder.FindAsync(new[] { builtIn.Url }, null, Ask, AddressFinder.DefaultTimeout, cancellation);
                    if (_servers.Find(answer.Info.Id) != null)
                    {
                        _servers.Remember(answer.Info, answer.Address, preferred: false);
                    }
                }, _lifetime, error => Debug.Log($"[FLUMMERI] {builtIn.Url.Authority} didn't answer, so it wasn't checked against the saved servers: {error.Message}"));
            }
        }

        private Task<ServerInfo> Ask(Uri address, CancellationToken cancellation) =>
            new JellyfinClient(address, _clientInfo, _transport).GetServerInfoAsync(cancellation);
    }
}
