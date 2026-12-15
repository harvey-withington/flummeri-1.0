using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Formats;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Flummeri.Core.Preferences;
using Flummeri.Platform;
using Flummeri.UI.Components;
using Flummeri.UI.Localization;
using Flummeri.UI.Player;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// Plays one item: loads its details, then hands it to a
    /// <see cref="PlaybackSession"/>, drawn by <see cref="PlayerControls"/> and
    /// driven by <see cref="PlayerInput"/>. Stays alive (suspended) while the
    /// library shows, so B goes back to the film where it was.
    /// </summary>
    public sealed class PlayerScreen : AppScreen
    {
        private readonly JellyfinClient _client;
        private readonly MediaItem _summary;
        private readonly Camera _head;
        private readonly IControlsPanel _panel;
        private readonly GameObject? _room;
        private readonly Action _onLibrary;
        private readonly Action<string> _onSignedOut;
        private readonly FilmSettingsStore _films;
        private readonly FormatStore _formats;
        private readonly UserSettings _settings;
        private readonly StatusMessage _status;
        private PlaybackSession? _session;
        private PlayerControls? _controls;
        private PlayerInput? _input;
        private PictureTuner? _tuner;
        private PlaybackFollower? _follower;
        private FilmKey? _film;
        private ViewSettings? _kept; // the view as last saved (or as the film started)
        private (VideoFormat? ForFilm, VideoFormat? ForLibrary) _keptFormats;
        private ScreenSettings? _keptScreen; // the user's screen as last saved or followed
        private bool _suspended;

        public PlayerScreen(
            UiKit kit,
            Transform parent,
            JellyfinClient client,
            MediaItem item,
            FilmSettingsStore films,
            FormatStore formats,
            UserSettings settings,
            Camera head,
            IControlsPanel panel,
            GameObject? room,
            Action onLibrary,
            Action<string> onSignedOut)
            : base(kit, parent, "Player")
        {
            _client = client;
            _summary = item;
            _films = films;
            _formats = formats;
            _settings = settings;
            _settings.Changed += FollowSettings;
            _head = head;
            _panel = panel;
            _room = room;
            _onLibrary = onLibrary;
            _onSignedOut = onSignedOut;
            _status = new StatusMessage(kit, Root);
            EveryFrame.Attach(Root, Tick);
            Load();
        }

        private void Load()
        {
            _status.ShowLoading(Strings.Get("player.opening"));
            Run(async cancellation =>
            {
                var item = _client.GetItemAsync(_summary.Id, cancellation);
                var preferences = ReadPreferencesAsync(cancellation);
                var library = ReadLibraryAsync(cancellation);
                await Task.WhenAll(item, preferences, library);
                _status.Hide();
                Begin(item.Result, preferences.Result, library.Result);
            }, error =>
            {
                if ((error as JellyfinException)?.Kind == JellyfinErrorKind.Unauthorized)
                {
                    _onSignedOut(ErrorText.For(error, _client.ServerUrl));
                    return;
                }

                _status.ShowError(ErrorText.For(error, _client.ServerUrl), Load);
            });
        }

        /// <summary>The user's Jellyfin playback settings; without them the film still plays, in the headset's language.</summary>
        private async Task<PlaybackPreferences> ReadPreferencesAsync(CancellationToken cancellation)
        {
            try
            {
                return await _client.GetPlaybackPreferencesAsync(cancellation);
            }
            catch (JellyfinException e)
            {
                Debug.LogWarning($"Playback settings not read, using the headset's language: {e.Message}");
                return PlaybackPreferences.None;
            }
        }

        /// <summary>The film's library, for its default format; without it the film still plays, with no library default.</summary>
        private async Task<MediaLibrary?> ReadLibraryAsync(CancellationToken cancellation)
        {
            try
            {
                return await _client.GetLibraryOfAsync(_summary.Id, cancellation);
            }
            catch (JellyfinException e)
            {
                Debug.LogWarning($"Library of the film not found, so no library format: {e.Message}");
                return null;
            }
        }

        private void Begin(MediaItem item, PlaybackPreferences preferences, MediaLibrary? library)
        {
            var session = _client.Session!;
            _film = new FilmKey(session.ServerId, session.UserId, item.Id);
            var taste = _settings.Value.Taste;
            var saved = _films.Load(_film, item.IsHdr, taste);
            var start = saved ?? ViewSettings.Default with { Picture = PictureAdjustments.DefaultFor(item.IsHdr, taste) };
            var forLibrary = library == null ? null : _formats.LoadLibrary(session.ServerId, session.UserId, library.Id);
            var formats = new FormatChoice(_formats.LoadFilm(_film), library, forLibrary, item.FileName, item.ServerVideo3DFormat);
            _keptFormats = (formats.ForFilm, formats.ForLibrary);
            _session = new PlaybackSession(
                _client, item, formats, start, _settings.Value.Screen, preferences, _head, _panel,
                new FilmSurroundings(_room, () => _settings.Value.Environment), Kit.Theme.VideoDim);
            _kept = _session.View;
            var film = _film;
            _session.Changed += () => KeepFormats(formats, film); // at once: a format is chosen seldom, and deliberately
            _keptScreen = _session.Screen;
            _tuner = new PictureTuner(_session, _client, new AndroidFrameGrabber());
            _tuner.Tuned += Keep;
            if (saved == null && _settings.Value.AutoTune)
            {
                _tuner.TuneAutomatically();
            }

            _follower = new PlaybackFollower(Kit, _client, _session, preferences, _head);
            _controls = new PlayerControls(
                Kit, Root, _session, _tuner, _follower.Reporter, _follower.Subtitles, _settings, _onLibrary, _panel.Recentre);
            _input = new PlayerInput(_session, _panel, _head, Kit.Theme.ControlsHideDelay);
            if (_suspended)
            {
                // B went back to the library while the film was loading: wait there for Resume.
                _session.Suspend();
            }

            _session.Start();
        }

        /// <summary>After a recentre: centre the film on the new front.</summary>
        public void Recentre() => _session?.Recentre();

        /// <summary>While the library shows: pauses, and gives up the picture so the room comes back.</summary>
        public void Suspend()
        {
            if (_suspended)
            {
                return;
            }

            _suspended = true;
            Keep();
            _session?.Suspend();
            _follower?.Suspend();
            SetVisible(false);
        }

        /// <summary>Back from the library: the film carries on where it was, controls hidden.</summary>
        public void Resume()
        {
            if (!_suspended)
            {
                return;
            }

            _suspended = false;
            SetVisible(true);
            _session?.Resume();
            _input?.ShowControls(false);
        }

        private void Tick()
        {
            if (_session == null || _controls == null || _input == null)
            {
                return;
            }

            _input.Update(_controls.IsScrubbing);
            _session.Tick();
            _tuner?.Tick();
            _follower?.Tick();

            if (_panel.IsVisible)
            {
                _controls.Render();
            }
        }

        // A change in Settings reaches the film, even one waiting under the library: a new taste
        // moves the middle of the dials (the film keeps its offsets from it), a new screen replaces
        // this one. Without this, the film's older screen would be saved back over the change.
        private void FollowSettings()
        {
            if (_session == null)
            {
                return;
            }

            var preferences = _settings.Value;
            if (_session.View.Picture.Taste != preferences.Taste)
            {
                _session.SetView(_session.View with { Picture = _session.View.Picture with { Taste = preferences.Taste } });
            }

            if (preferences.Screen != _keptScreen)
            {
                _keptScreen = preferences.Screen;
                _session.UseScreen(preferences.Screen);
            }
        }

        /// <summary>
        /// Keeps how the film is being watched, if it changed, for next time: the
        /// screen for every film, the rest (speed aside) for this one. (Formats
        /// are kept as they're chosen.)
        /// </summary>
        private void Keep()
        {
            if (_session == null || _film == null)
            {
                return;
            }


            // Only a change made in the player: Settings may have changed the screen since.
            var screen = _session.Screen;
            if (screen != _keptScreen)
            {
                _keptScreen = screen;
                _settings.Change(p => p with { Screen = screen });
            }

            var view = _session.View with { Speed = 1f };
            if (view == _kept)
            {
                return;
            }

            _films.Save(_film, view);
            _kept = view;
        }

        private void KeepFormats(FormatChoice formats, FilmKey film)
        {
            if (formats.ForFilm != _keptFormats.ForFilm)
            {
                _formats.SaveFilm(film, formats.ForFilm);
            }

            if (formats.Library != null && formats.ForLibrary != _keptFormats.ForLibrary)
            {
                _formats.SaveLibrary(film.ServerId, film.UserId, formats.Library.Id, formats.ForLibrary);
            }

            _keptFormats = (formats.ForFilm, formats.ForLibrary);
        }

        protected override void OnDisposed()
        {
            _settings.Changed -= FollowSettings;
            Keep();
            _follower?.Dispose(); // before the session: it reads where the film got to
            _tuner?.Dispose();
            _session?.Dispose();
        }
    }
}
