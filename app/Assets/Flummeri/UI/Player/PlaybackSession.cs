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
    /// One film playing (decision 0003): the Media3 player, the compositor layer
    /// it decodes into, and how the user has chosen to see it (format and
    /// <see cref="ViewSettings"/>). The controls and input drive it; it knows
    /// nothing of buttons. The file plays as it is unless the headset can't decode it (<see cref="FilmStream"/>).
    /// </summary>
    public sealed class PlaybackSession : IDisposable
    {
        // "Lying down" tilts the picture up by this much.
        private const float LyingDownPitch = -55f;

        private readonly JellyfinClient _client;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly Camera _head;
        private readonly IControlsPanel _panel;
        private readonly GameObject? _room;
        private readonly Color _dim;
        private readonly PlaybackPreferences _preferences;
        private AndroidVideoPlayer? _player;
        private VideoSurface? _surface;
        private PlaybackStage? _stage;
        private (Pose Pose, ScreenShape Shape)? _placed; // where the picture was when its layer went, until a recentre
        private IntPtr _attachedSurface;
        private bool _opened;
        private bool _suspended;
        private bool _resumePlaying;
        private bool _controlsShown = true;
        private string? _pictureProblem; // why the picture can't be shown here
        private string? _streamProblem; // the server wouldn't convert the film

        /// <param name="start">The film's own settings (aspect, picture), as last kept or fresh.</param>
        /// <param name="screen">The user's screen, for every film.</param>
        public PlaybackSession(
            JellyfinClient client,
            MediaItem item,
            ViewSettings start,
            ScreenSettings screen,
            PlaybackPreferences preferences,
            Camera head,
            IControlsPanel panel,
            GameObject? room,
            Color dim)
        {
            _client = client;
            Item = item;
            _preferences = preferences;
            _head = head;
            _panel = panel;
            _room = room;
            _dim = dim;
            Format = VideoFormatResolver.Resolve(null, null, item.FileName, item.ServerVideo3DFormat);
            Stream = new FilmStream(client, item, CanPlayHere);
            Screen = screen;
            View = (start with { Shape = screen.Shape }).WithSize(screen.SizeFor(Immersive));
        }

        public MediaItem Item { get; }

        public ResolvedFormat Format { get; private set; }

        public ViewSettings View { get; private set; } = ViewSettings.Default;

        /// <summary>The user's screen as this session has left it, to keep for every film.</summary>
        public ScreenSettings Screen { get; private set; }

        /// <summary>Whether the picture is a 180°/360° sphere (no screen shape or aspect to choose).</summary>
        public bool Immersive => Format.Format.Projection == Projection.Equirectangular;

        public bool LyingDown { get; private set; }

        public FilmStream Stream { get; }

        /// <summary>Why the film can't be shown, if it can't (shown in place of the playback state).</summary>
        public string? Problem => _pictureProblem ?? _streamProblem;


        public PlaybackSnapshot Snapshot => _player?.Snapshot ?? PlaybackSnapshot.Idle;

        public VideoSurface? Surface => _surface;

        /// <summary>Raised when the format or view changes, so the controls can show it.</summary>
        public event Action? Changed;

        private static bool CanPlayHere => Application.platform == RuntimePlatform.Android;

        public void Start() => ShowPicture();

        public void ChooseFormat(VideoFormat format)
        {
            var wasImmersive = Immersive;
            Format = new ResolvedFormat(format, FormatSource.UserOverride);
            if (Immersive != wasImmersive)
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
            var speedChanged = !Mathf.Approximately(view.Speed, View.Speed);
            View = _surface != null ? view.WithSize(_surface.LimitSize(view.Size)) : view;
            Screen = (Screen with { Shape = View.Shape }).WithSize(Immersive, View.Size);
            if (speedChanged)
            {
                _player?.SetSpeed(View.Speed);
            }

            if (_surface != null && !_surface.Immersive && _surface.Shape != View.Shape)
            {
                ShowPicture();
                return;
            }

            _surface?.Show(View);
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
            _placed = null;
            LyingDown = false;
            _surface?.Place(_head.transform.position, _panel.Front);
            Changed?.Invoke();
        }

        /// <summary>Tilts the picture up for watching lying back, or back to level.</summary>
        public void ToggleLyingDown()
        {
            if (_surface == null)
            {
                return;
            }

            LyingDown = !LyingDown;
            var yaw = _surface.Facing.eulerAngles.y;
            _surface.Aim(_head.transform.position, Quaternion.Euler(LyingDown ? LyingDownPitch : 0f, yaw, 0f));
            Changed?.Invoke();
        }

        /// <summary>
        /// While the controls show, the film is flat and dimmed: stereo depth could
        /// otherwise put the picture in front of them.
        /// </summary>
        public void SetControlsShown(bool shown)
        {
            _controlsShown = shown;
            if (_surface != null)
            {
                _surface.Flattened = shown;
            }

            if (_stage != null)
            {
                _stage.Dimmed = shown;
            }
        }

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
            DestroySurface();
            _stage?.Dispose();
            _stage = null;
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

        /// <summary>Once a frame: hands the decoder its surface when the layer has one, and opens the stream the first time.</summary>
        public void Tick()
        {
            if (_player == null || _surface == null || _surface.Surface == IntPtr.Zero || _surface.Surface == _attachedSurface)
            {
                return;
            }

            _attachedSurface = _surface.Surface;
            _player.AttachSurface(_attachedSurface);
            if (!_opened)
            {
                _opened = true;
                var start = Item.WatchState.IsResumable ? Item.WatchState.Position : TimeSpan.Zero;
                _player.PreferAudioLanguage(_preferences.AudioLanguage);
                // The Quest's decoder can't tone-map HDR, so the GPU does (SdrVideoRenderer.java).
                _player.ToneMapHdr(Item.IsHdr, Item.FrameWidth ?? 0, Item.FrameHeight ?? 0);
                AsyncWork.Run(async cancellation =>
                {
                    var url = await Stream.UrlAsync(cancellation);
                    _player?.Open(url, _client.StreamHeaders(), start);
                    _player?.SetSpeed(View.Speed);
                }, _lifetime.Token, error =>
                {
                    _streamProblem = Strings.Get("player.convertFailed", ErrorText.For(error, _client.ServerUrl));
                    Changed?.Invoke();
                });
            }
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
                _stage ??= new PlaybackStage(_head, _room, _dim);
                _player ??= new AndroidVideoPlayer();
                DestroySurface();
                _surface = VideoSurface.Create(Format.Format, width, height, _head.transform.position, _panel.Front, View);
                if (_placed is var (pose, shape))
                {
                    // Where the user moved it; a new shape stands at its own distance, facing the same way.
                    if (shape == _surface.Shape)
                    {
                        _surface.Pose = pose;
                    }
                    else
                    {
                        _surface.Aim(_head.transform.position, pose.rotation);
                    }
                }

                View = View.WithSize(_surface.LimitSize(View.Size));
                SetControlsShown(_controlsShown);
            }

            Changed?.Invoke();
        }

        private void DestroySurface()
        {
            if (_surface == null)
            {
                return;
            }

            // Detach first: the decoder mustn't write to a surface that's going away.
            _placed = (_surface.Pose, _surface.Shape);
            _player?.AttachSurface(IntPtr.Zero);
            _attachedSurface = IntPtr.Zero;
            UnityEngine.Object.Destroy(_surface.gameObject);
            _surface = null;
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            DestroySurface();
            _player?.Dispose();
            _player = null;
            _stage?.Dispose();
            _stage = null;
        }
    }
}
