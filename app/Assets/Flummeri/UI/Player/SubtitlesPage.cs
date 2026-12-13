using System.Collections.Generic;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// The film's subtitles: Off, then each track by language and title. Picture
    /// subtitles (PGS, DVD) are listed but can't be picked, with a line saying
    /// why; a track loading or failing says so below.
    /// </summary>
    public sealed class SubtitlesPage : IPlayerPage
    {
        private const int TracksPerRow = 3;

        private readonly FilmSubtitles _subtitles;
        private readonly Dictionary<int, Button> _buttons = new Dictionary<int, Button>();
        private readonly Button _off;
        private readonly TextMeshProUGUI _status;
        private readonly bool _anyPictures;

        public SubtitlesPage(UiKit kit, Transform parent, FilmSubtitles subtitles)
        {
            _subtitles = subtitles;
            Root = kit.Column("Subtitles", parent);

            Transform row = kit.Row("Tracks", Root);
            _off = Add(kit, row, Strings.Get("player.subtitles.off"), () => subtitles.Choose(null));
            var count = 1;
            foreach (var track in subtitles.Tracks)
            {
                if (count++ % TracksPerRow == 0)
                {
                    row = kit.Row("Tracks", Root);
                }

                var index = track.Index;
                var button = Add(kit, row, Label(track), () => subtitles.Choose(index));
                _buttons[index] = button;
                if (!SubtitleChoice.CanShow(track))
                {
                    _anyPictures = true;
                    button.interactable = false;
                }
            }

            _status = kit.Text(Root, string.Empty, TextStyle.Caption);
        }

        public RectTransform Root { get; }

        public void Refresh()
        {
            var chosen = _subtitles.Chosen;
            _off.interactable = chosen != null;
            foreach (var track in _subtitles.Tracks)
            {
                _buttons[track.Index].interactable = SubtitleChoice.CanShow(track) && track.Index != chosen;
            }

            _status.text = _subtitles.Problem
                ?? (_subtitles.IsLoading ? Strings.Get("player.subtitles.loading")
                : _subtitles.Tracks.Count == 0 ? Strings.Get("player.subtitles.none")
                : _anyPictures ? Strings.Get("player.subtitles.pictures")
                : string.Empty);
        }

        private static Button Add(UiKit kit, Transform row, string label, System.Action choose)
        {
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            var button = kit.Button(row, label, choose);
            UiKit.SetPreferredWidth(button, 0f);
            button.GetComponent<LayoutElement>().flexibleWidth = 1f;
            return button;
        }

        // "English", "English (SDH)", "English · forced", with the track's own title where it has one.
        private static string Label(ItemStream track)
        {
            var language = track.Language == null ? Strings.Get("player.subtitles.unknownLanguage") : LanguageNames.For(track.Language);
            var label = string.IsNullOrWhiteSpace(track.Title) ? language : Strings.Get("player.subtitles.titled", language, track.Title!);
            return track.IsForced ? Strings.Get("player.subtitles.forced", label) : label;
        }
    }
}
