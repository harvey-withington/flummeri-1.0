using System;
using Flummeri.Core.Library;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class SeriesGuideTests
    {
        private static MediaItem Season(int number, int unplayed) => new MediaItem
        {
            Id = "season-" + number,
            Kind = ItemKind.Season,
            IndexNumber = number,
            WatchState = new WatchState(unplayed == 0, TimeSpan.Zero, null, unplayed, false),
        };

        private static MediaItem Episode(int number, bool played, TimeSpan position = default) => new MediaItem
        {
            Id = "episode-" + number,
            Kind = ItemKind.Episode,
            IndexNumber = number,
            WatchState = new WatchState(played, position, null, null, false),
        };

        [Test]
        public void A_series_opens_on_the_first_season_with_episodes_left()
        {
            var seasons = new[] { Season(0, 4), Season(1, 0), Season(2, 3), Season(3, 10) };

            Assert.That(SeriesGuide.StartingSeason(seasons)?.Id, Is.EqualTo("season-2"));
        }

        [Test]
        public void A_watched_series_opens_on_its_first_season_not_the_specials()
        {
            Assert.That(SeriesGuide.StartingSeason(new[] { Season(0, 0), Season(1, 0), Season(2, 0) })?.Id, Is.EqualTo("season-1"));
            Assert.That(SeriesGuide.StartingSeason(new[] { Season(0, 2) })?.Id, Is.EqualTo("season-0"));
            Assert.That(SeriesGuide.StartingSeason(Array.Empty<MediaItem>()), Is.Null);
        }

        [Test]
        public void The_next_episode_is_the_first_not_watched_including_one_started()
        {
            var episodes = new[] { Episode(1, true), Episode(2, false, TimeSpan.FromMinutes(5)), Episode(3, false) };

            Assert.That(SeriesGuide.NextEpisode(episodes)?.Id, Is.EqualTo("episode-2"));
            Assert.That(SeriesGuide.NextEpisode(new[] { Episode(1, true) }), Is.Null);
        }
    }
}
