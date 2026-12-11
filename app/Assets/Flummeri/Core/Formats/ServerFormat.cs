using System;

namespace Flummeri.Core.Formats
{
    /// <summary>
    /// Maps Jellyfin's <c>Video3DFormat</c> (set only from filename tags such as
    /// <c>.3D.HSBS.</c>) to a hint. MVC is left out: Quest's decoder shows a
    /// single view of it, so it plays flat.
    /// </summary>
    public static class ServerFormat
    {
        public static FormatHint ToHint(string? video3DFormat)
        {
            if (string.IsNullOrEmpty(video3DFormat))
            {
                return FormatHint.None;
            }

            if (video3DFormat!.EndsWith("SideBySide", StringComparison.OrdinalIgnoreCase))
            {
                return new FormatHint(Projection.Flat, null, StereoLayout.SideBySide);
            }

            if (video3DFormat.EndsWith("TopAndBottom", StringComparison.OrdinalIgnoreCase))
            {
                return new FormatHint(Projection.Flat, null, StereoLayout.OverUnder);
            }

            return FormatHint.None;
        }
    }
}
