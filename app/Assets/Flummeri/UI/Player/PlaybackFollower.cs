using System;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Playback;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// What follows a film as it plays: the reports that tell Jellyfin where
    /// the user is (<see cref="PlaybackReporter"/>) and the subtitles drawn on
    /// the picture (<see cref="FilmSubtitles"/>, <see cref="SubtitleView"/>),
    /// and whether it's playing, for the surroundings to dim. Fed once a frame
    /// while the film shows.
    /// </summary>
    public sealed class PlaybackFollower : IDisposable
    {
        private readonly PlaybackSession _session;
        private readonly Camera _head;
        private readonly SubtitleView _view;

        public PlaybackFollower(UiKit kit, JellyfinClient client, PlaybackSession session, PlaybackPreferences preferences, Camera head)
        {
            _session = session;
            _head = head;
            Reporter = new PlaybackReporter(client, session.Item.Id) { Conversion = session.Stream.Conversion };
            Subtitles = new FilmSubtitles(client, session.Item, preferences);
            _view = new SubtitleView(kit);
        }

        public PlaybackReporter Reporter { get; }

        public FilmSubtitles Subtitles { get; }

        public void Tick()
        {
            var snapshot = _session.Snapshot;
            Reporter.PlaySessionId = _session.Stream.PlaySessionId;
            Reporter.SubtitleStreamIndex = Subtitles.Chosen;
            Reporter.Update(Now, snapshot, _session.View.Speed);
            _view.Show(Subtitles.TextAt(snapshot.Position), _session.Surface, _head.transform.position);
            // Buffering (after a seek, say) is a pause in the frames, not in the film: the
            // surroundings stay as they were rather than flashing up and back down.
            if (snapshot.Status != PlaybackStatus.Buffering)
            {
                _session.SetPlaying(snapshot.IsPlaying);
            }
        }

        /// <summary>The library took over: no frames follow, so the pause is reported now and the lines go.</summary>
        public void Suspend()
        {
            Reporter.Paused(Now, _session.Snapshot.Position);
            _view.Show(null, null, Vector3.zero);
        }

        /// <summary>The film is closing: the stop is reported (read before the player goes; it's sent after).</summary>
        public void Dispose()
        {
            Reporter.Stop(_session.Snapshot.Position);
            Subtitles.Dispose();
            _view.Dispose();
        }

        // A steady clock for spacing the reports.
        private static TimeSpan Now => TimeSpan.FromSeconds(Time.unscaledTimeAsDouble);
    }
}
