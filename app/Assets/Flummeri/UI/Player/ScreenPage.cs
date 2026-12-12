using System;
using System.Collections.Generic;
using System.Globalization;
using Flummeri.Core.Playback;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// Where and how big the picture is: size presets (or zoom for 180°/360°),
    /// flat or curved screen, aspect ratio, lying down, recentre. Size and shape
    /// are the user's screen, for every film; aspect is the film's. Shape and
    /// aspect don't apply to a 180°/360° picture, so they're disabled with why.
    /// </summary>
    internal sealed class ScreenPage : IPlayerPage
    {
        private readonly PlaybackSession _session;
        private readonly Dictionary<float, Button> _sizes = new Dictionary<float, Button>();
        private readonly Button _zoomReset;
        private readonly TextMeshProUGUI _zoom;
        private readonly Button _flat;
        private readonly Button _curved;
        private readonly Dictionary<AspectChoice, Button> _aspects = new Dictionary<AspectChoice, Button>();
        private readonly TextMeshProUGUI _immersiveNote;
        private readonly Button _lyingDown;

        public ScreenPage(UiKit kit, Transform parent, PlaybackSession session, Action onRecentre)
        {
            _session = session;
            Root = kit.Column("Screen", parent);

            var size = Labelled(kit, "Size", Strings.Get("player.screen.size"));
            for (var i = 0; i < ViewSettings.SizePresets.Count; i++)
            {
                var preset = ViewSettings.SizePresets[i];
                _sizes[preset] = kit.Button(size, Strings.Get($"player.screen.size.{i}"), () => SetView(_session.View.WithSize(preset)));
            }

            _zoom = kit.Text(size, string.Empty, TextStyle.Muted);
            _zoomReset = kit.Button(size, Strings.Get("player.screen.zoomReset"), () => SetView(_session.View.WithSize(1f)));

            var shape = Labelled(kit, "Shape", Strings.Get("player.screen.shape"));
            _flat = kit.Button(shape, Strings.Get("player.screen.flat"), () => SetView(_session.View with { Shape = ScreenShape.Flat }));
            _curved = kit.Button(shape, Strings.Get("player.screen.curved"), () => SetView(_session.View with { Shape = ScreenShape.Curved }));

            var aspect = Labelled(kit, "Aspect", Strings.Get("player.screen.aspect"));
            foreach (AspectChoice choice in Enum.GetValues(typeof(AspectChoice)))
            {
                var chosen = choice;
                _aspects[choice] = kit.Button(aspect, Strings.Get($"player.aspect.{choice}"), () => SetView(_session.View with { Aspect = chosen }));
            }

            _immersiveNote = kit.Text(Root, Strings.Get("player.screen.immersiveNote"), TextStyle.Caption);

            var place = kit.Row("Place", Root);
            _lyingDown = kit.Button(place, Strings.Get("player.lyingDown"), _session.ToggleLyingDown);
            kit.Button(place, Strings.Get("player.recentre"), onRecentre);
            kit.Text(Root, Strings.Get("player.screen.hint"), TextStyle.Caption);
            kit.Text(Root, Strings.Get("player.screen.everyFilm"), TextStyle.Caption);
        }

        public RectTransform Root { get; }

        public void Refresh()
        {
            var view = _session.View;
            var immersive = _session.Immersive;
            foreach (var preset in _sizes)
            {
                preset.Value.gameObject.SetActive(!immersive);
                preset.Value.interactable = !Mathf.Approximately(preset.Key, view.Size);
            }

            _zoom.gameObject.SetActive(immersive);
            _zoomReset.gameObject.SetActive(immersive);
            _zoom.text = Strings.Get("player.screen.zoom", Mathf.RoundToInt(view.Size * 100f).ToString(CultureInfo.CurrentCulture));
            _zoomReset.interactable = !Mathf.Approximately(view.Size, 1f);

            _flat.interactable = !immersive && view.Shape != ScreenShape.Flat;
            _curved.interactable = !immersive && view.Shape != ScreenShape.Curved;
            foreach (var aspect in _aspects)
            {
                aspect.Value.interactable = !immersive && aspect.Key != view.Aspect;
            }

            _immersiveNote.gameObject.SetActive(immersive);
            _lyingDown.GetComponentInChildren<TextMeshProUGUI>().text =
                Strings.Get(_session.LyingDown ? "player.sittingUp" : "player.lyingDown");
        }

        private void SetView(ViewSettings view) => _session.SetView(view);

        private RectTransform Labelled(UiKit kit, string name, string label)
        {
            var row = kit.Row(name, Root);
            var caption = kit.Text(row, label, TextStyle.Muted);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.SetPreferredWidth(caption, kit.Mm(kit.Theme.TargetMin) * 2.5f);
            return row;
        }
    }
}
