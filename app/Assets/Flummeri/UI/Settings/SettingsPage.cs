using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Playback;
using Flummeri.Core.Preferences;
using Flummeri.UI.Localization;
using Flummeri.UI.Screens;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Settings
{
    /// <summary>
    /// The signed-in user's settings, in the library panel behind the gear:
    /// their picture taste (a preset, or their own dials, which a moved dial
    /// switches to), automatic tuning, and the audio language Jellyfin plays in,
    /// with where to change it, the cinema environment round a flat film, and a
    /// reset for panels moved somewhere awkward, under the account: who is
    /// signed in to which server, the Servers screen and Sign out.
    /// Changes are kept as they're made. The screen's shape and size are set in
    /// the player (and kept for every film).
    /// </summary>
    public sealed class SettingsPage
    {
        private readonly UserSettings _settings;
        private readonly Dictionary<PictureStyle, Button> _styles = new Dictionary<PictureStyle, Button>();
        private readonly Dictionary<CinemaEnvironment, Button> _environments = new Dictionary<CinemaEnvironment, Button>();
        private readonly Dial _brightness;
        private readonly Dial _contrast;
        private readonly Dial _warmth;
        private readonly TextMeshProUGUI _autoTuneLabel;
        private readonly TextMeshProUGUI _audioLanguage;
        private bool _audioLanguageRead;

        /// <param name="resetPanels">Puts the panels back in front of the user, forgetting where they moved them.</param>
        public SettingsPage(UiKit kit, Transform parent, UserSettings settings, Action resetPanels, LibraryAccount account, JellyfinClient client)
        {
            _settings = settings;
            // It scrolls: it's taller than the panel. The account comes first, so it's never out of sight.
            Root = (RectTransform)kit.VerticalScroll("Settings", parent, out var content).transform;

            kit.Text(content, Strings.Get("settings.account"), TextStyle.Title);
            kit.Text(content, Strings.Get("settings.account.signedIn", account.ServerName, client.Session?.UserName ?? string.Empty, client.ServerUrl.Authority));
            var accountActions = kit.Row("Account", content);
            kit.Button(accountActions, Strings.Get("settings.account.servers"), account.OpenServers);
            kit.Button(accountActions, Strings.Get("servers.signOut"), account.SignOut);
            kit.Text(content, Strings.Get("settings.account.about"), TextStyle.Caption);

            kit.Text(content, Strings.Get("settings.picture"), TextStyle.Title);
            var styles = kit.Row("Picture Styles", content);
            foreach (var style in PictureStyles.All)
            {
                _styles[style] = kit.Button(styles, Strings.Get(PictureStyles.Key(style)), () => settings.Change(p => p with { Style = style }));
            }

            _brightness = new Dial(kit, content, Strings.Get("player.picture.brightness"), value => ChangeTaste(t => t with { Brightness = value }));
            _contrast = new Dial(kit, content, Strings.Get("player.picture.contrast"), value => ChangeTaste(t => t with { Contrast = value }));
            _warmth = new Dial(kit, content, Strings.Get("player.picture.warmth"), value => ChangeTaste(t => t with { Warmth = value }));
            kit.Text(content, Strings.Get("settings.picture.about"), TextStyle.Caption);

            var autoTune = kit.Button(content, string.Empty, () => settings.Change(p => p with { AutoTune = !p.AutoTune }));
            _autoTuneLabel = autoTune.GetComponentInChildren<TextMeshProUGUI>();
            kit.Text(content, Strings.Get("settings.autoTune.about"), TextStyle.Caption);

            kit.Text(content, Strings.Get("settings.playback"), TextStyle.Title);
            _audioLanguage = kit.Text(content, Strings.Get("settings.audioLanguage.loading"), TextStyle.Body);
            kit.Text(content, Strings.Get("settings.audioLanguage.where"), TextStyle.Caption);

            kit.Text(content, Strings.Get("settings.cinema"), TextStyle.Title);
            var environments = kit.Row("Environments", content);
            foreach (CinemaEnvironment environment in Enum.GetValues(typeof(CinemaEnvironment)))
            {
                _environments[environment] = kit.Button(
                    environments, Strings.Get(EnvironmentKey(environment)), () => settings.Change(p => p with { Environment = environment }));
            }

            kit.Text(content, Strings.Get("settings.cinema.about"), TextStyle.Caption);

            kit.Text(content, Strings.Get("settings.panels"), TextStyle.Title);
            kit.Button(content, Strings.Get("settings.panels.reset"), resetPanels);
            kit.Text(content, Strings.Get("settings.panels.about"), TextStyle.Caption);

            settings.Changed += Refresh;
            Refresh();
        }

        public RectTransform Root { get; }

        public void SetVisible(bool visible) => Root.gameObject.SetActive(visible);

        /// <summary>Reads the audio language from the user's Jellyfin account, once; after a failure, again next time.</summary>
        public void ReadAudioLanguage(JellyfinClient client, CancellationToken lifetime)
        {
            if (_audioLanguageRead)
            {
                return;
            }

            _audioLanguageRead = true;
            AsyncWork.Run(async cancellation => ShowAudioLanguage(await client.GetPlaybackPreferencesAsync(cancellation)), lifetime, error =>
            {
                _audioLanguageRead = false;
                _audioLanguage.text = Strings.Get("settings.audioLanguage.failed", ErrorText.For(error, client.ServerUrl));
            });
        }

        // The language Jellyfin's audio preference names, or the headset's when it names none.
        private void ShowAudioLanguage(PlaybackPreferences preferences)
        {
            _audioLanguage.text = string.IsNullOrEmpty(preferences.AudioLanguage)
                ? Strings.Get("settings.audioLanguage.headset", CultureInfo.CurrentCulture.DisplayName)
                : Strings.Get("settings.audioLanguage", LanguageNames.For(preferences.AudioLanguage!));
        }


        /// <summary>Stops following the settings (the page is going away).</summary>
        public void Detach() => _settings.Changed -= Refresh;


        private static string EnvironmentKey(CinemaEnvironment environment) => environment switch
        {
            CinemaEnvironment.BlackHole => "settings.cinema.blackHole",
            _ => "settings.cinema.none",
        };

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

            foreach (var environment in _environments)
            {
                environment.Value.interactable = environment.Key != preferences.Environment;
            }

            var taste = preferences.Taste;
            _brightness.Show(taste.Brightness);
            _contrast.Show(taste.Contrast);
            _warmth.Show(taste.Warmth);
            _autoTuneLabel.text = Strings.Get(preferences.AutoTune ? "settings.autoTune.on" : "settings.autoTune.off");
        }
    }
}
