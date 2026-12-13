namespace Flummeri.Core.Library
{
    /// <summary>
    /// One stream of a film as Jellyfin lists it: video, an audio track or a
    /// subtitle track, in the file or (for subtitles) a file beside it.
    /// </summary>
    /// <param name="Index">Jellyfin's index for the stream: what playback reports and subtitle URLs name.</param>
    /// <param name="Codec">Jellyfin's (ffmpeg's) codec name: hevc, truehd, subrip, ass, pgssub…</param>
    /// <param name="Language">ISO 639-2 ("eng"), when the file says.</param>
    /// <param name="Title">Jellyfin's display title ("English - Dolby TrueHD 7.1 - Default").</param>
    /// <param name="IsExternal">A file beside the film (subtitles), not a stream inside it.</param>
    /// <param name="IsText">A subtitle the app can draw itself (SRT, ASS…), rather than pictures (PGS, VobSub).</param>
    public sealed record ItemStream(
        ItemStreamKind Kind,
        int Index,
        string? Codec,
        string? Language,
        string? Title,
        bool IsDefault,
        bool IsForced,
        bool IsExternal,
        bool IsText);
}
