using System;
using System.Collections.Generic;
using Flummeri.Core.Servers;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// The servers built into this copy of the app. Picking one connects to
    /// it; <paramref name="error"/> explains why the last attempt failed.
    /// </summary>
    public sealed class ServerListScreen : AppScreen
    {
        public ServerListScreen(
            UiKit kit,
            Transform parent,
            IReadOnlyList<KnownServer> servers,
            Action<KnownServer> onPick,
            string? error = null)
            : base(kit, parent, "Server List")
        {
            // Let the server column keep its own width instead of spanning the panel.
            Root.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().childForceExpandWidth = false;
            kit.Text(Root, Strings.Get("servers.title"), TextStyle.Title);
            kit.Text(Root, Strings.Get("servers.subtitle"), TextStyle.Muted);

            if (error != null)
            {
                kit.Text(Root, error, TextStyle.Error);
            }

            var list = kit.Column("Servers", Root);
            UiKit.SetPreferredWidth(list, kit.Mm(kit.Theme.PosterWidth) * 4f);
            if (servers.Count == 0)
            {
                kit.Text(list, Strings.Get("servers.none"));
                kit.Text(list, Strings.Get("servers.none.hint"), TextStyle.Caption);
            }

            foreach (var server in servers)
            {
                var button = kit.Button(list, server.Name, () => onPick(server), primary: true);
                kit.Text(button.transform.parent, server.Url.Authority, TextStyle.Caption);
            }

            kit.UnavailableAction(list, Strings.Get("servers.add"), Strings.Get("servers.add.disabled"));
        }
    }
}
