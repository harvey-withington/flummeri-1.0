using System;
using System.Collections.Generic;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// Plays one video. The Quest implementation decodes into a compositor
    /// surface (decision 0003); where the picture goes is the implementation's
    /// business, not Core's. Commands return at once; read <see cref="Snapshot"/>
    /// each frame for the outcome.
    /// </summary>
    public interface IVideoPlayer : IDisposable
    {
        PlaybackSnapshot Snapshot { get; }

        void Open(Uri url, IReadOnlyDictionary<string, string> headers, TimeSpan start);

        void Play();

        void Pause();

        void SeekTo(TimeSpan position);

        void SelectAudioTrack(string trackId);

        /// <summary>
        /// The language to pick an audio track in (ISO 639, e.g. "eng"), or null for
        /// the headset's language. Set before <see cref="Open"/>; a track chosen
        /// with <see cref="SelectAudioTrack"/> still wins.
        /// </summary>
        void PreferAudioLanguage(string? language);

        /// <summary>
        /// Converts an HDR film to SDR on the GPU, so it looks as graded on the SDR
        /// compositor. Set before <see cref="Open"/>, and only for HDR films: it
        /// costs a pass over every frame. The size is the surface's, in pixels.
        /// </summary>
        void ToneMapHdr(bool on, int width, int height);

        /// <summary>Playback speed, 1 for normal; audio keeps its pitch.</summary>
        void SetSpeed(float speed);

        /// <summary>What the player is decoding and how (for the info page); not for every frame.</summary>
        DecoderInfo ReadDecoderInfo();
    }

    /// <summary>The decoders in use and the formats they were given; null until known.</summary>
    public sealed record DecoderInfo(
        string? VideoDecoder,
        string? VideoFormat,
        string? AudioDecoder,
        string? AudioFormat,
        long DroppedFrames,
        HdrHandling Hdr)
    {
        public static readonly DecoderInfo Unknown = new DecoderInfo(null, null, null, null, 0, HdrHandling.None);
    }
}
