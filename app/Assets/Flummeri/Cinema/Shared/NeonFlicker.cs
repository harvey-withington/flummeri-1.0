namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// How bright a ship's neon is (1 full, <see cref="Dim"/> turned down) a
    /// moment after it's told to dim or come back up: it stutters on and off,
    /// as a neon tube does, before it settles.
    /// </summary>
    public static class NeonFlicker
    {
        /// <summary>The glow left while the film plays (linear: it looks about a fifth as bright).</summary>
        public const float Dim = 0.04f;

        // (from this many seconds, this level), in order; the last holds.
        private static readonly (float At, float Level)[] Down =
        {
            (0f, 0.3f), (0.06f, 1f), (0.15f, 0.01f), (0.21f, 0.85f), (0.38f, 0.02f), (0.44f, 0.5f),
            (0.5f, 0.005f), (0.68f, Dim * 2f), (0.76f, 0.005f), (0.84f, Dim),
        };

        private static readonly (float At, float Level)[] Up =
        {
            (0f, 0.005f), (0.08f, 1f), (0.13f, Dim), (0.26f, 1f), (0.31f, 0.3f), (0.38f, 1f),
        };

        /// <summary>The level <paramref name="seconds"/> after being told to dim (or to come back up).</summary>
        public static float Level(bool dimmed, float seconds)
        {
            var steps = dimmed ? Down : Up;
            var level = steps[0].Level;
            foreach (var (at, stepLevel) in steps)
            {
                if (seconds < at)
                {
                    break;
                }

                level = stepLevel;
            }

            return level;
        }

        /// <summary>Whether the flicker has settled by <paramref name="seconds"/>.</summary>
        public static bool Settled(bool dimmed, float seconds)
        {
            var steps = dimmed ? Down : Up;
            return seconds >= steps[steps.Length - 1].At;
        }
    }
}
