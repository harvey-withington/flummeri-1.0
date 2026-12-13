using System;

namespace Flummeri.Core.Playback
{
    /// <summary>Where playback of one film is, as the server is told it.</summary>
    /// <param name="PlaySessionId">The server's session for a film it converts; null for one played as it is.</param>
    /// <param name="SubtitleStreamIndex">Jellyfin's index of the subtitles showing, or null for none.</param>
    public sealed record PlaybackReport(
        string ItemId,
        TimeSpan Position,
        bool IsPaused,
        Conversion Conversion,
        string? PlaySessionId,
        int? SubtitleStreamIndex);
}
