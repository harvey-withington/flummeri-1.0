using System;
using System.Collections.Generic;
using System.Globalization;
using Flummeri.Core.Playback;
using Flummeri.Core.Preferences;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// The playback controls: title and time, the seek bar, a toolbar of icon
    /// buttons (transport on the left, option pages on the right), a hint line
    /// that names the button under the pointer or says what playback is doing,
    /// and the open option page. Every part has a fixed place and size, so
    /// nothing moves as the hint, the time or the open page changes. It draws the
    /// session and calls it; input from the controller is <see cref="PlayerInput"/>'s.
    /// </summary>
    public sealed class PlayerControls
    {
        private readonly UiKit _kit;
        private readonly PlaybackSession _session;
        private readonly PictureTuner _tuner;
        private readonly TextMeshProUGUI _time;
        private readonly SeekBar _seekBar;
        private readonly IconButton _playPause;
        private readonly TextMeshProUGUI _hint;
        private readonly PageArea _area;
        private readonly List<(IconButton Button, IPlayerPage Page)> _pages = new List<(IconButton, IPlayerPage)>();
        private const int HintLines = 2;

        private IPlayerPage? _open;
        private string? _hovered;

        public PlayerControls(
            UiKit kit, Transform parent, PlaybackSession session, PictureTuner tuner, PlaybackReporter reporter,
            FilmSubtitles subtitles, UserSettings settings, Action onLibrary, Action onRecentre)
        {
            _kit = kit;
            _session = session;
            _tuner = tuner;
            Root = kit.Column("Player Controls", parent);

            var heading = kit.Row("Heading", Root);
            var name = kit.Text(heading, session.Item.Name, TextStyle.Title);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _time = kit.Text(heading, string.Empty, TextStyle.Muted);
            _time.textWrappingMode = TextWrappingModes.NoWrap;
            _time.alignment = TextAlignmentOptions.Right;
            // As wide as the longest time it shows, so the title doesn't shift as it ticks.
            var widest = $"{Strings.Get("player.time", "8:88:88", "8:88:88")} · {SpeedPage.Label(0.75f)}";
            UiKit.SetPreferredWidth(_time, _time.GetPreferredValues(widest).x);

            _seekBar = new SeekBar(kit, Root, fraction => session.SeekTo(TimeSpan.FromTicks((long)(session.Snapshot.Duration.Ticks * fraction))));

            var toolbar = kit.Row("Toolbar", Root);
            Hint(kit.IconButton(toolbar, Icon.Library, Strings.Get("player.library"), onLibrary));
            Hint(kit.IconButton(toolbar, Icon.StartOver, Strings.Get("player.startOver"), session.StartOver));
            Hint(kit.IconButton(toolbar, Icon.Replay10, Strings.Get("player.skipBack"), () => session.Skip(PlayerInput.SkipBack)));
            _playPause = Hint(kit.IconButton(toolbar, Icon.Pause, Strings.Get("player.pause"), session.PlayOrPause, primary: true));
            Hint(kit.IconButton(toolbar, Icon.Forward30, Strings.Get("player.skipForward"), () => session.Skip(PlayerInput.SkipForward)));
            UiKit.Node("Spacer", toolbar).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Two caption lines always, whatever it says: a longer hint never pushes the page down.
            _hint = kit.Text(Root, string.Empty, TextStyle.Caption);
            UiKit.SetPreferredHeight(_hint, _hint.fontSize * 1.25f * HintLines);

            _area = new PageArea(Root);
            var pages = _area.Root;
            AddPage(toolbar, Icon.Speed, "player.speed", new SpeedPage(kit, pages, session));
            AddPage(toolbar, Icon.Audio, "player.audio", new AudioPage(kit, pages, session));
            AddPage(toolbar, Icon.Subtitles, "player.subtitles", new SubtitlesPage(kit, pages, subtitles));
            AddPage(toolbar, Icon.Format3D, "player.formatPage", new FormatPage(kit, pages, session));
            AddPage(toolbar, Icon.Screen, "player.screen", new ScreenPage(kit, pages, session, onRecentre));
            AddPage(toolbar, Icon.Picture, "player.picture", new PicturePage(kit, pages, session, tuner, settings));
            AddPage(toolbar, Icon.Info, "player.info", new InfoPage(kit, pages, session, reporter));

            session.Changed += _area.Refresh;
            subtitles.Changed += _area.Refresh;
        }

        public RectTransform Root { get; }

        /// <summary>Whether the user is holding the seek bar (the controls shouldn't hide meanwhile).</summary>
        public bool IsScrubbing => _seekBar.IsScrubbing;

        /// <summary>Once a frame while showing.</summary>
        public void Render()
        {
            var snapshot = _session.Snapshot;
            var duration = snapshot.Duration;
            var ticks = Math.Max(1L, duration.Ticks);
            var position = _seekBar.IsScrubbing ? TimeSpan.FromTicks((long)(ticks * _seekBar.ScrubFraction)) : snapshot.Position;
            var time = Strings.Get("player.time", Clock(position), Clock(duration));
            var speed = _session.View.Speed;
            _time.text = Mathf.Approximately(speed, 1f) ? time : $"{time} · {SpeedPage.Label(speed)}";
            _seekBar.Interactable = duration > TimeSpan.Zero;
            _seekBar.Render((double)snapshot.Position.Ticks / ticks, (double)snapshot.Buffered.Ticks / ticks);

            _playPause.SetIcon(snapshot.Status == PlaybackStatus.Ended ? Icon.Replay : snapshot.IsPlaying ? Icon.Pause : Icon.Play);
            _playPause.Name = Strings.Get(snapshot.IsPlaying ? "player.pause" : "player.play");
            RenderHint(snapshot);
            _area.Refresh();
        }

        private void RenderHint(PlaybackSnapshot snapshot)
        {
            // Errors change the colour, not the size.
            var error = _session.Problem != null || snapshot.Status == PlaybackStatus.Failed;
            _hint.color = error ? _kit.Theme.Danger : _kit.Theme.TextMuted;
            _hint.text = _hovered
                ?? _session.Problem
                ?? snapshot.Status switch
                {
                    PlaybackStatus.Failed => Strings.Get("player.failed", snapshot.Error ?? string.Empty),
                    PlaybackStatus.Buffering => Strings.Get("player.buffering"),
                    PlaybackStatus.Ended => Strings.Get("player.ended"),
                    _ when _tuner.IsBusy => _tuner.Status ?? Strings.Get("player.buttonsHint"),
                    _ => Strings.Get("player.buttonsHint"),
                };
        }

        private void AddPage(Transform toolbar, Icon icon, string nameKey, IPlayerPage page)
        {
            _area.Add(page);
            _pages.Add((Hint(_kit.IconButton(toolbar, icon, Strings.Get(nameKey), () => Toggle(page))), page));
        }

        // Opens a page, or closes it if it's the one open.
        private void Toggle(IPlayerPage page)
        {
            _open = _open == page ? null : page;
            foreach (var (button, each) in _pages)
            {
                var open = each == _open;
                _area.Show(each, open);
                button.Selected = open;
            }

            _area.Refresh();
        }

        private IconButton Hint(IconButton button)
        {
            button.Hovered += name => _hovered = name;
            return button;
        }

        private static string Clock(TimeSpan time) =>
            time.TotalHours >= 1
                ? time.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
                : time.ToString(@"m\:ss", CultureInfo.InvariantCulture);
    }
}
