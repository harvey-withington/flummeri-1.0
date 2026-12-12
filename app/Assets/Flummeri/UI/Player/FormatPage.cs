using System.Collections.Generic;
using Flummeri.Core.Formats;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>What the film is shown as (flat, 3D, 180°, 360°), and where that choice came from.</summary>
    internal sealed class FormatPage : IPlayerPage
    {
        private readonly PlaybackSession _session;
        private readonly Dictionary<VideoFormat, Button> _buttons = new Dictionary<VideoFormat, Button>();
        private readonly TextMeshProUGUI _source;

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
        }

        public RectTransform Root { get; }

        public void Refresh()
        {
            var resolved = _session.Format;
            foreach (var button in _buttons)
            {
                button.Value.interactable = button.Key != resolved.Format;
            }

            _source.text = $"{Strings.Get("player.format")}: {FormatText.Label(resolved.Format)} {FormatText.Source(resolved.Source)}";
        }
    }
}
