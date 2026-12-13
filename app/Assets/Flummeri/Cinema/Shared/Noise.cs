using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// Smooth value noise for making textures when an environment starts, rather
    /// than shipping them: repeatable (the same every run) and able to tile.
    /// </summary>
    public static class Noise
    {
        /// <summary>Noise in [0, 1] at (x, y), repeating every <paramref name="periodX"/> along x (0 for never).</summary>
        public static float Value(float x, float y, int periodX = 0)
        {
            var x0 = Mathf.FloorToInt(x);
            var y0 = Mathf.FloorToInt(y);
            var fx = Smooth(x - x0);
            var fy = Smooth(y - y0);
            var x1 = x0 + 1;
            if (periodX > 0)
            {
                x0 = Wrap(x0, periodX);
                x1 = Wrap(x1, periodX);
            }

            var top = Mathf.Lerp(Hash(x0, y0), Hash(x1, y0), fx);
            var bottom = Mathf.Lerp(Hash(x0, y0 + 1), Hash(x1, y0 + 1), fx);
            return Mathf.Lerp(top, bottom, fy);
        }

        /// <summary>
        /// Several octaves of <see cref="Value"/>, each twice as fine and half as
        /// strong, in [0, 1]; tiles along x every <paramref name="periodX"/> of the first.
        /// </summary>
        public static float Fractal(float x, float y, int octaves, int periodX = 0)
        {
            var sum = 0f;
            var weight = 0.5f;
            var total = 0f;
            for (var octave = 0; octave < octaves; octave++)
            {
                sum += Value(x, y, periodX) * weight;
                total += weight;
                x *= 2f;
                y *= 2f;
                periodX *= 2;
                weight *= 0.5f;
            }

            return sum / total;
        }

        /// <summary>A 3D direction's noise, from three planes, so a sphere has no seam.</summary>
        public static float OnSphere(Vector3 direction, float scale, int octaves) =>
            (Fractal(direction.x * scale + 11.3f, direction.y * scale, octaves)
                + Fractal(direction.y * scale + 37.1f, direction.z * scale, octaves)
                + Fractal(direction.z * scale + 59.7f, direction.x * scale, octaves)) / 3f;

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static int Wrap(int value, int period) => ((value % period) + period) % period;

        private static float Hash(int x, int y)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }
    }
}
