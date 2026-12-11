using System.Collections.Generic;
using Flummeri.Core.Formats;

namespace Flummeri.UI.Localization
{
    /// <summary>Names for video formats, and the formats the user can pick from.</summary>
    public static class FormatText
    {
        /// <summary>The formats offered when the detected one is wrong, in the order shown.</summary>
        public static readonly IReadOnlyList<VideoFormat> Choices = new[]
        {
            VideoFormat.Flat2D,
            VideoFormat.Flat3D(StereoLayout.SideBySide),
            VideoFormat.Flat3D(StereoLayout.OverUnder),
            VideoFormat.Vr180(StereoLayout.SideBySide),
            VideoFormat.Vr180(StereoLayout.Mono),
            VideoFormat.Vr360(StereoLayout.OverUnder),
            VideoFormat.Vr360(StereoLayout.Mono),
        };

        public static string Label(VideoFormat format)
        {
            var key = KeyFor(format);
            if (key != null)
            {
                return Strings.Get(key);
            }

            return Strings.Get("format.other", format.CoverageDegrees, format.Projection, format.Stereo);
        }

        public static string Source(FormatSource source) => Strings.Get("player.format.source." + source);

        private static string? KeyFor(VideoFormat format)
        {
            if (format == VideoFormat.Flat2D) return "format.flat2d";
            if (format == VideoFormat.Flat3D(StereoLayout.SideBySide)) return "format.flat3dSbs";
            if (format == VideoFormat.Flat3D(StereoLayout.OverUnder)) return "format.flat3dOu";
            if (format == VideoFormat.Vr180(StereoLayout.SideBySide)) return "format.vr180Sbs";
            if (format == VideoFormat.Vr180(StereoLayout.Mono)) return "format.vr180Mono";
            if (format == VideoFormat.Vr360(StereoLayout.OverUnder)) return "format.vr360Ou";
            if (format == VideoFormat.Vr360(StereoLayout.Mono)) return "format.vr360Mono";
            return null;
        }
    }
}
