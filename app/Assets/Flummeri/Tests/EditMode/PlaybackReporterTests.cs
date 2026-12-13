using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class PlaybackReporterTests
    {
        private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

        private static PlaybackSnapshot At(TimeSpan position, bool playing = true, PlaybackStatus status = PlaybackStatus.Ready) =>
            PlaybackSnapshot.Idle with { Status = status, IsPlaying = playing, Position = position, Duration = TimeSpan.FromMinutes(90) };

        private static TimeSpan Seconds(double s) => TimeSpan.FromSeconds(s);

        [Test]
        public void Starts_once_the_film_is_ready_then_reports_every_ten_seconds()
        {
            var reports = new RecordedReports();
            var reporter = new PlaybackReporter(reports, "film");

            reporter.Update(Seconds(0), At(Minute, status: PlaybackStatus.Buffering), 1f);
            Assert.That(reports.Calls, Is.Empty, "Nothing till the film is ready.");

            reporter.Update(Seconds(1), At(Minute), 1f);
            reporter.Update(Seconds(5), At(Minute + Seconds(4)), 1f);
            reporter.Update(Seconds(11), At(Minute + Seconds(10)), 1f);

            Assert.That(reports.Calls, Is.EqualTo(new[] { "started 01:00", "progress 01:10" }));
        }

        [Test]
        public void A_pause_or_a_seek_is_reported_at_once()
        {
            var reports = new RecordedReports();
            var reporter = new PlaybackReporter(reports, "film");
            reporter.Update(Seconds(0), At(Minute), 1f);

            reporter.Update(Seconds(2), At(Minute + Seconds(2), playing: false), 1f);
            reporter.Update(Seconds(4), At(Minute + Seconds(2), playing: false), 1f);
            reporter.Update(Seconds(5), At(Minute + Seconds(32), playing: false), 1f);

            Assert.That(reports.Calls, Is.EqualTo(new[] { "started 01:00", "progress 01:02 paused", "progress 01:32 paused" }));
        }

        [Test]
        public void Playing_fast_isnt_taken_for_a_seek()
        {
            var reports = new RecordedReports();
            var reporter = new PlaybackReporter(reports, "film");
            reporter.Update(Seconds(0), At(Minute), 2f);
            reporter.Update(Seconds(5), At(Minute + Seconds(10)), 2f);

            Assert.That(reports.Calls, Is.EqualTo(new[] { "started 01:00" }));
        }

        [Test]
        public void Stops_when_left_or_at_the_end_and_starts_again_if_played_again()
        {
            var reports = new RecordedReports();
            var reporter = new PlaybackReporter(reports, "film");
            reporter.Update(Seconds(0), At(Minute), 1f);
            reporter.Update(Seconds(1), At(TimeSpan.FromMinutes(90), playing: false, status: PlaybackStatus.Ended), 1f);
            reporter.Update(Seconds(2), At(TimeSpan.FromMinutes(90), playing: false, status: PlaybackStatus.Ended), 1f);
            reporter.Update(Seconds(3), At(Minute), 1f);
            reporter.Stop(Minute + Seconds(1));
            reporter.Stop(Minute + Seconds(1));

            Assert.That(reports.Calls, Is.EqualTo(new[] { "started 01:00", "stopped 1:30:00 paused", "started 01:00", "stopped 01:01 paused" }));
        }

        [Test]
        public void A_pause_for_the_library_is_reported_once_and_play_again_after()
        {
            var reports = new RecordedReports();
            var reporter = new PlaybackReporter(reports, "film");
            reporter.Update(Seconds(0), At(Minute), 1f);

            reporter.Paused(Seconds(3), Minute + Seconds(3));
            reporter.Paused(Seconds(4), Minute + Seconds(3));
            reporter.Update(Seconds(60), At(Minute + Seconds(3)), 1f);

            Assert.That(reports.Calls, Is.EqualTo(new[] { "started 01:00", "progress 01:03 paused", "progress 01:03" }));
        }

        [Test]
        public void A_failed_report_is_kept_till_one_gets_through()
        {
            var reports = new RecordedReports { FailNext = true };
            var reporter = new PlaybackReporter(reports, "film");
            reporter.Update(Seconds(0), At(Minute), 1f);
            Assert.That(reporter.LastError, Is.Not.Null);

            reporter.Update(Seconds(10), At(Minute + Seconds(10)), 1f);
            Assert.That(reporter.LastError, Is.Null);
        }

        [Test]
        public async Task Reports_go_to_the_sessions_endpoints_with_ticks_and_the_play_method()
        {
            var transport = new FakeTransport().Reply(204, string.Empty).Reply(204, string.Empty);
            var client = new JellyfinClient(
                new Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));
            var report = new PlaybackReport("film", Seconds(1), false, Conversion.Audio, "p1", null);

            await client.ReportStartedAsync(report, CancellationToken.None);
            await client.ReportStoppedAsync(report, CancellationToken.None);

            Assert.That(transport.Sent[0].Uri.AbsolutePath, Is.EqualTo("/Sessions/Playing"));
            Assert.That(transport.Sent[1].Uri.AbsolutePath, Is.EqualTo("/Sessions/Playing/Stopped"));
            Assert.That(transport.Sent[0].JsonBody, Does.Contain("\"PositionTicks\":10000000")
                .And.Contain("\"PlayMethod\":\"Transcode\"")
                .And.Contain("\"PlaySessionId\":\"p1\""));
        }

        private sealed class RecordedReports : IPlaybackReports
        {
            public List<string> Calls { get; } = new List<string>();

            public bool FailNext { get; set; }

            public Task ReportStartedAsync(PlaybackReport report, CancellationToken cancellationToken) => Record("started", report);

            public Task ReportProgressAsync(PlaybackReport report, CancellationToken cancellationToken) => Record("progress", report);

            public Task ReportStoppedAsync(PlaybackReport report, CancellationToken cancellationToken) => Record("stopped", report);

            private Task Record(string kind, PlaybackReport report)
            {
                var position = report.Position.TotalHours >= 1 ? report.Position.ToString(@"h\:mm\:ss") : report.Position.ToString(@"mm\:ss");
                Calls.Add($"{kind} {position}{(report.IsPaused ? " paused" : string.Empty)}");
                if (FailNext)
                {
                    FailNext = false;
                    return Task.FromException(new InvalidOperationException("Server down"));
                }

                return Task.CompletedTask;
            }
        }
    }
}
