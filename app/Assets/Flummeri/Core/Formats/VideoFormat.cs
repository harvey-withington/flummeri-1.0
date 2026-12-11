using System;

namespace Flummeri.Core.Formats
{
    /// <summary>How the picture is mapped onto the viewer's field of view.</summary>
    public enum Projection
    {
        /// <summary>A flat screen: 2D films and 3D films.</summary>
        Flat,

        /// <summary>Equirectangular, covering 180° or 360° around the viewer.</summary>
        Equirectangular,

        /// <summary>Fisheye lens images (e.g. 190° or 200°), mapped onto a dome.</summary>
        Fisheye,
    }

    /// <summary>How the two eyes' pictures are packed into one frame.</summary>
    public enum StereoLayout
    {
        Mono,
        SideBySide,
        OverUnder,
    }

    /// <summary>
    /// A video's format: projection × stereo layout. Coverage is the horizontal
    /// angle the picture spans (180 or 360 for equirect, the lens angle for
    /// fisheye) and is 0 for flat video. Whether a stereo frame is half or full
    /// resolution per eye is read from the frame size at playback, not stored here.
    /// </summary>
    public sealed record VideoFormat
    {
        public static readonly VideoFormat Flat2D = new VideoFormat(Projection.Flat, 0, StereoLayout.Mono);

        public VideoFormat(Projection projection, int coverageDegrees, StereoLayout stereo)
        {
            if (projection == Projection.Flat && coverageDegrees != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(coverageDegrees), "Flat video has no coverage angle.");
            }

            if (projection != Projection.Flat && (coverageDegrees < 90 || coverageDegrees > 360))
            {
                throw new ArgumentOutOfRangeException(nameof(coverageDegrees), "Coverage must be between 90° and 360°.");
            }

            Projection = projection;
            CoverageDegrees = coverageDegrees;
            Stereo = stereo;
        }

        public Projection Projection { get; }

        public int CoverageDegrees { get; }

        public StereoLayout Stereo { get; }

        public bool IsStereo => Stereo != StereoLayout.Mono;

        public bool IsImmersive => Projection != Projection.Flat;

        public static VideoFormat Flat3D(StereoLayout stereo) => new VideoFormat(Projection.Flat, 0, stereo);

        public static VideoFormat Vr180(StereoLayout stereo) => new VideoFormat(Projection.Equirectangular, 180, stereo);

        public static VideoFormat Vr360(StereoLayout stereo) => new VideoFormat(Projection.Equirectangular, 360, stereo);

        public static VideoFormat Fisheye(int coverageDegrees, StereoLayout stereo) =>
            new VideoFormat(Projection.Fisheye, coverageDegrees, stereo);
    }
}
