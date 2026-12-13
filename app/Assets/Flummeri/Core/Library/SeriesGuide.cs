using System.Collections.Generic;
using System.Linq;

namespace Flummeri.Core.Library
{
    /// <summary>Where a series opens: the season the user is part-way through, and the episode to watch next.</summary>
    public static class SeriesGuide
    {
        /// <summary>
        /// The first season with something left to watch, specials (season 0)
        /// aside; else the first regular season; else whatever there is.
        /// </summary>
        public static MediaItem? StartingSeason(IReadOnlyList<MediaItem> seasons)
        {
            var regular = seasons.Where(s => s.IndexNumber != 0).ToArray();
            return regular.FirstOrDefault(s => !s.WatchState.Played && s.WatchState.UnplayedCount != 0)
                ?? regular.FirstOrDefault()
                ?? seasons.FirstOrDefault();
        }

        /// <summary>The first episode not yet watched (a started one counts), or null when all are.</summary>
        public static MediaItem? NextEpisode(IReadOnlyList<MediaItem> episodes) =>
            episodes.FirstOrDefault(e => !e.WatchState.Played);
    }
}
