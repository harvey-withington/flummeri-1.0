using System;
using Flummeri.Core.Playback;
using Flummeri.Core.Preferences;
using Flummeri.Rendering;
using Flummeri.UI.Localization;
using Flummeri.UI.Settings;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// Brightness, contrast and warmth dials, applied by the compositor: the user's
    /// own touch for this film, on top of its tuning and their taste; Reset puts
    /// them back in the middle. Tuning, from frames through the film or from the
    /// paused frame, evens the film out and shows what it set. The taste and automatic tuning are set in Settings; a line here says
    /// which are on. On a runtime without colour scale and bias the dials stay
    /// visible, disabled, with why.
    /// </summary>
    internal sealed class PicturePage : IPlayerPage
    {
        private readonly PlaybackSession _session;
        private readonly PictureTuner _tuner;
        private readonly UserSettings _settings;
        private readonly UiKit _kit;
        private readonly Dial _brightness;
        private readonly Dial _contrast;
        private readonly Dial _warmth;
        private readonly Button _tuneFilm;
        private readonly Button _tuneFrame;
        private readonly Button _reset;
        private readonly TextMeshProUGUI _tuning;
        private readonly TextMeshProUGUI _preferences;
        private readonly TextMeshProUGUI _status;

        public PicturePage(UiKit kit, Transform parent, PlaybackSession session, PictureTuner tuner, UserSettings settings)
        {
            _session = session;
            _tuner = tuner;
            _settings = settings;
            _kit = kit;
            Root = kit.Column("Picture", parent);
            _brightness = new Dial(kit, Root, Strings.Get("player.picture.brightness"), value => Adjust(p => p with { Brightness = value }));
            _contrast = new Dial(kit, Root, Strings.Get("player.picture.contrast"), value => Adjust(p => p with { Contrast = value }));
            _warmth = new Dial(kit, Root, Strings.Get("player.picture.warmth"), value => Adjust(p => p with { Warmth = value }));
            var actions = kit.Row("Picture Actions", Root);
            _tuneFilm = kit.Button(actions, Strings.Get("player.picture.tuneFilm"), tuner.TuneFilm);
            _tuneFrame = kit.Button(actions, Strings.Get("player.picture.tuneFrame"), tuner.TuneFromFrame);
            _reset = kit.Button(actions, Strings.Get("player.picture.reset"), () => Adjust(picture => picture.Reset()));
            _tuning = kit.Text(Root, string.Empty, TextStyle.Caption);
            _preferences = kit.Text(Root, string.Empty, TextStyle.Caption);
            _status = kit.Text(Root, string.Empty, TextStyle.Caption);

            var available = VideoLayers.CanAdjustColour;
            if (!available)
            {
                kit.Text(Root, Strings.Get("player.picture.unavailable"), TextStyle.Caption);
            }

            _brightness.Interactable = _contrast.Interactable = _warmth.Interactable = available;
        }

        public RectTransform Root { get; }

        public void Refresh()
        {
            var picture = _session.View.Picture;
            _brightness.Show(picture.Brightness);
            _contrast.Show(picture.Contrast);
            _warmth.Show(picture.Warmth);
            _reset.interactable = VideoLayers.CanAdjustColour && !picture.IsDefault;
            _tuneFilm.interactable = _tuner.CanTuneFilm;
            _tuneFrame.interactable = _tuner.CanTuneFromFrame;
            _tuning.text = picture.Tuning == PictureTuning.None
                ? Strings.Get("player.picture.tuning.none")
                : Strings.Get("player.picture.tuning.applied", Dial.Percent(picture.Tuning.Brightness), Dial.Percent(picture.Tuning.Contrast));
            var preferences = _settings.Value;
            _preferences.text = Strings.Get(
                preferences.AutoTune ? "player.picture.preferences.autoTune" : "player.picture.preferences.manual",
                Strings.Get(PictureStyles.Key(preferences.Style)));

            // What tuning is doing or got wrong; why it can't work for this film; else, while playing, how to tune from a frame.
            var error = _tuner.StatusIsError;
            var status = _tuner.IsBusy || error ? _tuner.Status
                : _session.Stream.Conversion == Conversion.Video ? Strings.Get("player.picture.converted")
                : !_session.Snapshot.IsPlaying || !VideoLayers.CanAdjustColour ? _tuner.Status
                : Strings.Get("player.picture.tunePause");

            _kit.ApplyStyle(_status, error ? TextStyle.Error : TextStyle.Caption);
            _status.text = status ?? string.Empty;
        }

        private void Adjust(Func<PictureAdjustments, PictureAdjustments> change) =>
            _session.SetView(_session.View with { Picture = change(_session.View.Picture).Clamped() });
    }
}
