using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Servers;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// Finds where a server answers (each of its addresses at once) and checks
    /// it's a Jellyfin server, before the library or signing in. If none
    /// answers it says why, with Retry, and Choose another server.
    /// </summary>
    public sealed class ConnectingScreen : AppScreen
    {
        private readonly string _serverName;
        private readonly Func<CancellationToken, Task<ServerAnswer>> _find;
        private readonly Action<ServerAnswer> _onFound;
        private readonly Uri _firstAddress;
        private readonly StatusMessage _status;

        /// <param name="firstAddress">The address tried first, named when none answers.</param>
        public ConnectingScreen(
            UiKit kit,
            Transform parent,
            string serverName,
            Uri firstAddress,
            Func<CancellationToken, Task<ServerAnswer>> find,
            Action<ServerAnswer> onFound,
            Action onChooseAnother)
            : base(kit, parent, "Connecting")
        {
            _serverName = serverName;
            _find = find;
            _onFound = onFound;
            _firstAddress = firstAddress;
            _status = new StatusMessage(kit, Root);
            var choose = kit.Row("Choose", Root);
            choose.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            kit.Button(choose, Strings.Get("servers.choose"), onChooseAnother);
            Find();
        }

        private void Find()
        {
            _status.ShowLoading(Strings.Get("servers.connecting", _serverName));
            Run(async cancellation => _onFound(await _find(cancellation)), error => _status.ShowError(Strings.Get("servers.connecting.failed", _serverName, ErrorText.For(error, _firstAddress)), Find));
        }
    }
}
