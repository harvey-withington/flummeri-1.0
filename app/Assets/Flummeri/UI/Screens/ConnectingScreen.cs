using System;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.Screens
{
    /// <summary>Checks the server is a Jellyfin server before asking the user to sign in.</summary>
    public sealed class ConnectingScreen : AppScreen
    {
        public ConnectingScreen(
            UiKit kit,
            Transform parent,
            JellyfinClient client,
            string serverName,
            Action<ServerInfo> onConnected,
            Action<string> onFailed)
            : base(kit, parent, "Connecting")
        {
            var status = new StatusMessage(kit, Root);
            status.ShowLoading(Strings.Get("servers.connecting", serverName));
            Run(
                async cancellation => onConnected(await client.GetServerInfoAsync(cancellation)),
                error => onFailed(ErrorText.For(error, client.ServerUrl)));
        }
    }
}
