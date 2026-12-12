using Flummeri.Core.Playback;

namespace Flummeri.Core.Preferences
{
    /// <summary>
    /// One user's settings on this headset: their picture taste (a preset or their
    /// own dials, kept even while a preset is picked) and whether new films are
    /// tuned automatically.
    /// </summary>
    public sealed record UserPreferences(PictureStyle Style, PictureTaste Custom, bool AutoTune)
    {
        public static readonly UserPreferences Default = new UserPreferences(PictureStyle.Standard, PictureTaste.Standard, true);

        /// <summary>The taste films start with and tuning aims for.</summary>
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
