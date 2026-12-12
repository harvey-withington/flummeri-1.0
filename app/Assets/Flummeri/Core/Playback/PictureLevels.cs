using System;
using System.Collections.Generic;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// How dark and how bright a film's frames go, in linear light (0 to 1):
    /// <see cref="Black"/> is where the darkest shadows sit, <see cref="White"/>
    /// where the brightest highlights do. A few stray pixels at either end are
    /// ignored, so a single specular glint or dead pixel doesn't decide it.
    /// </summary>
    public readonly struct PictureLevels
    {
        // The share of pixels ignored at each end.
        private const double Outliers = 0.005;
        private const int Bins = 1024;

        // 8-bit sRGB-ish video code value to linear light (BT.1886, gamma 2.4).
        private static readonly float[] Linear = BuildLinear();

        public PictureLevels(float black, float white)
        {
            Black = black;
            White = white;
        }

        public float Black { get; }

        public float White { get; }

        /// <summary>
        /// Measures frames given as packed ARGB pixels (the Quest's frame reader sends
        /// luma as grey, 8-bit video levels stretched to 0-255).
        /// Shadows are judged by luminance, highlights by the brightest channel, so a
        /// saturated light that would clip in one channel counts as bright. Null when
        /// there are no pixels.
        /// </summary>
        public static PictureLevels? Measure(IEnumerable<int> argbPixels)
        {
            var luma = new long[Bins];
            var peak = new long[Bins];
            long count = 0;
            foreach (var pixel in argbPixels)
            {
                var r = Linear[(pixel >> 16) & 0xFF];
                var g = Linear[(pixel >> 8) & 0xFF];
                var b = Linear[pixel & 0xFF];
                luma[Bin(0.2126f * r + 0.7152f * g + 0.0722f * b)]++;
                peak[Bin(Math.Max(r, Math.Max(g, b)))]++;
                count++;
            }

            if (count == 0)
            {
                return null;
            }

            var skip = (long)(count * Outliers);
            return new PictureLevels(FromBottom(luma, skip), FromTop(peak, skip));
        }

        private static int Bin(float value) => Math.Min(Bins - 1, Math.Max(0, (int)(value * Bins)));

        private static float FromBottom(long[] histogram, long skip)
        {
            long seen = 0;
            for (var i = 0; i < Bins; i++)
            {
                seen += histogram[i];
                if (seen > skip)
                {
                    return (float)i / Bins;
                }
            }

            return 1f;
        }

        private static float FromTop(long[] histogram, long skip)
        {
            long seen = 0;
            for (var i = Bins - 1; i >= 0; i--)
            {
                seen += histogram[i];
                if (seen > skip)
                {
                    return (float)(i + 1) / Bins;
                }
            }

            return 0f;
        }

        private static float[] BuildLinear()
        {
            var table = new float[256];
            for (var i = 0; i < table.Length; i++)
            {
                table[i] = MathF.Pow(i / 255f, 2.4f);
            }

            return table;
        }
    }
}
