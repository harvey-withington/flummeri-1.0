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
    /// Starts the app and moves between screens: the server that was open,
    /// if still signed in, goes straight to its library (wherever it answers);
    /// otherwise the Servers screen (<see cref="ServerFlow"/>). Keeps the
    /// library and the film under it, refreshing the library in place.
    /// </summary>
    public sealed class FlummeriApp : MonoBehaviour
    {
        [SerializeField] private FlummeriTheme _theme = null!;

        [Tooltip("The room around the browser, hidden while a video plays.")]
        [SerializeField] private GameObject? _room;

        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private UiKit _kit = null!;
        private MainPanel _panel = null!;
        private ServerFlow _flow = null!;
        private FilmSettingsStore _films = null!;
        private FormatStore _formats = null!;
        private PreferencesStore _preferences = null!;
        private LibrarySortStore _librarySorts = null!;
        private ClientInfo _clientInfo = null!;
        private readonly UnityWebRequestTransport _transport = new UnityWebRequestTransport();
        private PosterImageLoader? _posters;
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

            var deviceId = new DeviceIdStore(new PlayerPrefsStore()).GetOrCreateDeviceId();
            _films = new FilmSettingsStore(new PlayerPrefsStore());
            _formats = new FormatStore(new PlayerPrefsStore());
            _preferences = new PreferencesStore(new PlayerPrefsStore());
            _librarySorts = new LibrarySortStore(new PlayerPrefsStore());
            _clientInfo = new ClientInfo(
                ClientInfo.FlummeriClientName, SystemInfo.deviceModel, deviceId, Application.version);

            IReadOnlyList<KnownServer> builtIn;
            try
            {
                await Strings.InitializeAsync();
                builtIn = await BundledServers.LoadAsync(_lifetime.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            _flow = new ServerFlow(
                _kit, _panel.Content, new ServerDirectory(new PlayerPrefsStore()), builtIn, _clientInfo, _transport, Show, ShowLibrary,
                _lifetime.Token);
            _flow.Start();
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

        private void ShowLibrary(JellyfinClient client, SavedServer server) => ShowLibrary(client, server, keepFilm: false);

        // A new library for the server; refreshing keeps the film waiting under it.
        private void ShowLibrary(JellyfinClient client, SavedServer server, bool keepFilm)
        {
            if (!keepFilm)
            {
                _player?.Dispose();
                _player = null;
            }

            if (_library != null)
            {
                if (_screen == _library)
                {
                    _screen = null;
                }

                _library.Dispose();
                _library = null;
            }

            _posters?.Dispose();
            _posters = new PosterImageLoader();
            var session = client.Session!;
            var settings = new UserSettings(_preferences, session.ServerId, session.UserId);
            var account = new LibraryAccount(
                server.Name,
                () => _flow.ShowServers(),
                _flow.SignOutOfCurrent,
                () => ShowLibrary(client, server, keepFilm: true),
                () => _flow.Open(server));
            _library = new LibraryScreen(
                _kit, _panel.Content, client, _posters, settings, _librarySorts, item => ShowPlayer(client, settings, item),
                _flow.SignedOut, _panel.ResetPlacement, account);
            Show(_library);
        }
        private void ShowPlayer(JellyfinClient client, UserSettings settings, MediaItem item)
        {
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
                    // The library open now: a refresh may have replaced the one the film started from.
                    if (_library != null)
                    {
                        Show(_library);
                    }
                },
                _flow.SignedOut));
        }
    }
}
