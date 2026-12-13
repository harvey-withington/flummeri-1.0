using System;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>A film the server converts as it plays: the HLS stream, and the server's play session (playback reports name it).</summary>
    public sealed record ConvertedStream(Uri Url, string? PlaySessionId);
}
