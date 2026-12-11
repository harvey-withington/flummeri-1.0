using System;
using Flummeri.Core.Formats;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Platform;
using Flummeri.Rendering;
using Flummeri.UI.Components;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// Plays one item (Spike 2, decision 0003): Media3 decodes straight into a
    /// compositor layer, a sphere for 180°/360° and a screen for flat video,
    /// under the eye buffer so the controls draw over it. Direct play only;
    /// nothing is reported to Jellyfin yet.
    /// </summary>
    public sealed class PlayerScreen : AppScreen
    {
        private readonly JellyfinClient _client;
        private readonly MediaItem _summary;
        private readonly Camera _head;
        private readonly IControlsPanel _panel;
        private readonly GameObject? _room;
        private readonly Action<string> _onSignedOut;
        private readonly PlayerControls _controls;
        private readonly StatusMessage _status;
        private readonly ControllerButtons _buttons = new ControllerButtons();
        private readonly PictureDrag _drag;
        private MediaItem? _item;
        private AndroidVideoPlayer? _player;
        private VideoSurface? _surface;
        private PlaybackStage? _stage;
        private ResolvedFormat? _resolved;
        private IntPtr _attachedSurface;
        private bool _opened;
        private bool _suspended;
        private bool _resumePlaying;

        public PlayerScreen(
            UiKit kit,
            Transform parent,
            JellyfinClient client,
            MediaItem item,
            Camera head,
            IControlsPanel panel,
            GameObject? room,
            Action onBack,
            Action<string> onSignedOut)
            : base(kit, parent, "Player")
        {
            _client = client;
            _summary = item;
            _head = head;
            _panel = panel;
            _room = room;
            _onSignedOut = onSignedOut;
            _drag = new PictureDrag(head, () => panel.IsPointedAtByRightHand);
            _controls = new PlayerControls(kit, Root, item.Name, onBack, PlayOrPause, Skip, SelectAudio, ChooseFormat);
            _status = new StatusMessage(kit, Root);
            EveryFrame.Attach(Root, Tick);
            Load();
        }

        private static bool CanPlayHere => Application.platform == RuntimePlatform.Android;

        private void Load()
        {
            _status.ShowLoading(Strings.Get("player.opening"));
            Run(async cancellation =>
            {
                _item = await _client.GetItemAsync(_summary.Id, cancellation);
                _status.Hide();
                Show(VideoFormatResolver.Resolve(null, null, _item.FileName, _item.ServerVideo3DFormat));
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

        private void ChooseFormat(VideoFormat format) => Show(new ResolvedFormat(format, FormatSource.UserOverride));

        /// <summary>Puts the video on a layer for this format, replacing any layer it was on.</summary>
        private void Show(ResolvedFormat resolved)
        {
            _resolved = resolved;
            _controls.ShowFormat(resolved);
            var item = _item;
            if (item == null || _suspended)
            {
                return;
            }

            if (!CanPlayHere)
            {
                _controls.ShowMessage(Strings.Get("player.needsHeadset"), false);
                return;
            }

            if (!(item.FrameWidth is int width && item.FrameHeight is int height && width > 0 && height > 0))
            {
                _controls.ShowMessage(Strings.Get("player.noFrameSize"), true);
                return;
            }

            if (!VideoSurface.Supports(resolved.Format))
            {
                _controls.ShowMessage(Strings.Get("player.fisheye"), true);
                return;
            }

            _stage ??= new PlaybackStage(_head, _room, Kit.Theme.VideoDim);
            _player ??= new AndroidVideoPlayer();
            DestroySurface();
            _surface = VideoSurface.Create(resolved.Format, width, height, _head.transform.position, _panel.Front);
            SetControlsShown(_panel.IsVisible);
        }

        /// <summary>After a recentre: centre the film on the new front.</summary>
        public void Recentre() => _surface?.Place(_head.transform.position, _panel.Front);

        /// <summary>
        /// While the library shows: pauses, and gives up the video layer and the
        /// darkened stage so the room comes back. <see cref="Resume"/> undoes it.
        /// </summary>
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
            if (_resolved != null)
            {
                Show(_resolved);
            }

            SetControlsShown(false);
            if (_resumePlaying)
            {
                _player?.Play();
            }
        }

        // The playback mapping (docs/UI-CONVENTIONS.md, Input): A or X hides or shows the controls,
        // the right trigger drags the picture. B or Y (film to library and back) is the app's.
        private void Tick()
        {
            _buttons.Update();
            if (_buttons.PrimaryPressed)
            {
                SetControlsShown(!_panel.IsVisible);
            }

            _drag.Update(_surface);

            if (_player == null || _item == null)
            {
                return;
            }

            if (_surface != null && _surface.Surface != IntPtr.Zero && _surface.Surface != _attachedSurface)
            {
                _attachedSurface = _surface.Surface;
                _player.AttachSurface(_attachedSurface);
                if (!_opened)
                {
                    _opened = true;
                    var start = _item.WatchState.IsResumable ? _item.WatchState.Position : TimeSpan.Zero;
                    _player.Open(_client.GetDirectStreamUrl(_item.Id), _client.StreamHeaders(), start);
                }
            }

            if (_opened)
            {
                _controls.Render(_player.Snapshot);
            }
        }

        // While the controls show, the film is flat and dimmed: stereo depth could otherwise put
        // the picture in front of them. They come back in front of the user's gaze, since in
        // 180°/360° the user may have turned away from where they were.
        private void SetControlsShown(bool shown)
        {
            if (shown && !_panel.IsVisible)
            {
                _panel.Summon();
            }

            _panel.SetVisible(shown);
            if (_surface != null)
            {
                _surface.Flattened = shown;
            }

            if (_stage != null)
            {
                _stage.Dimmed = shown;
            }
        }

        private void PlayOrPause()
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

        private void Skip(TimeSpan by)
        {
            if (_player == null)
            {
                return;
            }

            var snapshot = _player.Snapshot;
            var target = snapshot.Position + by;
            if (target < TimeSpan.Zero)
            {
                target = TimeSpan.Zero;
            }
            else if (snapshot.Duration > TimeSpan.Zero && target > snapshot.Duration)
            {
                target = snapshot.Duration;
            }

            _player.SeekTo(target);
        }

        private void SelectAudio(string trackId) => _player?.SelectAudioTrack(trackId);

        private void DestroySurface()
        {
            if (_surface == null)
            {
                return;
            }

            // Detach first: the decoder mustn't write to a surface that's going away.
            _player?.AttachSurface(IntPtr.Zero);
            _attachedSurface = IntPtr.Zero;
            UnityEngine.Object.Destroy(_surface.gameObject);
            _surface = null;
        }

        protected override void OnDisposed()
        {
            DestroySurface();
            _player?.Dispose();
            _player = null;
            _stage?.Dispose();
            _stage = null;
        }
    }
}
