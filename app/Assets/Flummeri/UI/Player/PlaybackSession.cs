using System;
using System.Threading;
using Flummeri.Core.Formats;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Flummeri.Platform;
using Flummeri.Rendering;
using Flummeri.UI.Localization;
using Flummeri.UI.Screens;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// One film playing (decision 0003): the Media3 player, the picture it
    /// decodes into (<see cref="FilmPicture"/>), and how the user has chosen to
    /// see it (format and <see cref="ViewSettings"/>). The controls and input
    /// drive it; it knows nothing of buttons. The file plays as it is unless
    /// the headset can't decode it (<see cref="FilmStream"/>).
    /// </summary>
    public sealed class PlaybackSession : IDisposable
    {
        private readonly JellyfinClient _client;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly PlaybackPreferences _preferences;
        private readonly FilmPicture _picture;
        private AndroidVideoPlayer? _player;
        private IntPtr _attachedSurface;
        private bool _opened;
        private bool _suspended;
        private bool _resumePlaying;
        private bool _fromStart; // the user chose to start over: no resume point
        private string? _pictureProblem; // why the picture can't be shown here
        private string? _streamProblem; // the server wouldn't convert the film

        /// <param name="start">The film's own settings (aspect, picture), as last kept or fresh.</param>
        /// <param name="screen">The user's screen, for every film.</param>
        public PlaybackSession(
            JellyfinClient client,
            MediaItem item,
            FormatChoice formats,
            ViewSettings start,
            ScreenSettings screen,
            PlaybackPreferences preferences,
            Camera head,
            IControlsPanel panel,
            FilmSurroundings surroundings,
            Color dim)
        {
            _client = client;
            Item = item;
            _preferences = preferences;
            _picture = new FilmPicture(head, panel, surroundings, dim);
            Formats = formats;
            Format = formats.Resolved;
            Stream = new FilmStream(client, item, CanPlayHere, preferences.AudioLanguage);
            Screen = screen;
            View = (start with { Shape = screen.Shape }).WithSize(screen.SizeFor(Immersive));
        }

        public MediaItem Item { get; }

        /// <summary>The film's server, for saying what went wrong talking to it.</summary>
        public Uri ServerUrl => _client.ServerUrl;

        /// <summary>The format chosen for the film and its library's default, to keep.</summary>
        public FormatChoice Formats { get; }

        public ResolvedFormat Format { get; private set; }

        public ViewSettings View { get; private set; } = ViewSettings.Default;

        /// <summary>The user's screen as this session has left it, to keep for every film.</summary>
        public ScreenSettings Screen { get; private set; }

        /// <summary>Whether the picture is a 180°/360° sphere (no screen shape or aspect to choose).</summary>
        public bool Immersive => Format.Format.Projection == Projection.Equirectangular;

        public bool LyingDown => _picture.LyingDown;

        public FilmStream Stream { get; }

        /// <summary>Why the film can't be shown, if it can't (shown in place of the playback state).</summary>
        public string? Problem => _pictureProblem ?? _streamProblem;

        public PlaybackSnapshot Snapshot => _player?.Snapshot ?? PlaybackSnapshot.Idle;

        public VideoSurface? Surface => _picture.Surface;

        /// <summary>Raised when the format or view changes, so the controls can show it.</summary>
        public event Action? Changed;

        private static bool CanPlayHere => Application.platform == RuntimePlatform.Android;

        public void Start() => ShowPicture();

        /// <summary>Shows the film as <paramref name="format"/> from now on, or with null, as worked out (library default, file name, server).</summary>
        public void ChooseFormat(VideoFormat? format) => ChangeFormats(formats => formats.ForFilm = format);

        /// <summary>Makes <paramref name="format"/> the default for the film's library, or with null, clears it.</summary>
        public void ChooseLibraryFormat(VideoFormat? format) => ChangeFormats(formats => formats.ForLibrary = formats.Library == null ? null : format);

        private void ChangeFormats(Action<FormatChoice> change)
        {
            var was = Format;
            change(Formats);
            Format = Formats.Resolved;
            if (Format.Format == was.Format)
            {
                // Only where it came from changed: the picture stays as it is.
                Changed?.Invoke();
                return;
            }

            if (Immersive != (was.Format.Projection == Projection.Equirectangular))
            {
                // A sphere's size and a screen's are different things: each has its own.
                View = View.WithSize(Screen.SizeFor(Immersive));
            }

            ShowPicture();
        }

        /// <summary>The user's screen, changed in Settings: its shape and the size for this kind of picture.</summary>
        public void UseScreen(ScreenSettings screen)
        {
            if (screen == Screen)
            {
                return;
            }

            Screen = screen;
            SetView((View with { Shape = screen.Shape }).WithSize(screen.SizeFor(Immersive)));
        }

        /// <summary>Applies a new view: live where the layer allows it, by rebuilding the layer for a new screen shape.</summary>
        public void SetView(ViewSettings view)
        {
            var surface = _picture.Surface;
            var speedChanged = !Mathf.Approximately(view.Speed, View.Speed);
            View = surface != null ? view.WithSize(surface.LimitSize(view.Size)) : view;
            Screen = (Screen with { Shape = View.Shape }).WithSize(Immersive, View.Size);
            if (speedChanged)
            {
                _player?.SetSpeed(View.Speed);
            }

            if (surface != null && !surface.Immersive && surface.Shape != View.Shape)
            {
                ShowPicture();
                return;
            }

            surface?.Show(View);
            Changed?.Invoke();
        }

        public void PlayOrPause()
        {
            if (_player == null)
            {
                return;
            }

            if (_player.Snapshot.IsPlaying)
            {
                _player.Pause();
            }
            else
            {
                _player.Play();
            }
        }

        public void Skip(TimeSpan by) => SeekTo(Snapshot.Position + by);

        /// <summary>
        /// Plays from the beginning: a seek while the film plays well, or opened afresh when it
        /// failed or is stuck (a resume point it couldn't reach), so the user can always start over.
        /// </summary>
        public void StartOver()
        {
            if (_player == null)
            {
                return;
            }

            var status = _player.Snapshot.Status;
            if (status == PlaybackStatus.Ready || status == PlaybackStatus.Ended)
            {
                _player.SeekTo(TimeSpan.Zero);
                _player.Play();
                return;
            }

            _fromStart = true;
            if (_opened)
            {
                _streamProblem = null;
                Open(_player);
                Changed?.Invoke();
            }
        }

        public void SeekTo(TimeSpan target)
        {
            var duration = Snapshot.Duration;
            if (target < TimeSpan.Zero)
            {
                target = TimeSpan.Zero;
            }
            else if (duration > TimeSpan.Zero && target > duration)
            {
                target = duration;
            }

            _player?.SeekTo(target);
        }

        public void SelectAudio(string trackId) => _player?.SelectAudioTrack(trackId);

        public DecoderInfo ReadDecoderInfo() => _player?.ReadDecoderInfo() ?? DecoderInfo.Unknown;

        /// <summary>Puts the picture back in front of the user (their new front), level, forgetting any drag.</summary>
        public void Recentre()
        {
            _picture.Recentre();
            Changed?.Invoke();
        }

        /// <summary>Tilts the picture up for watching lying back, or back to level.</summary>
        public void ToggleLyingDown()
        {
            _picture.ToggleLyingDown();
            Changed?.Invoke();
        }

        /// <inheritdoc cref="FilmPicture.SetControlsShown"/>
        public void SetControlsShown(bool shown) => _picture.SetControlsShown(shown);

        /// <inheritdoc cref="FilmPicture.SetPlaying"/>
        public void SetPlaying(bool playing) => _picture.SetPlaying(playing);

        /// <summary>While the library shows: pauses, and gives up the layer and the darkened stage.</summary>
        public void Suspend()
        {
            if (_suspended)
            {
                return;
            }

            _suspended = true;
            _resumePlaying = _player?.Snapshot.IsPlaying ?? false;
            _player?.Pause();
            RemovePicture();
            _picture.RemoveStage();
        }

        public void Resume()
        {
            if (!_suspended)
            {
                return;
            }

            _suspended = false;
            ShowPicture();
            if (_resumePlaying)
            {
                _player?.Play();
            }
        }

        /// <summary>
        /// Once a frame: keeps the decoder on the layer's surface (a new one after switching
        /// apps, none while it's being remade), and opens the stream the first time there is one.
        /// </summary>
        public void Tick()
        {
            var surface = _picture.Surface;
            if (_player == null || surface == null || surface.Surface == _attachedSurface)
            {
                return;
            }

            _attachedSurface = surface.Surface;
            _player.AttachSurface(_attachedSurface);
            if (!_opened && _attachedSurface != IntPtr.Zero)
            {
                _opened = true;
                Open(_player);
            }
        }

        private void Open(AndroidVideoPlayer player)
        {
            var start = _fromStart ? TimeSpan.Zero : Item.StartPosition;
            Debug.Log($"[FLUMMERI] Opening {Item.Id} at {start} (resume point {Item.WatchState.Position}, running time {Item.RunTime}, {Stream.Conversion})");
            player.PreferAudioLanguage(_preferences.AudioLanguage);
            // The Quest's decoder can't tone-map HDR, so the GPU does (SdrVideoRenderer.java).
            player.ToneMapHdr(Item.IsHdr, Item.FrameWidth ?? 0, Item.FrameHeight ?? 0);
            AsyncWork.Run(async cancellation =>
            {
                var url = await Stream.UrlAsync(cancellation);
                _player?.Open(url, _client.StreamHeaders(), start);
                _player?.SetSpeed(View.Speed);
            }, _lifetime.Token, error =>
            {
                var key = Stream.Conversion == Conversion.Audio ? "player.convertFailed.audio" : "player.convertFailed";
                _streamProblem = Strings.Get(key, ErrorText.For(error, _client.ServerUrl));
                Changed?.Invoke();
            });
        }

        /// <summary>Puts the video on a layer for the current format and view, keeping where the user aimed it.</summary>
        private void ShowPicture()
        {
            _pictureProblem = null;
            if (_suspended)
            {
                Changed?.Invoke();
                return;
            }

            if (!CanPlayHere)
            {
                _pictureProblem = Strings.Get("player.needsHeadset");
            }
            else if (!(Item.FrameWidth is int width && Item.FrameHeight is int height && width > 0 && height > 0))
            {
                _pictureProblem = Strings.Get("player.noFrameSize");
            }
            else if (!VideoSurface.Supports(Format.Format))
            {
                _pictureProblem = Strings.Get("player.fisheye");
            }
            else
            {
                _player ??= new AndroidVideoPlayer();
                RemovePicture();
                var surface = _picture.Show(Format.Format, width, height, View);
                View = View.WithSize(surface.LimitSize(View.Size));
            }

            Changed?.Invoke();
        }

        // Detaches first: the decoder mustn't write to a surface that's going away.
        private void RemovePicture()
        {
            if (_picture.Surface == null)
            {
                return;
            }

            _player?.AttachSurface(IntPtr.Zero);
            _attachedSurface = IntPtr.Zero;
            _picture.Remove();
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            RemovePicture();
            _player?.Dispose();
            _player = null;
            _picture.Dispose();
        }
    }
}
