using System;
using System.Linq;
using Flummeri.Core.Jellyfin.Dto;
using Flummeri.Core.Library;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>Turns Jellyfin's wire shapes into the app's models.</summary>
    internal static class DtoMapper
    {
        public static MediaItem ToItem(BaseItemDto dto)
        {
            string? primaryTag = null;
            dto.ImageTags?.TryGetValue("Primary", out primaryTag);

            return new MediaItem
            {
                Id = dto.Id,
                Name = dto.Name ?? string.Empty,
                Kind = ToItemKind(dto.Type),
                Overview = string.IsNullOrWhiteSpace(dto.Overview) ? null : dto.Overview!.Trim(),
                ProductionYear = dto.ProductionYear,
                PremiereDate = dto.PremiereDate,
                DateAdded = dto.DateCreated,
                CommunityRating = dto.CommunityRating,
                RunTime = dto.RunTimeTicks is long ticks ? TimeSpan.FromTicks(ticks) : (TimeSpan?)null,
                FileName = FileNameOf(dto.Path),
                ServerVideo3DFormat = dto.Video3DFormat,
                FrameWidth = dto.Width,
                FrameHeight = dto.Height,
                IsHdr = dto.MediaStreams?.Any(stream =>
                    string.Equals(stream.Type, "Video", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(stream.VideoRange, "HDR", StringComparison.OrdinalIgnoreCase)) ?? false,
                VideoCodec = dto.MediaStreams?.FirstOrDefault(stream =>
                    string.Equals(stream.Type, "Video", StringComparison.OrdinalIgnoreCase))?.Codec,
                Streams = dto.MediaStreams?.Select(ToStream).ToArray() ?? Array.Empty<ItemStream>(),
                SeriesId = dto.SeriesId,
                SeriesName = dto.SeriesName,
                SeriesPrimaryImageTag = dto.SeriesPrimaryImageTag,
                SeasonId = dto.SeasonId,
                IndexNumber = dto.IndexNumber,
                ParentIndexNumber = dto.ParentIndexNumber,
                PrimaryImageAspectRatio = dto.PrimaryImageAspectRatio,
                PrimaryImageTag = primaryTag,
                Genres = dto.Genres?.ToArray() ?? Array.Empty<string>(),
                WatchState = ToWatchState(dto.UserData),
            };
        }

        public static ItemPage ToPage(BaseItemDtoQueryResult result) =>
            new ItemPage(result.Items.Select(ToItem).ToArray(), result.TotalRecordCount, result.StartIndex);

        public static MediaLibrary ToLibrary(BaseItemDto dto) =>
            new MediaLibrary(dto.Id, dto.Name ?? string.Empty, ToLibraryKind(dto.CollectionType));

        public static ItemKind ToItemKind(string? type) =>
            Enum.TryParse<ItemKind>(type, true, out var kind) && Enum.IsDefined(typeof(ItemKind), kind)
                ? kind
                : ItemKind.Unknown;

        public static LibraryKind ToLibraryKind(string? collectionType)
        {
            switch (collectionType?.ToLowerInvariant())
            {
                case null:
                case "":
                case "folders":
                case "unknown":
                    return LibraryKind.Mixed;
                case "movies":
                    return LibraryKind.Movies;
                case "tvshows":
                    return LibraryKind.TvShows;
                case "homevideos":
                    return LibraryKind.HomeVideos;
                case "musicvideos":
                    return LibraryKind.MusicVideos;
                case "boxsets":
                    return LibraryKind.BoxSets;
                default:
                    return LibraryKind.Other;
            }
        }

        private static WatchState ToWatchState(UserItemDataDto? data) =>
            data == null
                ? WatchState.Unwatched
                : new WatchState(
                    data.Played,
                    TimeSpan.FromTicks(data.PlaybackPositionTicks),
                    data.PlayedPercentage,
                    data.UnplayedItemCount,
                    data.IsFavorite);

        /// <summary>The last part of a server path, whether it uses / or \.</summary>
        private static ItemStream ToStream(MediaStreamDto dto) => new ItemStream(
            dto.Type?.ToLowerInvariant() switch
            {
                "video" => ItemStreamKind.Video,
                "audio" => ItemStreamKind.Audio,
                "subtitle" => ItemStreamKind.Subtitle,
                _ => ItemStreamKind.Other,
            },
            dto.Index,
            dto.Codec,
            string.IsNullOrWhiteSpace(dto.Language) ? null : dto.Language,
            string.IsNullOrWhiteSpace(dto.DisplayTitle) ? null : dto.DisplayTitle,
            dto.IsDefault,
            dto.IsForced,
            dto.IsExternal,
            dto.IsTextSubtitleStream);

        private static string? FileNameOf(string? path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var cut = path!.LastIndexOfAny(new[] { '/', '\\' });
            return cut < 0 ? path : path.Substring(cut + 1);
        }
    }
}
