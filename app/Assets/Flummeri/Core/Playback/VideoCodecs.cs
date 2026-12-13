using System;
using System.Collections.Generic;
using Flummeri.Core.Library;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// Whether the headset can decode a film's video itself, or the server must
    /// convert it. The headset says which MIME types its decoders take; Jellyfin
    /// names codecs the ffmpeg way, so they're matched here.
    /// </summary>
    public static class VideoCodecs
    {
        private static readonly Dictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["h264"] = "video/avc",
            ["hevc"] = "video/hevc",
            ["av1"] = "video/av01",
            ["vp9"] = "video/x-vnd.on2.vp9",
            ["vp8"] = "video/x-vnd.on2.vp8",
            ["mpeg4"] = "video/mp4v-es",
            ["h263"] = "video/3gpp",
            ["mpeg2video"] = "video/mpeg2",
            ["mpeg1video"] = "video/mpeg2",
        };

        /// <summary>The Android MIME type for a Jellyfin codec name, or null for one Android has no decoder type for (VC-1, WMV, DivX 3…).</summary>
        public static string? MimeType(string codec) => MimeTypes.TryGetValue(codec, out var mime) ? mime : null;

        /// <summary>
        /// Whether <paramref name="item"/>'s video needs converting by the server:
        /// its codec is known and no decoder here takes it. An item whose codec
        /// the server didn't report is tried as it is.
        /// </summary>
        public static bool NeedsConverting(MediaItem item, IReadOnlyCollection<string> decodable)
        {
            if (string.IsNullOrEmpty(item.VideoCodec))
            {
                return false;
            }

            var mime = MimeType(item.VideoCodec!);
            return mime == null || !Contains(decodable, mime);
        }

        private static bool Contains(IReadOnlyCollection<string> types, string mime)
        {
            foreach (var type in types)
            {
                if (string.Equals(type, mime, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
