using System;
using System.Collections.Generic;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Playback;
using Flummeri.Rendering;
using Flummeri.UI.Localization;
using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// Sets the picture dials from the film itself: shadows to the room's black,
    /// highlights to the house white (<see cref="PictureAdjustments.TunedTo"/>).
    /// From random frames through the film (automatically for a new film, or when
    /// asked), or from the paused frame.
    /// Frames are read from the server alongside playback; if the user moves a dial
    /// before the result is in, their setting wins.
    /// </summary>
    public sealed class PictureTuner : IDisposable
    {
        private readonly PlaybackSession _session;
        private readonly JellyfinClient _client;
        private readonly IFrameGrabber _grabber;
        private IFrameGrab? _grab;
        private int _wanted;
        private bool _fromFrame;
        private bool _autoPending;
        private PictureAdjustments? _startedWith;

        public PictureTuner(PlaybackSession session, JellyfinClient client, IFrameGrabber grabber)
        {
            _session = session;
            _client = client;
            _grabber = grabber;
        }

        /// <summary>What tuning is doing or last did, for the user; null before it's been asked.</summary>
        public string? Status { get; private set; }

        public bool StatusIsError { get; private set; }

        public bool IsBusy => _grab != null || _autoPending;

        /// <summary>Tuning can work here: the compositor can adjust colour.</summary>
        public static bool Available => VideoLayers.CanAdjustColour;

        /// <summary>
        /// Tuning can work for this film: it reads frames from the file, which
        /// for a film whose video the server converts would need a decoder the
        /// headset lacks (converted audio doesn't matter).
        /// </summary>
        public bool CanTune => Available && _session.Stream.Conversion != Conversion.Video;

        /// <summary>The paused frame can be tuned from (not while playing: the frame keeps changing).</summary>
        public bool CanTuneFromFrame => CanTune && !IsBusy && !_session.Snapshot.IsPlaying
            && _session.Snapshot.Status == PlaybackStatus.Ready;

        /// <summary>The film can be tuned from frames through it, playing or paused.</summary>
        public bool CanTuneFilm => CanTune && !IsBusy && _session.Snapshot.Status == PlaybackStatus.Ready;

        /// <summary>Raised when tuning has set the dials (so they can be kept for the film).</summary>
        public event Action? Tuned;

        /// <summary>Tunes from random frames once the film is playing.</summary>
        public void TuneAutomatically()
        {
            if (CanTune)
            {
                _autoPending = true;
            }
        }

        public void TuneFilm()
        {
            if (CanTuneFilm)
            {
                BeginFilm();
            }
        }

        public void TuneFromFrame()
        {
            if (CanTuneFromFrame)
            {
                Begin(new[] { _session.Snapshot.Position }, fromFrame: true);
            }
        }

        /// <summary>Once a frame.</summary>
        public void Tick()
        {
            if (_autoPending && _session.Snapshot.Status == PlaybackStatus.Ready)
            {
                _autoPending = false;
                BeginFilm();
            }

            if (_grab == null)
            {
                return;
            }

            switch (_grab.Status)
            {
                case FrameGrabStatus.Running:
                    if (!_fromFrame)
                    {
                        Report(Strings.Get("player.picture.tuning", _grab.Frames, _wanted));
                    }

                    break;
                case FrameGrabStatus.Done:
                    Finish(_grab.Pixels);
                    break;
                default:
                    Report(Strings.Get("player.picture.tuneFailed", _grab.Error ?? string.Empty), error: true);
                    End();
                    break;
            }
        }

        public void Dispose() => End();

        private void BeginFilm()
        {
            var runtime = _session.Item.RunTime ?? _session.Snapshot.Duration;
            Begin(TuningFrames.Pick(runtime, new System.Random()), fromFrame: false);
        }

        private void Begin(IReadOnlyList<TimeSpan> times, bool fromFrame)
        {
            if (times.Count == 0)
            {
                return;
            }

            End();
            _wanted = times.Count;
            _fromFrame = fromFrame;
            _startedWith = _session.View.Picture;
            Report(Strings.Get(fromFrame ? "player.picture.tuningFrame" : "player.picture.tuning", 0, _wanted));
            _grab = _grabber.Start(_client.GetDirectStreamUrl(_session.Item.Id), _client.StreamHeaders(), times, exact: fromFrame);
        }

        private void Finish(IReadOnlyList<int> pixels)
        {
            var frames = _grab?.Frames ?? 0;
            var startedWith = _startedWith;
            End();
            var current = _session.View.Picture;
            if (current != startedWith)
            {
                Report(Strings.Get("player.picture.tuneKept"));
                return;
            }

            var measured = PictureLevels.Measure(pixels);
            var tuned = measured is PictureLevels levels ? current.TunedTo(levels) : null;
            Debug.Log($"[FLUMMERI] Tuning from {frames} frame(s), {pixels.Count} pixels: black {measured?.Black:0.####}, " +
                $"white {measured?.White:0.####} -> {tuned?.ToString() ?? "unchanged"}");
            if (tuned == null)
            {
                Report(Strings.Get(_fromFrame ? "player.picture.tuneFlatFrame" : "player.picture.tuneFlat"), error: true);
                return;
            }

            _session.SetView(_session.View with { Picture = tuned });
            Report(_fromFrame ? Strings.Get("player.picture.tunedFrame") : Strings.Get("player.picture.tuned", frames));
            Tuned?.Invoke();
        }

        private void End()
        {
            _autoPending = false;
            _grab?.Dispose();
            _grab = null;
        }

        private void Report(string status, bool error = false)
        {
            Status = status;
            StatusIsError = error;
        }
    }
}
