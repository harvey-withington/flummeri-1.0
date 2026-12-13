using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Flummeri.Platform;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// How a film reaches the player: the file as it is, or converted by the
    /// server as it plays when the headset has no decoder for its video (MPEG-2
    /// home movies, re-encoded) or for any of its audio (DTS, TrueHD: the audio
    /// converted to Dolby Digital, the video copied as it is).
    /// </summary>
    public sealed class FilmStream
    {
        private readonly JellyfinClient _client;
        private readonly string _itemId;
        private readonly int? _audioTrack;

        /// <param name="audioLanguage">The user's audio language, for the track the server converts.</param>
        public FilmStream(JellyfinClient client, MediaItem item, bool onHeadset, string? audioLanguage)
        {
            _client = client;
            _itemId = item.Id;
            Conversion = onHeadset
                ? Conversions.For(item, AndroidVideoPlayer.DecodableVideoTypes, AndroidVideoPlayer.DecodableAudioTypes)
                : Conversion.None;
            _audioTrack = Conversion == Conversion.Audio ? AudioCodecs.TrackToConvert(item, audioLanguage) : null;
        }

        /// <summary>What the server converts (a converted video's frames can't be read from the file to tune from).</summary>
        public Conversion Conversion { get; }

        /// <summary>The server's session for the conversion, once it has started; reported with the playback.</summary>
        public string? PlaySessionId { get; private set; }

        /// <summary>The stream to play; for a converted film, this starts the server's conversion.</summary>
        public async Task<Uri> UrlAsync(CancellationToken cancellationToken)
        {
            if (Conversion == Conversion.None)
            {
                return _client.GetDirectStreamUrl(_itemId);
            }

            var stream = await _client.StartConversionAsync(_itemId, Conversion, _audioTrack, cancellationToken);
            PlaySessionId = stream.PlaySessionId;
            return stream.Url;
        }
    }
}
