using System;
using System.Collections.Generic;
using System.Threading;
using Flummeri.Core.Formats;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Flummeri.Core.Preferences;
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

        [Tooltip("The room around the browser, hidden while a video plays.")]
        [SerializeField] private GameObject? _room;

        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private UiKit _kit = null!;
        private MainPanel _panel = null!;
        private SessionStore _sessions = null!;
        private FilmSettingsStore _films = null!;
        private FormatStore _formats = null!;
        private PreferencesStore _preferences = null!;
        private LibrarySortStore _librarySorts = null!;
        private ClientInfo _clientInfo = null!;
        private readonly UnityWebRequestTransport _transport = new UnityWebRequestTransport();
        private PosterImageLoader? _posters;
        private IReadOnlyList<KnownServer> _servers = Array.Empty<KnownServer>();
        private AppScreen? _screen;

        // The library stays alive under the player, so Back returns to the same place in the grid,
        // and the player stays (suspended) under the library, so B goes back and forth between them.
        private LibraryScreen? _library;
        private PlayerScreen? _player;
        private readonly ControllerButtons _buttons = new ControllerButtons();

        private async void Start()
        {
            _kit = new UiKit(_theme);
            _panel = MainPanel.Create(_theme, Camera.main);
            _panel.Recentred += () => _player?.Recentre();

            _sessions = new SessionStore(new PlayerPrefsStore());
            _films = new FilmSettingsStore(new PlayerPrefsStore());
            _formats = new FormatStore(new PlayerPrefsStore());
            _preferences = new PreferencesStore(new PlayerPrefsStore());
            _librarySorts = new LibrarySortStore(new PlayerPrefsStore());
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

        // B or Y goes between the film and the library (docs/UI-CONVENTIONS.md, Input).
        private void Update()
        {
            _buttons.Update();
            if (!_buttons.SecondaryPressed || _library == null || _player == null)
            {
                return;
            }

            if (_screen == _player)
            {
                Show(_library);
            }
            else if (_screen == _library)
            {
                Show(_player);
            }
        }

        private void OnDestroy()
        {
            _lifetime.Cancel();
            _screen?.Dispose();
            _library?.Dispose();
            _player?.Dispose();
            _posters?.Dispose();
        }

        private void Show(AppScreen screen)
        {
            if (_screen != null && _screen != _library && _screen != _player)
            {
                _screen.Dispose();
            }

            if (screen is PlayerScreen player && player != _player)
            {
                _player?.Dispose();
                _player = player;
            }

            if (screen != _library && screen != _player)
            {
                _library?.Dispose();
                _library = null;
                _player?.Dispose();
                _player = null;
            }

            _library?.SetVisible(screen == _library);
            _panel.SetPlaybackLayout(screen == _player);
            if (screen == _player)
            {
                _player?.Resume();
            }
            else
            {
                _player?.Suspend();
            }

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
            _library?.Dispose();
            _library = null;
            var session = client.Session!;
            var settings = new UserSettings(_preferences, session.ServerId, session.UserId);
            var library = new LibraryScreen(_kit, _panel.Content, client, _posters, settings, _librarySorts, item => ShowPlayer(client, settings, item), SignedOut, _panel.ResetPlacement);
            Show(library);
            _library = library;
        }

        private void ShowPlayer(JellyfinClient client, UserSettings settings, MediaItem item)
        {
            var library = _library;
            Show(new PlayerScreen(
                _kit,
                _panel.Content,
                client,
                item,
                _films,
                _formats,
                settings,
                Camera.main,
                _panel,
                _room,
                () =>
                {
                    if (library != null)
                    {
                        Show(library);
                    }
                },
                SignedOut));
        }

        private void SignedOut(string reason)
        {
            _sessions.Clear();
            ShowServers(reason);
        }
    }
}
