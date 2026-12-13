using System.Collections.Generic;
using Flummeri.Core.Library;

namespace Flummeri.Core.Playback
{
    /// <summary>Picks what the server must convert for a film to play here: its video, only its audio, or nothing.</summary>
    public static class Conversions
    {
        public static Conversion For(MediaItem item, IReadOnlyCollection<string> decodableVideo, IReadOnlyCollection<string> decodableAudio) =>
            VideoCodecs.NeedsConverting(item, decodableVideo) ? Conversion.Video
            : AudioCodecs.NeedsConverting(item, decodableAudio) ? Conversion.Audio
            : Conversion.None;
    }
}
