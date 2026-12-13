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
    /// How a film reaches the player: the file as it is, or, when the headset
    /// has no decoder for its video (MPEG-2 home movies), converted by the
    /// server as it plays.
    /// </summary>
    public sealed class FilmStream
    {
        private readonly JellyfinClient _client;
        private readonly string _itemId;

        public FilmStream(JellyfinClient client, MediaItem item, bool onHeadset)
        {
            _client = client;
            _itemId = item.Id;
            Converted = onHeadset && VideoCodecs.NeedsConverting(item, AndroidVideoPlayer.DecodableVideoTypes);
        }

        /// <summary>Whether the server converts the film (so frames can't be read from the file to tune from).</summary>
        public bool Converted { get; }

        /// <summary>The stream to play; for a converted film, this starts the server's conversion.</summary>
        public Task<Uri> UrlAsync(CancellationToken cancellationToken) =>
            Converted ? _client.StartConversionAsync(_itemId, cancellationToken) : Task.FromResult(_client.GetDirectStreamUrl(_itemId));
    }
}
