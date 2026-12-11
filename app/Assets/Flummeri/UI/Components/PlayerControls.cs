using System;
using System.Collections.Generic;
using System.Linq;
using Flummeri.Core.Formats;
using Flummeri.Core.Playback;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Components
{
    /// <summary>
    /// The playback controls: transport, time, audio track and the format
    /// the video is shown as. It only draws and reports presses; the player
    /// screen decides what they do. The chosen audio track and format are
    /// shown by being the button you can't press, as library tabs are.
    /// </summary>
    public sealed class PlayerControls
    {
        public static readonly TimeSpan SkipBack = TimeSpan.FromSeconds(-10);
        public static readonly TimeSpan SkipForward = TimeSpan.FromSeconds(30);

        private readonly UiKit _kit;
        private readonly TextMeshProUGUI _time;
        private readonly TextMeshProUGUI _status;
        private readonly TextMeshProUGUI _playPauseLabel;
        private readonly RectTransform _audio;
        private readonly TextMeshProUGUI _formatSource;
        private readonly Dictionary<VideoFormat, Button> _formatButtons = new Dictionary<VideoFormat, Button>();
        private readonly Action<string> _onAudio;
        private string _audioShown = string.Empty;

        public PlayerControls(
            UiKit kit,
            Transform parent,
            string title,
            Action onBack,
            Action onPlayPause,
            Action<TimeSpan> onSkip,
            Action<string> onAudio,
            Action<VideoFormat> onFormat)
        {
            _kit = kit;
            _onAudio = onAudio;
            Root = kit.Column("Player Controls", parent);

            var heading = kit.Row("Heading", Root);
            var name = kit.Text(heading, title, TextStyle.Title);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _time = kit.Text(heading, string.Empty, TextStyle.Muted);
            _time.textWrappingMode = TextWrappingModes.NoWrap;

            var transport = kit.Row("Transport", Root);
            kit.Button(transport, Strings.Get("player.back"), onBack);
            kit.Button(transport, Strings.Get("player.skipBack"), () => onSkip(SkipBack));
            _playPauseLabel = kit.Button(transport, Strings.Get("player.pause"), onPlayPause, primary: true)
                .GetComponentInChildren<TextMeshProUGUI>();
            kit.Button(transport, Strings.Get("player.skipForward"), () => onSkip(SkipForward));
            _status = kit.Text(transport, string.Empty, TextStyle.Muted);

            _audio = LabelledRow(kit, "Audio", Strings.Get("player.audio"));

            var formats = LabelledRow(kit, "Format", Strings.Get("player.format"));
            foreach (var format in FormatText.Choices)
            {
                _formatButtons.Add(format, kit.Button(formats, FormatText.Label(format), () => onFormat(format)));
            }

            _formatSource = kit.Text(Root, string.Empty, TextStyle.Caption);
            kit.Text(Root, Strings.Get("player.buttonsHint"), TextStyle.Caption);
        }

        public RectTransform Root { get; }

        public void ShowFormat(ResolvedFormat resolved)
        {
            foreach (var button in _formatButtons)
            {
                button.Value.interactable = button.Key != resolved.Format;
            }

            var label = FormatText.Label(resolved.Format);
            _formatSource.text = $"{Strings.Get("player.format")}: {label} {FormatText.Source(resolved.Source)}";
        }

        /// <summary>Shows a message in place of the playback state, e.g. why the video can't play.</summary>
        public void ShowMessage(string message, bool isError)
        {
            _kit.ApplyStyle(_status, isError ? TextStyle.Error : TextStyle.Muted);
            _status.text = message;
        }

        public void Render(PlaybackSnapshot snapshot)
        {
            _time.text = Strings.Get("player.time", Clock(snapshot.Position), Clock(snapshot.Duration));
            _playPauseLabel.text = Strings.Get(snapshot.IsPlaying ? "player.pause" : "player.play");
            switch (snapshot.Status)
            {
                case PlaybackStatus.Buffering:
                    ShowMessage(Strings.Get("player.buffering"), false);
                    break;
                case PlaybackStatus.Ended:
                    ShowMessage(Strings.Get("player.ended"), false);
                    break;
                case PlaybackStatus.Failed:
                    ShowMessage(Strings.Get("player.failed", snapshot.Error ?? string.Empty), true);
                    break;
                default:
                    ShowMessage(string.Empty, false);
                    break;
            }

            RenderAudio(snapshot.AudioTracks);
        }

        private RectTransform LabelledRow(UiKit kit, string name, string label)
        {
            var row = kit.Row(name, Root);
            var caption = kit.Text(row, label, TextStyle.Muted);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            return row;
        }

        private void RenderAudio(IReadOnlyList<AudioTrack> tracks)
        {
            var shown = string.Join("|", tracks.Select(t => t.Id + (t.Selected ? "*" : string.Empty)));
            if (shown == _audioShown && _audio.childCount > 1)
            {
                return;
            }

            _audioShown = shown;
            for (var i = _audio.childCount - 1; i >= 1; i--)
            {
                UnityEngine.Object.Destroy(_audio.GetChild(i).gameObject);
            }

            if (tracks.Count == 0)
            {
                _kit.Text(_audio, Strings.Get("player.audio.none"), TextStyle.Caption);
                return;
            }

            foreach (var track in tracks)
            {
                var label = string.IsNullOrEmpty(track.Label) ? track.Id : track.Label;
                var id = track.Id;
                _kit.Button(_audio, label, () => _onAudio(id)).interactable = !track.Selected;
            }
        }

        private static string Clock(TimeSpan time) =>
            time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");
    }
}
