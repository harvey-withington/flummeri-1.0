using System;
using System.Collections.Generic;
using System.Linq;
using Flummeri.Core.Library;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// Whether the headset can decode any of a film's audio tracks itself. The
    /// player picks a track it can decode when there is one, so a film needs its
    /// audio converted only when every track is one the headset can't take
    /// (DTS and TrueHD on a Quest 3).
    /// </summary>
    public static class AudioCodecs
    {
        private static readonly Dictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["aac"] = "audio/mp4a-latm",
            ["ac3"] = "audio/ac3",
            ["eac3"] = "audio/eac3",
            ["ac4"] = "audio/ac4",
            ["mp3"] = "audio/mpeg",
            ["mp2"] = "audio/mpeg-l2",
            ["flac"] = "audio/flac",
            ["opus"] = "audio/opus",
            ["vorbis"] = "audio/vorbis",
            ["alac"] = "audio/alac",
            ["truehd"] = "audio/true-hd",
            ["dts"] = "audio/vnd.dts",
        };

        /// <summary>The Android MIME type for a Jellyfin audio codec name, or null for one not listed.</summary>
        public static string? MimeType(string codec) => MimeTypes.TryGetValue(codec, out var mime) ? mime : null;

        /// <summary>
        /// Whether <paramref name="item"/> has audio and none of its tracks can be
        /// decoded here. PCM always plays (Media3 needs no decoder for it), and a
        /// codec not listed is tried as it is rather than converted for nothing.
        /// </summary>
        public static bool NeedsConverting(MediaItem item, IReadOnlyCollection<string> decodable)
        {
            var tracks = item.Streams.Where(s => s.Kind == ItemStreamKind.Audio && !s.IsExternal).ToList();
            return tracks.Count > 0 && tracks.All(track => !CanDecode(track.Codec, decodable));
        }

        /// <summary>
        /// The audio track to convert (Jellyfin's index): the first in
        /// <paramref name="language"/> (ISO 639-2, as Jellyfin keeps it), else the
        /// file's default, else the first; null when the film has no audio.
        /// </summary>
        public static int? TrackToConvert(MediaItem item, string? language)
        {
            var tracks = item.Streams.Where(s => s.Kind == ItemStreamKind.Audio && !s.IsExternal).ToList();
            var chosen = (language == null ? null : tracks.FirstOrDefault(t => string.Equals(t.Language, language, StringComparison.OrdinalIgnoreCase)))
                ?? tracks.FirstOrDefault(t => t.IsDefault)
                ?? tracks.FirstOrDefault();
            return chosen?.Index;
        }

        private static bool CanDecode(string? codec, IReadOnlyCollection<string> decodable)
        {
            if (string.IsNullOrEmpty(codec) || codec!.StartsWith("pcm", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var mime = MimeType(codec);
            return mime == null || decodable.Any(type => string.Equals(type, mime, StringComparison.OrdinalIgnoreCase));
        }
    }
}
