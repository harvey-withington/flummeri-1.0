namespace Flummeri.Core.Formats
{
    /// <summary>
    /// Partial knowledge of a video's format, from one source such as its
    /// filename. Each part that is null is unknown and is left to other sources.
    /// </summary>
    public sealed record FormatHint(Projection? Projection, int? CoverageDegrees, StereoLayout? Stereo)
    {
        public static readonly FormatHint None = new FormatHint(null, null, null);

        public bool IsEmpty => Projection == null && Stereo == null;

        /// <summary>Overlays the known parts of this hint on a full format.</summary>
        public VideoFormat ApplyTo(VideoFormat baseFormat)
        {
            var projection = Projection ?? baseFormat.Projection;
            int coverage;
            if (projection == Formats.Projection.Flat)
            {
                coverage = 0;
            }
            else if (CoverageDegrees != null)
            {
                coverage = CoverageDegrees.Value;
            }
            else
            {
                coverage = baseFormat.CoverageDegrees != 0 ? baseFormat.CoverageDegrees : 180;
            }

            return new VideoFormat(projection, coverage, Stereo ?? baseFormat.Stereo);
        }
    }
}
