using System;
using Flummeri.Core.Library;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class ResumeTests
    {
        private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

        private static MediaItem Item(TimeSpan position, TimeSpan? runTime, bool played = false) => new MediaItem
        {
            RunTime = runTime,
            WatchState = WatchState.Unwatched with { Played = played, Position = position },
        };

        [Test]
        public void Resumes_where_the_user_left_off()
        {
            Assert.That(Item(TimeSpan.FromMinutes(20), Hour).StartPosition, Is.EqualTo(TimeSpan.FromMinutes(20)));
        }

        [Test]
        public void Starts_from_the_beginning_with_no_resume_point_or_once_watched()
        {
            Assert.That(Item(TimeSpan.Zero, Hour).StartPosition, Is.EqualTo(TimeSpan.Zero));
            Assert.That(Item(TimeSpan.FromMinutes(20), Hour, played: true).StartPosition, Is.EqualTo(TimeSpan.Zero));
        }

        [Test]
        public void A_resume_point_near_or_past_the_end_starts_from_the_beginning()
        {
            // Past 90% Jellyfin counts it watched; past the end (another cut's point, synced) it would end at once.
            Assert.That(Item(TimeSpan.FromMinutes(55), Hour).StartPosition, Is.EqualTo(TimeSpan.Zero));
            Assert.That(Item(TimeSpan.FromMinutes(75), Hour).StartPosition, Is.EqualTo(TimeSpan.Zero));
        }

        [Test]
        public void Without_a_running_time_the_resume_point_is_trusted()
        {
            Assert.That(Item(TimeSpan.FromMinutes(75), null).StartPosition, Is.EqualTo(TimeSpan.FromMinutes(75)));
        }
    }
}
