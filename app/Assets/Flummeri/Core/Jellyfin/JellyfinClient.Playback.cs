using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin.Dto;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>Playing a film: its stream as it is or converted by the server, its library, and the playback reports.</summary>
    public sealed partial class JellyfinClient : IPlaybackReports
    {
        // Plenty for the old files whose video is converted; the LAN carries it easily.
        private const int VideoConversionBitrate = 20_000_000;

        // High enough that a 4K remux's video is copied, never re-encoded to fit, when only its audio is converted.
        private const int AudioConversionBitrate = 400_000_000;

        /// <summary>
        /// The original file, served as is (direct play: no transcoding). The
        /// player must send <see cref="StreamHeaders"/> with every request.
        /// </summary>
        public Uri GetDirectStreamUrl(string itemId)
        {
            RequireSession();
            return BuildUri(
                $"Videos/{Uri.EscapeDataString(itemId)}/stream",
                Params(("static", "true"), ("mediaSourceId", itemId), ("deviceId", _client.DeviceId)));
        }

        /// <summary>
        /// Asks the server to convert a film as it plays, over HLS: its video to
        /// H.264 when the headset can't decode it, or only its audio (to AC-3 /
        /// E-AC-3, the video copied) when it can't decode any of its tracks.
        /// Send <see cref="StreamHeaders"/> with the stream. Seeking works: the
        /// server restarts at the segment asked for, and ends the conversion itself
        /// once nothing asks for segments.
        /// </summary>
        /// <param name="audioStreamIndex">The audio track to convert (Jellyfin's index), or null for the server's default.</param>
        public async Task<ConvertedStream> StartConversionAsync(
            string itemId, Conversion conversion, int? audioStreamIndex, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var audioOnly = conversion == Conversion.Audio;
            var bitrate = audioOnly ? AudioConversionBitrate : VideoConversionBitrate;
            var request = new PlaybackInfoRequestDto
            {
                UserId = session.UserId,
                MediaSourceId = itemId,
                MaxStreamingBitrate = bitrate,
                AllowVideoStreamCopy = audioOnly,
                AudioStreamIndex = audioStreamIndex,
                DeviceProfile = new DeviceProfileDto
                {
                    Name = ClientInfo.FlummeriClientName,
                    MaxStreamingBitrate = bitrate,
                    TranscodingProfiles = new[] { audioOnly ? TranscodingProfileDto.ForAudio() : TranscodingProfileDto.ForVideo() },
                },
            };
            var answer = await SendAsync<PlaybackInfoResponseDto>(
                HttpVerb.Post, $"Items/{Uri.EscapeDataString(itemId)}/PlaybackInfo", null, request, cancellationToken);
            var url = answer.MediaSources?.FirstOrDefault(s => !string.IsNullOrEmpty(s.TranscodingUrl))?.TranscodingUrl;
            if (url == null)
            {
                throw new JellyfinException(
                    JellyfinErrorKind.Server, $"The server wouldn't convert this film{(answer.ErrorCode == null ? "" : $" ({answer.ErrorCode})")}.");
            }

            return new ConvertedStream(new Uri(ServerUrl.AbsoluteUri.TrimEnd('/') + "/" + url.TrimStart('/')), answer.PlaySessionId);
        }

        /// <summary>
        /// The library an item is in (for its default format), however deep:
        /// the nearest of its ancestors that is one; null for an item in none.
        /// </summary>
        public async Task<MediaLibrary?> GetLibraryOfAsync(string itemId, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var ancestors = await SendAsync<List<BaseItemDto>>(
                HttpVerb.Get, $"Items/{Uri.EscapeDataString(itemId)}/Ancestors", Params(("userId", session.UserId)), null, cancellationToken);
            var library = ancestors.FirstOrDefault(a => a.Type == "CollectionFolder");
            return library == null ? null : DtoMapper.ToLibrary(library);
        }

        /// <summary>
        /// A text subtitle track as SubRip, whatever it is in the file or beside
        /// it. For one inside the file the server reads it out of the whole file
        /// the first time, which can take a while.
        /// </summary>
        public async Task<SubtitleTrack> GetSubtitlesAsync(string itemId, int index, CancellationToken cancellationToken)
        {
            RequireSession();
            var id = Uri.EscapeDataString(itemId);
            var response = await SendRequestAsync(
                HttpVerb.Get, $"Videos/{id}/{id}/Subtitles/{Invariant(index)}/Stream.srt", null, null, cancellationToken, "text/plain");
            return SubtitleTrack.ParseSrt(response.Body);
        }

        /// <summary>Headers for requests the player makes itself, carrying the token.</summary>
        public IReadOnlyDictionary<string, string> StreamHeaders() =>
            new Dictionary<string, string> { [AuthorizationHeader.Name] = AuthorizationHeader.Build(_client, RequireSession().AccessToken) };

        public Task ReportStartedAsync(PlaybackReport report, CancellationToken cancellationToken) =>
            Report("Sessions/Playing", report, cancellationToken);

        public Task ReportProgressAsync(PlaybackReport report, CancellationToken cancellationToken) =>
            Report("Sessions/Playing/Progress", report, cancellationToken);

        public Task ReportStoppedAsync(PlaybackReport report, CancellationToken cancellationToken) =>
            Report("Sessions/Playing/Stopped", report, cancellationToken);

        private Task Report(string path, PlaybackReport report, CancellationToken cancellationToken)
        {
            RequireSession();
            var body = new PlaybackReportDto
            {
                ItemId = report.ItemId,
                MediaSourceId = report.ItemId,
                PositionTicks = report.Position.Ticks,
                IsPaused = report.IsPaused,
                PlayMethod = report.Conversion == Conversion.None ? "DirectPlay" : "Transcode",
                PlaySessionId = report.PlaySessionId,
                SubtitleStreamIndex = report.SubtitleStreamIndex,
            };
            return SendWithoutAnswerAsync(HttpVerb.Post, path, body, cancellationToken);
        }
    }
}
