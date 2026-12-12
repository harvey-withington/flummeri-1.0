using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Flummeri.Core.Playback;
using Flummeri.Core.Preferences;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Settings
{
    /// <summary>
    /// The signed-in user's settings, in the library panel behind the gear:
    /// their picture taste (a preset, or their own dials, which a moved dial
    /// switches to), automatic tuning, the screen every film plays on, and the
    /// audio language Jellyfin plays in, with where to change it. Changes are kept
    /// as they're made.
    /// </summary>
    public sealed class SettingsPage
    {
        private readonly UserSettings _settings;
        private readonly Dictionary<PictureStyle, Button> _styles = new Dictionary<PictureStyle, Button>();
        private readonly Dial _brightness;
        private readonly Dial _contrast;
        private readonly Dial _warmth;
        private readonly TextMeshProUGUI _autoTuneLabel;
        private readonly Button _flat;
        private readonly Button _curved;
        private readonly TextMeshProUGUI _screenSizes;
        private readonly TextMeshProUGUI _audioLanguage;

        public SettingsPage(UiKit kit, Transform parent, UserSettings settings)
        {
            _settings = settings;
            Root = kit.Column("Settings", parent);
            Root.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            kit.Text(Root, Strings.Get("settings.picture"), TextStyle.Title);
            var styles = kit.Row("Picture Styles", Root);
            foreach (var style in PictureStyles.All)
            {
                _styles[style] = kit.Button(styles, Strings.Get(PictureStyles.Key(style)), () => settings.Change(p => p with { Style = style }));
            }

            _brightness = new Dial(kit, Root, Strings.Get("player.picture.brightness"), value => ChangeTaste(t => t with { Brightness = value }));
            _contrast = new Dial(kit, Root, Strings.Get("player.picture.contrast"), value => ChangeTaste(t => t with { Contrast = value }));
            _warmth = new Dial(kit, Root, Strings.Get("player.picture.warmth"), value => ChangeTaste(t => t with { Warmth = value }));
            kit.Text(Root, Strings.Get("settings.picture.about"), TextStyle.Caption);

            var autoTune = kit.Button(Root, string.Empty, () => settings.Change(p => p with { AutoTune = !p.AutoTune }));
            _autoTuneLabel = autoTune.GetComponentInChildren<TextMeshProUGUI>();
            kit.Text(Root, Strings.Get("settings.autoTune.about"), TextStyle.Caption);

            kit.Text(Root, Strings.Get("settings.screen"), TextStyle.Title);
            var shapes = kit.Row("Screen Shapes", Root);
            _flat = kit.Button(shapes, Strings.Get("player.screen.flat"), () => SetShape(ScreenShape.Flat));
            _curved = kit.Button(shapes, Strings.Get("player.screen.curved"), () => SetShape(ScreenShape.Curved));
            _screenSizes = kit.Text(Root, string.Empty, TextStyle.Caption);

            kit.Text(Root, Strings.Get("settings.playback"), TextStyle.Title);
            _audioLanguage = kit.Text(Root, Strings.Get("settings.audioLanguage.loading"), TextStyle.Body);
            kit.Text(Root, Strings.Get("settings.audioLanguage.where"), TextStyle.Caption);

            settings.Changed += Refresh;
            Refresh();
        }

        public RectTransform Root { get; }

        public void SetVisible(bool visible) => Root.gameObject.SetActive(visible);

        /// <summary>The language Jellyfin's audio preference names, or the headset's when it names none.</summary>
        public void ShowAudioLanguage(PlaybackPreferences preferences)
        {
            _audioLanguage.text = string.IsNullOrEmpty(preferences.AudioLanguage)
                ? Strings.Get("settings.audioLanguage.headset", CultureInfo.CurrentCulture.DisplayName)
                : Strings.Get("settings.audioLanguage", LanguageName(preferences.AudioLanguage!));
        }

        public void ShowAudioLanguageFailed(string reason) =>
            _audioLanguage.text = Strings.Get("settings.audioLanguage.failed", reason);

        /// <summary>Stops following the settings (the page is going away).</summary>
        public void Detach() => _settings.Changed -= Refresh;

        private void SetShape(ScreenShape shape) =>
            _settings.Change(p => p with { Screen = p.Screen with { Shape = shape } });

        private void ChangeTaste(Func<PictureTaste, PictureTaste> change) =>
            _settings.Change(p => p.WithTaste(change(p.Taste)));

        private void Refresh()
        {
            var preferences = _settings.Value;
            foreach (var style in _styles)
            {
                // The chosen style is shown by being the one you can't press, as library tabs are.
                style.Value.interactable = style.Key != preferences.Style;
            }

            var taste = preferences.Taste;
            _brightness.Show(taste.Brightness);
            _contrast.Show(taste.Contrast);
            _warmth.Show(taste.Warmth);
            _autoTuneLabel.text = Strings.Get(preferences.AutoTune ? "settings.autoTune.on" : "settings.autoTune.off");
            var screen = preferences.Screen;
            _flat.interactable = screen.Shape != ScreenShape.Flat;
            _curved.interactable = screen.Shape != ScreenShape.Curved;
            _screenSizes.text = Strings.Get(
                "settings.screen.sizes",
                Mathf.RoundToInt(screen.Size * 100f).ToString(CultureInfo.CurrentCulture),
                Mathf.RoundToInt(screen.ImmersiveSize * 100f).ToString(CultureInfo.CurrentCulture));
        }

        // Jellyfin keeps ISO 639-2 codes ("eng"); a culture that knows it names it, else the code shows.
        private static string LanguageName(string code)
        {
            var culture = CultureInfo.GetCultures(CultureTypes.NeutralCultures)
                .FirstOrDefault(c => string.Equals(c.ThreeLetterISOLanguageName, code, StringComparison.OrdinalIgnoreCase));
            return culture?.DisplayName ?? code;
        }
    }
}
