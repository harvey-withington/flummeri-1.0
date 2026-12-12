using Flummeri.Core.Preferences;

namespace Flummeri.UI.Settings
{
    /// <summary>The picture styles in the order Settings offers them, and their names' string keys.</summary>
    public static class PictureStyles
    {
        public static readonly PictureStyle[] All =
        {
            PictureStyle.Soft, PictureStyle.Standard, PictureStyle.Punchy, PictureStyle.Custom,
        };

        public static string Key(PictureStyle style) => style switch
        {
            PictureStyle.Soft => "settings.picture.soft",
            PictureStyle.Punchy => "settings.picture.punchy",
            PictureStyle.Custom => "settings.picture.custom",
            _ => "settings.picture.standard",
        };
    }
}
