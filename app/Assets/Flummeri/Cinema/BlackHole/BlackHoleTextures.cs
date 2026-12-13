using Flummeri.Cinema.Shared;
using UnityEngine;

namespace Flummeri.Cinema.BlackHole
{
    /// <summary>
    /// The black hole's two textures, made the first time it's shown and kept
    /// for the app's run (a few milliseconds, and no image files to ship): the
    /// disk's streaks and the faint band of the galaxy behind it. Stars are
    /// drawn by the sky's shader, sharper than any texture could hold them.
    /// </summary>
    public static class BlackHoleTextures
    {
        private const int StreakWidth = 512;
        private const int StreakHeight = 128;
        private const int SkyWidth = 512;
        private const int SkyHeight = 256;

        private static Texture2D? _streaks;
        private static Texture2D? _galaxy;

        /// <summary>
        /// Gas streaming round the disk: x is the way round (and tiles), y is
        /// across it, so streaks run long and thin along x.
        /// </summary>
        public static Texture2D Streaks => _streaks != null ? _streaks : _streaks = MakeStreaks();

        /// <summary>The sky's glow, as an equirectangular map matching the sky shader's lookup.</summary>
        public static Texture2D Galaxy => _galaxy != null ? _galaxy : _galaxy = MakeGalaxy();

        private static Texture2D MakeStreaks()
        {
            const int periodX = 4;
            const float cellsY = 48f;
            var pixels = new Color32[StreakWidth * StreakHeight];
            for (var y = 0; y < StreakHeight; y++)
            {
                for (var x = 0; x < StreakWidth; x++)
                {
                    var u = (float)x / StreakWidth * periodX;
                    var v = (float)y / StreakHeight * cellsY;
                    var broad = Noise.Fractal(u, v, 4, periodX);
                    var fine = Noise.Fractal(u * 4f + 3.7f, v * 2.5f, 3, periodX * 4);
                    var value = Mathf.Clamp01(Mathf.Pow(broad, 1.8f) * 1.6f + (fine - 0.5f) * 0.5f);
                    var level = (byte)(value * 255f);
                    pixels[y * StreakWidth + x] = new Color32(level, level, level, 255);
                }
            }

            var texture = new Texture2D(StreakWidth, StreakHeight, TextureFormat.RGBA32, mipChain: true, linear: true)
            {
                name = "Black hole streaks",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return texture;
        }

        // A tilted band of dim, dusty light, warm in the middle and cooler at its edges.
        private static Texture2D MakeGalaxy()
        {
            var bandNormal = new Vector3(0.35f, 0.82f, -0.45f).normalized;
            var core = new Vector3(0.95f, 0.8f, 0.62f);
            var edge = new Vector3(0.45f, 0.55f, 0.85f);
            var pixels = new Color32[SkyWidth * SkyHeight];
            for (var y = 0; y < SkyHeight; y++)
            {
                var latitude = ((y + 0.5f) / SkyHeight - 0.5f) * Mathf.PI;
                for (var x = 0; x < SkyWidth; x++)
                {
                    var longitude = ((x + 0.5f) / SkyWidth - 0.5f) * Mathf.PI * 2f;
                    var direction = new Vector3(
                        Mathf.Cos(latitude) * Mathf.Sin(longitude),
                        Mathf.Sin(latitude),
                        Mathf.Cos(latitude) * Mathf.Cos(longitude));
                    var across = Vector3.Dot(direction, bandNormal);
                    var band = Mathf.Exp(-across * across / 0.018f);
                    var haze = Mathf.Exp(-across * across / 0.12f) * 0.25f;
                    var clouds = Noise.OnSphere(direction, 5f, 4);
                    var dust = Mathf.Clamp01((Noise.OnSphere(direction, 9f, 3) - 0.45f) * 3f) * band;
                    var light = (band * Mathf.Pow(clouds, 1.5f) * 1.4f + haze * clouds) * (1f - dust * 0.85f) * 0.32f;
                    var colour = Vector3.Lerp(edge, core, band) * light;
                    pixels[y * SkyWidth + x] = new Color(colour.x, colour.y, colour.z, 1f);
                }
            }

            // No mipmaps: the map wraps at the back, where a mip would show a seam.
            var texture = new Texture2D(SkyWidth, SkyHeight, TextureFormat.RGBA32, mipChain: false, linear: false)
            {
                name = "Black hole galaxy",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.wrapModeU = TextureWrapMode.Repeat;
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return texture;
        }
    }
}
