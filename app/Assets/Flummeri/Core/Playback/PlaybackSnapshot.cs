using System;
using System.Collections.Generic;

namespace Flummeri.Core.Playback
{
    public enum PlaybackStatus
    {
        Idle,
        Buffering,
        Ready,
        Ended,
        Failed,
    }

    /// <summary>An audio track the user can choose. The id is the player's, stable while the video is open.</summary>
    public sealed record AudioTrack(string Id, string Label, string? Language, bool Selected);

    /// <summary>The player's state at one moment, cheap to read every frame.</summary>
    public sealed record PlaybackSnapshot(
        PlaybackStatus Status,
        bool IsPlaying,
        TimeSpan Position,
        TimeSpan Duration,
        TimeSpan Buffered,
        IReadOnlyList<AudioTrack> AudioTracks,
        string? Error)
    {
        public static readonly PlaybackSnapshot Idle = new PlaybackSnapshot(
            PlaybackStatus.Idle, false, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, Array.Empty<AudioTrack>(), null);
    }
}
