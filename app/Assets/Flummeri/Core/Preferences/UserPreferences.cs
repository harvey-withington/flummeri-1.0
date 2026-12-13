using Flummeri.Core.Playback;

namespace Flummeri.Core.Preferences
{
    /// <summary>
    /// One user's settings on this headset, the same for every film: their picture
    /// taste (a preset or their own dials, kept even while a preset is picked),
    /// whether new films are tuned automatically, their screen and what surrounds it.
    /// </summary>
    public sealed record UserPreferences(PictureStyle Style, PictureTaste Custom, bool AutoTune)
    {
        public static readonly UserPreferences Default = new UserPreferences(PictureStyle.Standard, PictureTaste.Standard, true);

        /// <summary>The screen's shape and size, for every film.</summary>
        public ScreenSettings Screen { get; init; } = ScreenSettings.Default;

        /// <summary>What surrounds a flat film's screen.</summary>
        public CinemaEnvironment Environment { get; init; } = CinemaEnvironment.BlackHole;

        /// <summary>How every film looks once tuning has evened it out.</summary>
        public PictureTaste Taste => Style switch
        {
            PictureStyle.Soft => PictureTaste.Soft,
            PictureStyle.Punchy => PictureTaste.Punchy,
            PictureStyle.Custom => Custom.Clamped(),
            _ => PictureTaste.Standard,
        };

        /// <summary>A dial moved: the taste becomes the user's own.</summary>
        public UserPreferences WithTaste(PictureTaste taste) =>
            this with { Style = PictureStyle.Custom, Custom = taste.Clamped() };
    }
}
