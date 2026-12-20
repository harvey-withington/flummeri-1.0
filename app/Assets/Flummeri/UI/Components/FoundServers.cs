using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Servers;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Components
{
    /// <summary>
    /// Servers the user could add: those that answer Jellyfin's discovery on
    /// this network, and those built into this copy of the app (bar addresses
    /// a saved server already has), each asked who it is. One that turns out
    /// to be a saved server at another address joins that server instead of
    /// being offered.
    /// Pressing one connects to it. Look again asks the network afresh.
    /// </summary>
    public sealed class FoundServers
    {
        private readonly UiKit _kit;
        private readonly RectTransform _list;
        private readonly TextMeshProUGUI _status;
        private readonly IReadOnlyList<KnownServer> _builtIn;
        private readonly Func<CancellationToken, Task<IReadOnlyList<ServerAnswer>>> _discover;
        private readonly Func<Uri, CancellationToken, Task<ServerInfo>> _ask;
        private readonly ServerDirectory _servers;
        private readonly Action<Uri> _onConnect;
        private readonly CancellationToken _lifetime;
        private CancellationTokenSource? _looking;

        public FoundServers(
            UiKit kit,
            Transform parent,
            ServerDirectory servers,
            IReadOnlyList<KnownServer> builtIn,
            Func<CancellationToken, Task<IReadOnlyList<ServerAnswer>>> discover,
            Func<Uri, CancellationToken, Task<ServerInfo>> ask,
            Action<Uri> onConnect,
            CancellationToken lifetime)
        {
            _kit = kit;
            _builtIn = builtIn;
            _discover = discover;
            _ask = ask;
            _servers = servers;
            _onConnect = onConnect;
            _lifetime = lifetime;

            Root = kit.Column("Found", parent);
            var header = kit.Row("Header", Root);
            kit.Text(header, Strings.Get("servers.found"), TextStyle.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            kit.Button(header, Strings.Get("servers.found.again"), Look);
            _status = kit.Text(Root, string.Empty, TextStyle.Muted);
            _list = kit.Column("List", Root);
        }

        public RectTransform Root { get; }

        /// <summary>Asks the network and the built-in servers who's there, replacing what was shown.</summary>
        public void Look()
        {
            _looking?.Cancel();
            var looking = CancellationTokenSource.CreateLinkedTokenSource(_lifetime);
            _looking = looking;
            UiKit.ClearChildren(_list);
            _status.gameObject.SetActive(true);
            _status.text = Strings.Get("servers.found.looking");
            var shown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var discovering = Discover(shown, looking.Token);
            var asking = _builtIn.Where(s => _servers.FindByAddress(s.Url) == null).Select(s => AskBuiltIn(s, shown, looking.Token)).ToArray();
            AsyncWork.Run(async cancellation =>
            {
                await Task.WhenAll(asking.Append(discovering));
                if (_list.childCount == 0)
                {
                    _status.text = Strings.Get("servers.found.none");
                }
                else
                {
                    _status.gameObject.SetActive(false);
                }
            }, looking.Token, error => _status.text = Strings.Get("servers.found.failed", error.Message));
        }

        private async Task Discover(HashSet<string> shown, CancellationToken cancellation)
        {
            try
            {
                foreach (var answer in await _discover(cancellation))
                {
                    Offer(answer, string.Empty, shown);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                // The built-in servers may still answer; say why the network gave nothing.
                _status.text = Strings.Get("servers.found.failed", e.Message);
            }
        }

        private async Task AskBuiltIn(KnownServer server, HashSet<string> shown, CancellationToken cancellation)
        {
            try
            {
                var answer = await AddressFinder.FindAsync(new[] { server.Url }, null, _ask, AddressFinder.DefaultTimeout, cancellation);
                Offer(answer, Strings.Get("servers.found.builtIn", server.Url.Authority), shown);
            }
            catch (JellyfinException)
            {
                // Not answering (another network): still offered, to try.
                AddRow(server.Name, Strings.Get("servers.found.notAnswering", server.Url.Authority), server.Url);
            }
        }

        private void Offer(ServerAnswer answer, string note, HashSet<string> shown)
        {
            if (_servers.Find(answer.Info.Id) != null)
            {
                _servers.Remember(answer.Info, answer.Address, preferred: false);
                return;
            }

            if (shown.Add(answer.Info.Id.Replace("-", string.Empty)))
            {
                AddRow(answer.Info.Name, note.Length == 0 ? answer.Address.Authority : note, answer.Address);
            }
        }

        private void AddRow(string name, string note, Uri address)
        {
            var row = _kit.Column("Server", _list, gap: _kit.Mm(_kit.Theme.Spacing) * 0.3f);
            ((VerticalLayoutGroup)row.GetComponent<LayoutGroup>()).childForceExpandWidth = false;
            var button = _kit.Button(row, name, () => _onConnect(address));
            button.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            UiKit.SetPreferredWidth(button, _kit.Mm(_kit.Theme.PosterWidth) * 4f);
            _kit.Text(row, note, TextStyle.Caption);
        }
    }
}
