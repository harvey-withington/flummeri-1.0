using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Servers;
using Flummeri.UI.Components;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// Every server the user has added, to open (switching to it), sign in to,
    /// sign out of or remove, each checked for where it answers now; servers
    /// found on this network or built into this copy, to add; and adding one
    /// by address. Back returns to the open server's library, when there is
    /// one. (The app asks before signing out or removing.)
    /// </summary>
    public sealed class ServersScreen : AppScreen
    {
        private readonly ServerDirectory _servers;
        private readonly ServerActions _actions;
        private readonly Func<Uri, CancellationToken, Task<ServerInfo>> _ask;
        private readonly RectTransform _list;
        private readonly Dictionary<string, ServerRow> _rows = new Dictionary<string, ServerRow>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ServerAnswer?> _reached = new Dictionary<string, ServerAnswer?>(StringComparer.OrdinalIgnoreCase);

        public ServersScreen(
            UiKit kit,
            Transform parent,
            ServerDirectory servers,
            IReadOnlyList<KnownServer> builtIn,
            Func<CancellationToken, Task<IReadOnlyList<ServerAnswer>>> discover,
            Func<Uri, CancellationToken, Task<ServerInfo>> ask,
            ServerActions actions,
            string? message = null)
            : base(kit, parent, "Servers")
        {
            _servers = servers;
            _actions = actions;
            _ask = ask;

            var header = kit.Row("Header", Root);
            kit.Text(header, Strings.Get("servers.title"), TextStyle.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            if (actions.Back != null)
            {
                kit.Button(header, Strings.Get("servers.back"), actions.Back);
            }

            kit.Text(Root, Strings.Get("servers.subtitle"), TextStyle.Muted);
            if (message != null)
            {
                kit.Text(Root, message, TextStyle.Error);
            }

            var scroll = kit.VerticalScroll("Scroll", Root, out var content);
            kit.Text(content, Strings.Get("servers.yours"), TextStyle.Title);
            _list = kit.Column("Saved", content);
            kit.Button(kit.Row("Add", content), Strings.Get("servers.add"), actions.AddByAddress, primary: true);
            new FoundServers(kit, content, servers, builtIn, discover, ask, actions.Connect, Lifetime).Look();

            servers.Changed += ShowSaved;
            ShowSaved();
            foreach (var server in servers.Servers)
            {
                CheckReach(server);
            }
        }

        protected override void OnDisposed() => _servers.Changed -= ShowSaved;

        // The saved servers, rebuilt on any change; where each answers is kept across rebuilds.
        private void ShowSaved()
        {
            UiKit.ClearChildren(_list);
            _rows.Clear();
            if (_servers.Servers.Count == 0)
            {
                Kit.Text(_list, Strings.Get("servers.none"), TextStyle.Muted);
            }

            var open = _servers.Current;
            foreach (var server in _servers.Servers)
            {
                var row = new ServerRow(
                    Kit, _list, server, open != null && open.Id == server.Id,
                    () => _actions.Open(server),
                    () => _actions.SignOut(server),
                    () => _actions.Remove(server));
                _rows[server.Id] = row;
                if (_reached.TryGetValue(server.Id, out var reached))
                {
                    row.ShowReach(reached == null ? ServerReach.Unreachable : ServerReach.Answers, reached?.Address ?? server.Address);
                }
            }
        }

        // Asks each of the server's addresses at once; the one that answers is shown (and not saved: opening it does that).
        private void CheckReach(SavedServer server)
        {
            Run(async cancellation =>
            {
                ServerAnswer? answer;
                try
                {
                    answer = await AddressFinder.FindAsync(server.Addresses, server.Id, _ask, AddressFinder.DefaultTimeout, cancellation);
                }
                catch (JellyfinException)
                {
                    answer = null;
                }

                _reached[server.Id] = answer;
                if (_rows.TryGetValue(server.Id, out var row))
                {
                    row.ShowReach(answer == null ? ServerReach.Unreachable : ServerReach.Answers, answer?.Address ?? server.Address);
                }
            }, error => Debug.LogWarning($"[FLUMMERI] Checking {server.Name}: {error.Message}"));
        }
    }
}
