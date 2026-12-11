using System;
using Flummeri.Core.Formats;

namespace Flummeri.Core.Playback
{
    /// <summary>A rectangle of the decoded frame, in pixels from its top-left corner.</summary>
    public sealed record PixelRect(int X, int Y, int Width, int Height);

    /// <summary>
    /// Which part of the frame each eye sees, and the shape of the picture
    /// it makes. For mono video both eyes see the whole frame.
    /// </summary>
    public sealed record EyeLayout(PixelRect Left, PixelRect Right, double DisplayAspect)
    {
        public bool IsStereo => Left != Right;
    }

    /// <summary>
    /// Splits a decoded frame between the eyes. Side-by-side puts the left eye
    /// on the left; over-under puts it on top. For flat 3D the picture's shape
    /// depends on whether each eye was squeezed to half size (half SBS / OU,
    /// the common case) or kept full size; that's read from the frame's shape.
    /// </summary>
    public static class StereoFrame
    {
        // A half-SBS eye is squeezed to half width, so it looks tall (16:9 → 0.89:1,
        // even 2.39:1 scope → 1.2:1). Full-SBS eyes keep their real shape (4:3 and wider).
        private const double SqueezedSideBySideBelow = 1.25;

        // A half-OU eye is squeezed to half height, so it looks very wide (16:9 → 3.56:1).
        private const double SqueezedOverUnderAbove = 3.2;

        public static EyeLayout For(VideoFormat format, int frameWidth, int frameHeight)
        {
            if (frameWidth <= 0 || frameHeight <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(frameWidth), "The frame needs a size.");
            }

            var whole = new PixelRect(0, 0, frameWidth, frameHeight);
            var frameAspect = (double)frameWidth / frameHeight;
            switch (format.Stereo)
            {
                case StereoLayout.SideBySide:
                {
                    var half = frameWidth / 2;
                    var eyeAspect = (double)half / frameHeight;
                    return new EyeLayout(
                        new PixelRect(0, 0, half, frameHeight),
                        new PixelRect(half, 0, half, frameHeight),
                        eyeAspect < SqueezedSideBySideBelow ? frameAspect : eyeAspect);
                }

                case StereoLayout.OverUnder:
                {
                    var half = frameHeight / 2;
                    var eyeAspect = (double)frameWidth / half;
                    return new EyeLayout(
                        new PixelRect(0, 0, frameWidth, half),
                        new PixelRect(0, half, frameWidth, half),
                        eyeAspect > SqueezedOverUnderAbove ? frameAspect : eyeAspect);
                }

                default:
                    return new EyeLayout(whole, whole, frameAspect);
            }
        }
    }
}
