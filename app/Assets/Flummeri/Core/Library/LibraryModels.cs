using System;
using System.Collections.Generic;

namespace Flummeri.Core.Library
{
    /// <summary>The Jellyfin item types FLUMMERI deals with.</summary>
    public enum ItemKind
    {
        Unknown,
        Movie,
        Series,
        Season,
        Episode,
        Video,
        MusicVideo,
        BoxSet,
        Folder,
        CollectionFolder,
        Playlist,
    }

    /// <summary>What a library holds, from Jellyfin's collection type.</summary>
    public enum LibraryKind
    {
        /// <summary>A mixed-content library (Jellyfin reports no collection type).</summary>
        Mixed,
        Movies,
        TvShows,
        HomeVideos,
        MusicVideos,
        BoxSets,
        Other,
    }

    public sealed record ServerInfo(string Id, string Name, string Version);

    /// <summary>A signed-in user's session. The token never goes to logs or the repo.</summary>
    public sealed record AuthSession(string ServerId, string UserId, string UserName, string AccessToken);

    public sealed record MediaLibrary(string Id, string Name, LibraryKind Kind);

    public sealed record WatchState(bool Played, TimeSpan Position, double? PlayedPercentage, int? UnplayedCount, bool IsFavorite)
    {
        public static readonly WatchState Unwatched = new WatchState(false, TimeSpan.Zero, null, null, false);

        /// <summary>Started but not finished: shows a resume bar.</summary>
        public bool IsResumable => !Played && Position > TimeSpan.Zero;
    }

    public sealed record MediaItem
    {
        public string Id { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public ItemKind Kind { get; init; }

        /// <summary>The plot, where it was asked for (episodes).</summary>
        public string? Overview { get; init; }

        public int? ProductionYear { get; init; }

        public DateTimeOffset? PremiereDate { get; init; }

        public DateTimeOffset? DateAdded { get; init; }

        public float? CommunityRating { get; init; }

        public TimeSpan? RunTime { get; init; }

        /// <summary>
        /// Where playing starts: the resume point, or the beginning if there's none or it's
        /// past <see cref="MaxResumeFraction"/> of the running time. A point at or past the end
        /// (one synced from another app for a different cut, say) would end the film at once.
        /// </summary>
        public TimeSpan StartPosition =>
            WatchState.IsResumable && (RunTime is not { } runTime || WatchState.Position < TimeSpan.FromTicks((long)(runTime.Ticks * MaxResumeFraction)))
                ? WatchState.Position
                : TimeSpan.Zero;

        /// <summary>Jellyfin's own default: past 90% of the way through, a film counts as watched.</summary>
        public const double MaxResumeFraction = 0.9;

        /// <summary>The file name on the server, used to detect its 3D/VR format.</summary>
        public string? FileName { get; init; }

        /// <summary>Jellyfin's <c>Video3DFormat</c>, if the server set one.</summary>
        public string? ServerVideo3DFormat { get; init; }

        /// <summary>The video's frame size as stored: both eyes, for side-by-side or over-under.</summary>
        public int? FrameWidth { get; init; }

        public int? FrameHeight { get; init; }

        /// <summary>Whether the main video is HDR (Jellyfin's VideoRange); only known for a single item.</summary>
        public bool IsHdr { get; init; }

        /// <summary>The main video's codec as Jellyfin names it (h264, mpeg2video…); only known for a single item.</summary>
        public string? VideoCodec { get; init; }

        /// <summary>The file's video, audio and subtitle streams, in Jellyfin's order; only known for a single item.</summary>
        public IReadOnlyList<ItemStream> Streams { get; init; } = Array.Empty<ItemStream>();

        public string? SeriesId { get; init; }

        public string? SeriesName { get; init; }

        /// <summary>The series' poster (cache key) for an episode, which shows it in place of its own still among films.</summary>
        public string? SeriesPrimaryImageTag { get; init; }

        public string? SeasonId { get; init; }

        /// <summary>Episode number, or season number for a season.</summary>
        public int? IndexNumber { get; init; }

        /// <summary>Season number of an episode.</summary>
        public int? ParentIndexNumber { get; init; }

        public double? PrimaryImageAspectRatio { get; init; }

        /// <summary>Cache key for the poster; null when the item has none.</summary>
        public string? PrimaryImageTag { get; init; }

        public IReadOnlyList<string> Genres { get; init; } = Array.Empty<string>();

        public WatchState WatchState { get; init; } = WatchState.Unwatched;
    }

    public sealed record ItemPage(IReadOnlyList<MediaItem> Items, int TotalCount, int StartIndex)
    {
        public bool HasMore => StartIndex + Items.Count < TotalCount;

        public int NextStartIndex => StartIndex + Items.Count;
    }
}
