using System;
using System.Threading;
using System.Threading.Tasks;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// Tells the server about one film's playback, so its watched state and
    /// resume point follow the user to other apps (and Plex): started once the
    /// film is ready, progress every <see cref="ProgressInterval"/> and at once on
    /// a pause, play or seek, stopped when the user leaves it or it ends (near the
    /// end, the server marks it watched). Fed the player's state once a frame.
    /// Reports go one at a time, in order; one that fails is kept in
    /// <see cref="LastError"/> for the controls to show, and playback carries on.
    /// </summary>
    public sealed class PlaybackReporter
    {
        public static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(10);

        // Further than this from where playback should be since the last report, it was a seek.
        private static readonly TimeSpan SeekTolerance = TimeSpan.FromSeconds(3);

        private readonly IPlaybackReports _reports;
        private readonly string _itemId;
        private bool _started;
        private TimeSpan _sentAt;
        private TimeSpan _sentPosition;
        private bool _sentPaused;
        private int? _sentSubtitles;

        public PlaybackReporter(IPlaybackReports reports, string itemId)
        {
            _reports = reports;
            _itemId = itemId;
        }

        /// <summary>What the server converts, and its session for that: set before the film starts.</summary>
        public Conversion Conversion { get; set; }

        public string? PlaySessionId { get; set; }

        /// <summary>Jellyfin's index of the subtitles showing, or null; a change is reported at once.</summary>
        public int? SubtitleStreamIndex { get; set; }

        /// <summary>Why the last report failed; null once one gets through.</summary>
        public Exception? LastError { get; private set; }

        /// <summary>The reports still on their way, in order (finished when all have been sent or failed).</summary>
        public Task Pending { get; private set; } = Task.CompletedTask;

        /// <param name="now">A steady clock (time since the app started), for spacing the reports.</param>
        /// <param name="speed">The play speed, so a film at 2× isn't taken for one being seeked.</param>
        public void Update(TimeSpan now, PlaybackSnapshot snapshot, float speed)
        {
            if (snapshot.Status == PlaybackStatus.Ended)
            {
                Stop(snapshot.Duration > TimeSpan.Zero ? snapshot.Duration : snapshot.Position);
                return;
            }

            var paused = !snapshot.IsPlaying;
            if (!_started)
            {
                if (snapshot.Status == PlaybackStatus.Ready)
                {
                    _started = true;
                    Send(_reports.ReportStartedAsync, Report(snapshot.Position, paused), now);
                }

                return;
            }

            var since = now - _sentAt;
            var expected = _sentPaused ? _sentPosition : _sentPosition + TimeSpan.FromTicks((long)(since.Ticks * speed));
            var seeked = (snapshot.Position - expected).Duration() > SeekTolerance;
            if (paused != _sentPaused || seeked || since >= ProgressInterval || SubtitleStreamIndex != _sentSubtitles)
            {
                Send(_reports.ReportProgressAsync, Report(snapshot.Position, paused), now);
            }
        }

        /// <summary>
        /// The film was paused where no frame update follows (the library took
        /// over): reported now, rather than when the player is next looked at.
        /// </summary>
        public void Paused(TimeSpan now, TimeSpan position)
        {
            if (_started && !_sentPaused)
            {
                Send(_reports.ReportProgressAsync, Report(position, paused: true), now);
            }
        }

        /// <summary>The user left the film (or it ended) at <paramref name="position"/>; nothing is sent if it never started.</summary>
        public void Stop(TimeSpan position)
        {
            if (!_started)
            {
                return;
            }

            _started = false;
            Send(_reports.ReportStoppedAsync, Report(position, paused: true), _sentAt);
        }

        private PlaybackReport Report(TimeSpan position, bool paused) =>
            new PlaybackReport(_itemId, position, paused, Conversion, PlaySessionId, SubtitleStreamIndex);

        private void Send(Func<PlaybackReport, CancellationToken, Task> call, PlaybackReport report, TimeSpan now)
        {
            _sentAt = now;
            _sentPosition = report.Position;
            _sentPaused = report.IsPaused;
            _sentSubtitles = report.SubtitleStreamIndex;
            Pending = SendAfterAsync(Pending, call, report);
        }

        // After the report before it, whatever became of that one. Not cancelled with the
        // film: the stop report goes out as the player closes.
        private async Task SendAfterAsync(Task previous, Func<PlaybackReport, CancellationToken, Task> call, PlaybackReport report)
        {
            await previous;
            try
            {
                await call(report, CancellationToken.None);
                LastError = null;
            }
            catch (Exception e)
            {
                LastError = e;
            }
        }
    }
}
