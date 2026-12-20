using System;
using System.Collections.Generic;

// Wire shapes from the Jellyfin 12.4 OpenAPI spec, cut down to the fields
// FLUMMERI reads. Newtonsoft.Json fills them by reflection (see link.xml).
// They stay internal: the rest of the app sees the models in Library/.
namespace Flummeri.Core.Jellyfin.Dto
{
    internal sealed class PublicSystemInfoDto
    {
        public string? Id { get; set; }

        public string? ServerName { get; set; }

        public string? Version { get; set; }
    }

    internal sealed class QuickConnectResultDto
    {
        public bool Authenticated { get; set; }

        public string Secret { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }

    internal sealed class AuthenticationResultDto
    {
        public UserDto? User { get; set; }

        public string? AccessToken { get; set; }

        public string? ServerId { get; set; }
    }

    internal sealed class UserDto
    {
        public string Id { get; set; } = string.Empty;

        public string? Name { get; set; }

        public bool HasPassword { get; set; }

        public UserConfigurationDto? Configuration { get; set; }
    }

    internal sealed class UserConfigurationDto
    {
        // ISO 639-2 (e.g. "eng"); empty when the user hasn't chosen.
        public string? AudioLanguagePreference { get; set; }

        public string? SubtitleLanguagePreference { get; set; }

        // Default, Always, OnlyForced, None or Smart.
        public string? SubtitleMode { get; set; }

        // Libraries left out of Latest media, and so out of Continue Watching and Next Up.
        public List<string>? LatestItemsExcludes { get; set; }
    }

    internal sealed class BaseItemDtoQueryResult
    {
        public List<BaseItemDto> Items { get; set; } = new List<BaseItemDto>();

        public int TotalRecordCount { get; set; }

        public int StartIndex { get; set; }
    }

    internal sealed class BaseItemDto
    {
        public string Id { get; set; } = string.Empty;

        public string? Name { get; set; }

        public string? Type { get; set; }

        public string? Overview { get; set; }

        public string? CollectionType { get; set; }

        public int? ProductionYear { get; set; }

        public DateTimeOffset? PremiereDate { get; set; }

        public DateTimeOffset? DateCreated { get; set; }

        public float? CommunityRating { get; set; }

        public long? RunTimeTicks { get; set; }

        public string? Path { get; set; }

        public string? Video3DFormat { get; set; }

        /// <summary>Frame size of a video's main stream, as stored (both eyes, for stereo).</summary>
        public int? Width { get; set; }

        public int? Height { get; set; }

        public string? SeriesId { get; set; }

        public string? SeriesName { get; set; }

        public string? SeriesPrimaryImageTag { get; set; }

        public string? SeasonId { get; set; }

        public int? IndexNumber { get; set; }

        public int? ParentIndexNumber { get; set; }

        public int? ChildCount { get; set; }

        public double? PrimaryImageAspectRatio { get; set; }

        public Dictionary<string, string>? ImageTags { get; set; }

        public List<string>? Genres { get; set; }

        public UserItemDataDto? UserData { get; set; }

        public List<MediaStreamDto>? MediaStreams { get; set; }
    }

    internal sealed class MediaStreamDto
    {
        public string? Type { get; set; }

        /// <summary>Jellyfin's (ffmpeg's) name for the codec: h264, hevc, mpeg2video…</summary>
        public string? Codec { get; set; }

        // "SDR" or "HDR" (HDR10, HLG, Dolby Vision...).
        public string? VideoRange { get; set; }

        public int Index { get; set; }

        public string? Language { get; set; }

        public string? DisplayTitle { get; set; }

        public bool IsDefault { get; set; }

        public bool IsForced { get; set; }

        public bool IsExternal { get; set; }

        public bool IsTextSubtitleStream { get; set; }
    }

    internal sealed class UserItemDataDto
    {
        public bool Played { get; set; }

        public long PlaybackPositionTicks { get; set; }

        public double? PlayedPercentage { get; set; }

        public int? UnplayedItemCount { get; set; }

        public bool IsFavorite { get; set; }
    }

    /// <summary>Items/Filters: what a library's items have, by name.</summary>
    internal sealed class QueryFiltersLegacyDto
    {
        public List<string>? Genres { get; set; }

        public List<string>? Tags { get; set; }

        public List<string>? OfficialRatings { get; set; }

        public List<int>? Years { get; set; }
    }

    /// <summary>Items/Filters2: the newer filters, with the languages the library's files carry.</summary>
    internal sealed class QueryFiltersDto
    {
        public List<NameValuePairDto>? AudioLanguages { get; set; }

        public List<NameValuePairDto>? SubtitleLanguages { get; set; }
    }

    internal sealed class NameValuePairDto
    {
        public string? Name { get; set; }

        public string? Value { get; set; }
    }
}
