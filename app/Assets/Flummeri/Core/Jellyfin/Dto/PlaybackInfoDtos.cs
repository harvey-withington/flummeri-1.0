using System;
using System.Collections.Generic;

// Wire shapes for POST /Items/{id}/PlaybackInfo (Jellyfin 12.4 OpenAPI), cut
// down to asking for a conversion: no direct play, one HLS transcoding profile.
namespace Flummeri.Core.Jellyfin.Dto
{
    internal sealed class PlaybackInfoRequestDto
    {
        public string? UserId { get; set; }

        public string? MediaSourceId { get; set; }

        public int? MaxStreamingBitrate { get; set; }

        public bool EnableDirectPlay { get; set; }

        public bool EnableDirectStream { get; set; }

        public bool EnableTranscoding { get; set; } = true;

        public bool AllowVideoStreamCopy { get; set; }

        public bool AllowAudioStreamCopy { get; set; } = true;

        public DeviceProfileDto? DeviceProfile { get; set; }
    }

    internal sealed class DeviceProfileDto
    {
        public string? Name { get; set; }

        public int? MaxStreamingBitrate { get; set; }

        // No direct play profiles (the server's default is none): this profile only converts.
        public TranscodingProfileDto[] TranscodingProfiles { get; set; } = Array.Empty<TranscodingProfileDto>();
    }

    /// <summary>H.264 in MPEG-TS segments over HLS, with audio Media3 decodes on the Quest.</summary>
    internal sealed class TranscodingProfileDto
    {
        public string Container { get; set; } = "ts";

        public string Type { get; set; } = "Video";

        public string VideoCodec { get; set; } = "h264";

        public string AudioCodec { get; set; } = "aac,ac3,eac3,mp3";

        public string Protocol { get; set; } = "hls";

        public string Context { get; set; } = "Streaming";

        public string MaxAudioChannels { get; set; } = "6";

        public bool BreakOnNonKeyFrames { get; set; } = true;
    }

    internal sealed class PlaybackInfoResponseDto
    {
        public List<MediaSourceInfoDto>? MediaSources { get; set; }

        public string? PlaySessionId { get; set; }

        public string? ErrorCode { get; set; }
    }

    internal sealed class MediaSourceInfoDto
    {
        public string? Id { get; set; }

        /// <summary>Relative to the server; carries the server's own session for the conversion.</summary>
        public string? TranscodingUrl { get; set; }
    }
}
