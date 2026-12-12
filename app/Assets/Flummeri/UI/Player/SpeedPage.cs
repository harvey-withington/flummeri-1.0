using System.Collections.Generic;
using System.Globalization;
using Flummeri.Core.Playback;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>Playback speed choices, 0.5× to 2×.</summary>
    internal sealed class SpeedPage : IPlayerPage
    {
        private readonly PlaybackSession _session;
        private readonly Dictionary<float, Button> _buttons = new Dictionary<float, Button>();

        public SpeedPage(UiKit kit, Transform parent, PlaybackSession session)
        {
            _session = session;
            Root = kit.Row("Speed", parent);
            foreach (var speed in ViewSettings.Speeds)
            {
                var chosen = speed;
                _buttons[speed] = kit.Button(Root, Label(speed), () => _session.SetView(_session.View with { Speed = chosen }));
            }
        }

        public RectTransform Root { get; }

        public static string Label(float speed) => Strings.Get("player.speed.value", speed.ToString("0.##", CultureInfo.CurrentCulture));

        public void Refresh()
        {
            foreach (var button in _buttons)
            {
                button.Value.interactable = !Mathf.Approximately(button.Key, _session.View.Speed);
            }
        }
    }
}
