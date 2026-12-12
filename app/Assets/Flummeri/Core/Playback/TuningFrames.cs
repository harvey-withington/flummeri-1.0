using System;
using System.Collections.Generic;
using System.Linq;

namespace Flummeri.Core.Playback
{
    /// <summary>Which moments of a film to sample when tuning its picture automatically.</summary>
    public static class TuningFrames
    {
        public const int Count = 12;

        // The middle of the film: clear of title sequences at the start and credits at the end.
        private const double From = 0.2;
        private const double To = 0.8;

        /// <summary>
        /// Random moments spread through the middle of the film, in order (the reader
        /// seeks forwards): one in each of <paramref name="count"/> equal stretches,
        /// so they can't bunch up in one scene.
        /// </summary>
        public static IReadOnlyList<TimeSpan> Pick(TimeSpan runtime, Random random, int count = Count)
        {
            if (runtime <= TimeSpan.Zero || count <= 0)
            {
                return Array.Empty<TimeSpan>();
            }

            var stretch = (To - From) / count;
            return Enumerable.Range(0, count)
                .Select(i => TimeSpan.FromTicks((long)(runtime.Ticks * (From + stretch * (i + random.NextDouble())))))
                .ToArray();
        }
    }
}
