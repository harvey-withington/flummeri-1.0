using System.Collections.Generic;
using Flummeri.Core.Formats;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// What the film is shown as (flat, 3D, 180°, 360°) and where that came
    /// from. A format chosen here is kept for the film; it can be made the
    /// default for the film's library (every film there without its own), or
    /// handed back to be worked out.
    /// </summary>
    internal sealed class FormatPage : IPlayerPage
    {
        private readonly PlaybackSession _session;
        private readonly Dictionary<VideoFormat, Button> _buttons = new Dictionary<VideoFormat, Button>();
        private readonly TextMeshProUGUI _source;
        private readonly Button _automatic;
        private readonly Button _setLibrary;
        private readonly Button _clearLibrary;
        private readonly TextMeshProUGUI _library;

        public FormatPage(UiKit kit, Transform parent, PlaybackSession session)
        {
            _session = session;
            Root = kit.Column("Format", parent);
            var choices = kit.Row("Choices", Root);
            foreach (var format in FormatText.Choices)
            {
                var chosen = format;
                _buttons.Add(format, kit.Button(choices, FormatText.Label(format), () => _session.ChooseFormat(chosen)));
            }

            _source = kit.Text(Root, string.Empty, TextStyle.Caption);

            var keep = kit.Row("Keep", Root);
            _automatic = kit.Button(keep, Strings.Get("player.format.automatic"), () => _session.ChooseFormat(null));
            _setLibrary = kit.Button(keep, Strings.Get("player.format.setLibrary"), () => _session.ChooseLibraryFormat(_session.Format.Format));
            _clearLibrary = kit.Button(keep, Strings.Get("player.format.clearLibrary"), () => _session.ChooseLibraryFormat(null));
            _library = kit.Text(Root, string.Empty, TextStyle.Caption);
        }

        public RectTransform Root { get; }

        public void Refresh()
        {
            var resolved = _session.Format;
            var formats = _session.Formats;
            foreach (var button in _buttons)
            {
                button.Value.interactable = button.Key != resolved.Format;
            }

            _source.text = $"{Strings.Get("player.format")}: {FormatText.Label(resolved.Format)} {FormatText.Source(resolved.Source)}";
            _automatic.interactable = formats.ForFilm != null;
            _setLibrary.interactable = formats.Library != null && formats.ForLibrary != resolved.Format;
            _clearLibrary.interactable = formats.ForLibrary != null;
            _library.text = formats.Library == null ? Strings.Get("player.format.library.unknown")
                : formats.ForLibrary == null ? Strings.Get("player.format.library.none", formats.Library.Name)
                : Strings.Get("player.format.library.default", formats.Library.Name, FormatText.Label(formats.ForLibrary));
        }
    }
}
