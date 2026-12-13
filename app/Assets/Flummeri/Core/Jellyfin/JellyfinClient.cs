using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin.Dto;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Newtonsoft.Json;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>
    /// The Jellyfin REST calls FLUMMERI makes, written against the server's
    /// 12.4 OpenAPI spec. Immutable: signing in returns a session, and
    /// <see cref="WithSession"/> gives a client that sends its token.
    /// </summary>
    /// <remarks>
    /// Awaits here deliberately don't use ConfigureAwait(false): the Unity
    /// transport must be called from the main thread, so continuations stay
    /// on the caller's context.
    /// </remarks>
    public sealed class JellyfinClient
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
            DateParseHandling = DateParseHandling.DateTimeOffset,
        };

        private readonly ClientInfo _client;
        private readonly IHttpTransport _transport;

        public JellyfinClient(Uri serverUrl, ClientInfo client, IHttpTransport transport, AuthSession? session = null)
        {
            ServerUrl = serverUrl ?? throw new ArgumentNullException(nameof(serverUrl));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            Session = session;
        }

        public Uri ServerUrl { get; }

        public AuthSession? Session { get; }

        public JellyfinClient WithSession(AuthSession session) => new JellyfinClient(ServerUrl, _client, _transport, session);

        public async Task<ServerInfo> GetServerInfoAsync(CancellationToken cancellationToken)
        {
            var dto = await SendAsync<PublicSystemInfoDto>(HttpVerb.Get, "System/Info/Public", null, null, cancellationToken);
            if (dto.Id == null || dto.Version == null)
            {
                throw new JellyfinException(JellyfinErrorKind.InvalidResponse, "This doesn't look like a Jellyfin server.");
            }

            return new ServerInfo(dto.Id, dto.ServerName ?? string.Empty, dto.Version);
        }

        public Task<bool> IsQuickConnectEnabledAsync(CancellationToken cancellationToken) =>
            SendAsync<bool>(HttpVerb.Get, "QuickConnect/Enabled", null, null, cancellationToken);

        internal Task<QuickConnectResultDto> InitiateQuickConnectAsync(CancellationToken cancellationToken) =>
            SendAsync<QuickConnectResultDto>(HttpVerb.Post, "QuickConnect/Initiate", null, null, cancellationToken);

        internal Task<QuickConnectResultDto> GetQuickConnectStateAsync(string secret, CancellationToken cancellationToken) =>
            SendAsync<QuickConnectResultDto>(HttpVerb.Get, "QuickConnect/Connect", Params(("secret", secret)), null, cancellationToken);

        public async Task<AuthSession> AuthenticateWithQuickConnectAsync(string secret, CancellationToken cancellationToken)
        {
            var result = await SendAsync<AuthenticationResultDto>(
                HttpVerb.Post, "Users/AuthenticateWithQuickConnect", null, new { Secret = secret }, cancellationToken);
            return ToSession(result);
        }

        public async Task<AuthSession> AuthenticateByNameAsync(string userName, string password, CancellationToken cancellationToken)
        {
            var result = await SendAsync<AuthenticationResultDto>(
                HttpVerb.Post, "Users/AuthenticateByName", null, new { Username = userName.Trim(), Pw = password }, cancellationToken);
            return ToSession(result);
        }

        public async Task<IReadOnlyList<MediaLibrary>> GetLibrariesAsync(CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get, "UserViews", Params(("userId", session.UserId)), null, cancellationToken);
            return result.Items.Select(DtoMapper.ToLibrary).ToArray();
        }

        public async Task<ItemPage> GetItemsAsync(ItemQuery query, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var parameters = Params(("userId", session.UserId)).Concat(query.ToParameters());
            var result = await SendAsync<BaseItemDtoQueryResult>(HttpVerb.Get, "Items", parameters, null, cancellationToken);
            return DtoMapper.ToPage(result);
        }

        /// <summary>
        /// What a library's filters can offer: the genres, years, parental ratings,
        /// tags, studios and languages its items (of the kinds it lists) have.
        /// </summary>
        public async Task<FilterOptions> GetFilterOptionsAsync(MediaLibrary library, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var query = ItemQuery.ForLibrary(library);
            var scope = Params(("userId", session.UserId), ("parentId", library.Id)).ToList();
            if (query.Kinds.Count > 0)
            {
                scope.AddRange(Params(("includeItemTypes", string.Join(",", query.Kinds))));
            }

            var legacy = await SendAsync<QueryFiltersLegacyDto>(HttpVerb.Get, "Items/Filters", scope, null, cancellationToken);
            var current = await SendAsync<QueryFiltersDto>(
                HttpVerb.Get, "Items/Filters2", scope.Concat(Params(("recursive", "true"))), null, cancellationToken);
            var studios = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get, "Studios", scope.Concat(Params(("enableImages", "false"))), null, cancellationToken);

            return new FilterOptions
            {
                Genres = Names(legacy.Genres),
                Years = (legacy.Years ?? new List<int>()).Distinct().OrderByDescending(y => y).ToArray(),
                ParentalRatings = Names(legacy.OfficialRatings),
                Tags = Names(legacy.Tags),
                Studios = Names(studios.Items.Select(s => s.Name)),
                AudioLanguages = Languages(current.AudioLanguages),
                SubtitleLanguages = Languages(current.SubtitleLanguages),
            };
        }

        private static string[] Names(IEnumerable<string?>? names) =>
            (names ?? Enumerable.Empty<string?>())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();

        private static LanguageOption[] Languages(IEnumerable<NameValuePairDto>? pairs) =>
            (pairs ?? Enumerable.Empty<NameValuePairDto>())
                .Where(p => !string.IsNullOrWhiteSpace(p.Value))
                .Select(p => new LanguageOption(string.IsNullOrWhiteSpace(p.Name) ? p.Value! : p.Name!, p.Value!))
                .GroupBy(l => l.Code, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(l => l.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();

        public async Task<ItemPage> GetSeasonsAsync(string seriesId, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                $"Shows/{Uri.EscapeDataString(seriesId)}/Seasons",
                Params(("userId", session.UserId), ("isMissing", "false"), ("enableUserData", "true"),
                    ("fields", ItemQuery.ListFields)),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }

        /// <summary>One season's episodes; fetched per season so long series stay quick.</summary>
        public async Task<ItemPage> GetEpisodesAsync(string seriesId, string seasonId, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                $"Shows/{Uri.EscapeDataString(seriesId)}/Episodes",
                Params(("userId", session.UserId), ("seasonId", seasonId), ("isMissing", "false"),
                    ("enableUserData", "true"), ("fields", ItemQuery.ListFields + ",Overview")),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }

        public async Task<ItemPage> GetContinueWatchingAsync(int limit, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                "UserItems/Resume",
                Params(("userId", session.UserId), ("limit", Invariant(limit)),
                    ("includeItemTypes", "Movie,Episode,Video"), ("enableUserData", "true"),
                    ("fields", ItemQuery.ListFields)),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }

        public async Task<ItemPage> GetNextUpAsync(int limit, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                "Shows/NextUp",
                Params(("userId", session.UserId), ("limit", Invariant(limit)), ("enableResumable", "false"),
                    ("enableUserData", "true"), ("fields", ItemQuery.ListFields)),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }

        /// <summary>One item with everything a player needs: its file name and frame size.</summary>
        public async Task<MediaItem> GetItemAsync(string itemId, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var dto = await SendAsync<BaseItemDto>(
                HttpVerb.Get, $"Items/{Uri.EscapeDataString(itemId)}", Params(("userId", session.UserId)), null, cancellationToken);
            return DtoMapper.ToItem(dto);
        }

        /// <summary>The signed-in user's playback settings from their Jellyfin account.</summary>
        public async Task<PlaybackPreferences> GetPlaybackPreferencesAsync(CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var user = await SendAsync<UserDto>(
                HttpVerb.Get, $"Users/{Uri.EscapeDataString(session.UserId)}", null, null, cancellationToken);
            var language = user.Configuration?.AudioLanguagePreference;
            return new PlaybackPreferences(string.IsNullOrWhiteSpace(language) ? null : language!.Trim());
        }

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
        /// Asks the server to convert a film the headset can't decode, as it
        /// plays: H.264 video in HLS segments, audio copied where the player
        /// takes it as is. Returns the stream to play (send <see cref="StreamHeaders"/>
        /// with it). Seeking works: the server restarts at the segment asked for,
        /// and ends the conversion itself once nothing asks for segments.
        /// </summary>
        public async Task<Uri> StartConversionAsync(string itemId, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var request = new PlaybackInfoRequestDto
            {
                UserId = session.UserId,
                MediaSourceId = itemId,
                MaxStreamingBitrate = ConvertedBitrate,
                DeviceProfile = new DeviceProfileDto
                {
                    Name = ClientInfo.FlummeriClientName,
                    MaxStreamingBitrate = ConvertedBitrate,
                    TranscodingProfiles = new[] { new TranscodingProfileDto() },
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

            return new Uri(ServerUrl.AbsoluteUri.TrimEnd('/') + "/" + url.TrimStart('/'));
        }
        /// <summary>Headers for requests the player makes itself, carrying the token.</summary>
        public IReadOnlyDictionary<string, string> StreamHeaders() =>
            new Dictionary<string, string> { [AuthorizationHeader.Name] = AuthorizationHeader.Build(_client, RequireSession().AccessToken) };

        /// <summary>
        /// A poster URL at the height it will be drawn. Jellyfin serves images
        /// without a token; the tag makes the URL change when the image does,
        /// so it can be cached by URL.
        /// </summary>
        public Uri GetPrimaryImageUrl(string itemId, string? imageTag, int fillHeight, int quality = 90) =>
            BuildUri(
                $"Items/{Uri.EscapeDataString(itemId)}/Images/Primary",
                Params(("fillHeight", Invariant(fillHeight)), ("quality", Invariant(quality)))
                    .Concat(imageTag == null ? Enumerable.Empty<KeyValuePair<string, string>>() : Params(("tag", imageTag!))));

        private AuthSession RequireSession() =>
            Session ?? throw new InvalidOperationException("Sign in before calling this.");

        private static AuthSession ToSession(AuthenticationResultDto result)
        {
            if (result.User == null || string.IsNullOrEmpty(result.AccessToken) || string.IsNullOrEmpty(result.ServerId))
            {
                throw new JellyfinException(JellyfinErrorKind.InvalidResponse, "Sign-in answer was incomplete.");
            }

            return new AuthSession(result.ServerId!, result.User.Id, result.User.Name ?? string.Empty, result.AccessToken!);
        }

        private async Task<T> SendAsync<T>(
            HttpVerb verb,
            string path,
            IEnumerable<KeyValuePair<string, string>>? query,
            object? body,
            CancellationToken cancellationToken)
        {
            var headers = new Dictionary<string, string>
            {
                [AuthorizationHeader.Name] = AuthorizationHeader.Build(_client, Session?.AccessToken),
                ["Accept"] = "application/json",
            };
            var json = body == null ? null : JsonConvert.SerializeObject(body, JsonSettings);
            var request = new HttpRequest(verb, BuildUri(path, query), headers, json);

            HttpResponse response;
            try
            {
                response = await _transport.SendAsync(request, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                throw new JellyfinException(JellyfinErrorKind.Network, $"Couldn't reach {ServerUrl.Host}.", null, e);
            }

            if (!response.IsSuccess)
            {
                throw ErrorFor(response.StatusCode, path);
            }


            try
            {
                var value = JsonConvert.DeserializeObject<T>(response.Body, JsonSettings);
                if (value == null)
                {
                    throw new JsonSerializationException("Empty body.");
                }

                return value;
            }
            catch (JsonException e)
            {
                throw new JellyfinException(
                    JellyfinErrorKind.InvalidResponse, $"Couldn't read the answer from {path}.", response.StatusCode, e);
            }
        }

        private static JellyfinException ErrorFor(int status, string path)
        {
            var kind = status == 401 || status == 403 ? JellyfinErrorKind.Unauthorized
                : status == 404 ? JellyfinErrorKind.NotFound
                : JellyfinErrorKind.Server;
            return new JellyfinException(kind, $"{path} returned HTTP {status}.", status);
        }

        private Uri BuildUri(string path, IEnumerable<KeyValuePair<string, string>>? query)
        {
            var url = ServerUrl.AbsoluteUri.TrimEnd('/') + "/" + path;
            var pairs = query?.Select(p => Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)).ToArray();
            return new Uri(pairs == null || pairs.Length == 0 ? url : url + "?" + string.Join("&", pairs));
        }

        private static IEnumerable<KeyValuePair<string, string>> Params(params (string Key, string Value)[] pairs) =>
            pairs.Select(p => new KeyValuePair<string, string>(p.Key, p.Value));

        private static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);

        // Plenty for the old files that need converting; the LAN carries it easily.
        private const int ConvertedBitrate = 20_000_000;
    }
}
