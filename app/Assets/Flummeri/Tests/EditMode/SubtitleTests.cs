using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class SubtitleTests
    {
        private const string Srt = "﻿1\r\n00:00:01,000 --> 00:00:03,500\r\n<i>Somewhere,</i> {\\an8}someone\r\n<font color=\"#ffff00\">waits.</font>\r\n\r\n"
            + "2\n00:00:03,000 --> 00:00:05,000\nAn overlapping line.\n\n"
            + "3\n00:00:10.5 --> 00:00:09,000\nEnds before it starts.\n\n"
            + "4\n01:02:03,040 --> 01:02:04,000\nLate.\n";

        private static TimeSpan Seconds(double s) => TimeSpan.FromSeconds(s);

        [Test]
        public void Reads_srt_into_cues_keeping_only_simple_styling()
        {
            var track = SubtitleTrack.ParseSrt(Srt);

            Assert.That(track.Cues, Has.Count.EqualTo(3), "The cue ending before it starts is dropped.");
            Assert.That(track.Cues[0], Is.EqualTo(new SubtitleCue(Seconds(1), Seconds(3.5), "<i>Somewhere,</i> someone\nwaits.")));
            Assert.That(track.Cues[2].Start, Is.EqualTo(new TimeSpan(0, 1, 2, 3, 40)));
        }

        [Test]
        public void Shows_every_cue_on_at_a_moment_and_nothing_between()
        {
            var track = SubtitleTrack.ParseSrt(Srt);

            Assert.That(track.TextAt(Seconds(0.5)), Is.Null);
            Assert.That(track.TextAt(Seconds(2)), Is.EqualTo("<i>Somewhere,</i> someone\nwaits."));
            Assert.That(track.TextAt(Seconds(3.2)), Is.EqualTo("<i>Somewhere,</i> someone\nwaits.\nAn overlapping line."));
            Assert.That(track.TextAt(Seconds(4)), Is.EqualTo("An overlapping line."));
            Assert.That(track.TextAt(Seconds(5)), Is.Null, "A cue is gone at its end time.");
            Assert.That(SubtitleTrack.Empty.TextAt(Seconds(1)), Is.Null);
        }

        private static readonly MediaItem Film = new MediaItem
        {
            Id = "film",
            Streams = new[]
            {
                new ItemStream(ItemStreamKind.Audio, 1, "ac3", "fre", null, true, false, false, false),
                new ItemStream(ItemStreamKind.Subtitle, 2, "subrip", "eng", null, false, true, false, true),
                new ItemStream(ItemStreamKind.Subtitle, 3, "subrip", "eng", null, false, false, false, true),
                new ItemStream(ItemStreamKind.Subtitle, 4, "PGSSUB", "ger", null, true, false, false, false),
                new ItemStream(ItemStreamKind.Subtitle, 5, "subrip", "ger", null, false, false, true, true),
            },
        };

        [TestCase(SubtitleMode.None, "eng", null)]
        [TestCase(SubtitleMode.OnlyForced, "eng", 2)]
        [TestCase(SubtitleMode.Always, "eng", 3)]
        [TestCase(SubtitleMode.Always, "ger", 5)]
        [TestCase(SubtitleMode.Always, null, 3)]
        [TestCase(SubtitleMode.Smart, "eng", 3)]
        [TestCase(SubtitleMode.Smart, "fre", null)]
        [TestCase(SubtitleMode.Default, "eng", 2)]
        public void The_starting_subtitles_follow_the_users_jellyfin_mode(SubtitleMode mode, string? language, int? expected)
        {
            var preferences = new PlaybackPreferences("fre") { SubtitleMode = mode, SubtitleLanguage = language };

            Assert.That(SubtitleChoice.Initial(Film, preferences), Is.EqualTo(expected));
        }

        [Test]
        public void Picture_subtitles_are_listed_but_never_chosen()
        {
            var german = new PlaybackPreferences("fre") { SubtitleMode = SubtitleMode.Default, SubtitleLanguage = "ger" };

            Assert.That(SubtitleChoice.Tracks(Film), Has.Count.EqualTo(4));
            Assert.That(SubtitleChoice.Initial(Film, german), Is.EqualTo(2), "The default German track is pictures: the forced one shows.");
        }

        [Test]
        public async Task Subtitles_come_from_the_server_as_srt()
        {
            var transport = new FakeTransport().Reply(200, "1\n00:00:01,000 --> 00:00:02,000\nHello.\n");
            var client = new JellyfinClient(
                new Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));

            var track = await client.GetSubtitlesAsync("film", 3, CancellationToken.None);

            Assert.That(transport.Sent[0].Uri.AbsolutePath, Is.EqualTo("/Videos/film/film/Subtitles/3/Stream.srt"));
            Assert.That(track.TextAt(TimeSpan.FromSeconds(1.5)), Is.EqualTo("Hello."));
        }
    }
}
