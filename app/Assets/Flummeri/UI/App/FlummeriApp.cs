using System;
using System.Collections.Generic;
using System.Threading;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Servers;
using Flummeri.Core.Session;
using Flummeri.Platform;
using Flummeri.UI.Localization;
using Flummeri.UI.Screens;
using Flummeri.UI.Theme;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.App
{
    /// <summary>
    /// Starts the app and moves between screens: a saved session goes
    /// straight to the library; otherwise the server list, then Quick Connect.
    /// </summary>
    public sealed class FlummeriApp : MonoBehaviour
    {
        [SerializeField] private FlummeriTheme _theme = null!;

        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private UiKit _kit = null!;
        private MainPanel _panel = null!;
        private SessionStore _sessions = null!;
        private ClientInfo _clientInfo = null!;
        private readonly UnityWebRequestTransport _transport = new UnityWebRequestTransport();
        private PosterImageLoader? _posters;
        private IReadOnlyList<KnownServer> _servers = Array.Empty<KnownServer>();
        private AppScreen? _screen;

        private async void Start()
        {
            _kit = new UiKit(_theme);
            _panel = MainPanel.Create(_theme, Camera.main);
            _sessions = new SessionStore(new PlayerPrefsStore());
            _clientInfo = new ClientInfo(
                ClientInfo.FlummeriClientName, SystemInfo.deviceModel, _sessions.GetOrCreateDeviceId(), Application.version);

            try
            {
                await Strings.InitializeAsync();
                _servers = await BundledServers.LoadAsync(_lifetime.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            var saved = _sessions.Load();
            if (saved == null)
            {
                ShowServers();
            }
            else
            {
                ShowLibrary(new JellyfinClient(saved.ServerUrl, _clientInfo, _transport, saved.Session));
            }
        }

        private void OnDestroy()
        {
            _lifetime.Cancel();
            _screen?.Dispose();
            _posters?.Dispose();
        }

        private void Show(AppScreen screen)
        {
            _screen?.Dispose();
            _screen = screen;
        }

        private void ShowServers(string? error = null) =>
            Show(new ServerListScreen(_kit, _panel.Content, _servers, Connect, error));

        private void Connect(KnownServer server)
        {
            var client = new JellyfinClient(server.Url, _clientInfo, _transport);
            Show(new ConnectingScreen(
                _kit,
                _panel.Content,
                client,
                server.Name,
                info => ShowQuickConnect(client, string.IsNullOrEmpty(info.Name) ? server.Name : info.Name),
                error => ShowServers(error)));
        }

        private void ShowQuickConnect(JellyfinClient client, string serverName) =>
            Show(new QuickConnectScreen(
                _kit,
                _panel.Content,
                client,
                serverName,
                session =>
                {
                    _sessions.Save(new SavedSession(client.ServerUrl, session));
                    ShowLibrary(client.WithSession(session));
                },
                () => ShowServers()));

        private void ShowLibrary(JellyfinClient client)
        {
            _posters?.Dispose();
            _posters = new PosterImageLoader();
            Show(new LibraryScreen(_kit, _panel.Content, client, _posters, SignedOut));
        }

        private void SignedOut(string reason)
        {
            _sessions.Clear();
            ShowServers(reason);
        }
    }
}
