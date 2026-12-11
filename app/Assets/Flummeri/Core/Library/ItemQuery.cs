using System;
using System.Collections.Generic;
using System.Linq;

namespace Flummeri.Core.Library
{
    /// <summary>The sort orders the browser offers. Date added is the default.</summary>
    public enum LibrarySort
    {
        DateAdded,
        ReleaseDate,
        Title,
        Rating,
    }

    /// <summary>One page of a library listing: what to include, how to sort and filter.</summary>
    public sealed record ItemQuery
    {
        public const int DefaultPageSize = 60;

        /// <summary>Fields every listing asks for: the path feeds format detection.</summary>
        internal const string ListFields = "Path,DateCreated,Genres,PrimaryImageAspectRatio";

        public string? ParentId { get; init; }

        public IReadOnlyList<ItemKind> Kinds { get; init; } = Array.Empty<ItemKind>();

        public bool Recursive { get; init; } = true;

        public LibrarySort Sort { get; init; } = LibrarySort.DateAdded;

        /// <summary>Newest, latest or highest first; Title sorts A to Z unless this is set.</summary>
        public bool Descending { get; init; } = true;

        public bool UnwatchedOnly { get; init; }

        public IReadOnlyList<string> Genres { get; init; } = Array.Empty<string>();

        public int StartIndex { get; init; }

        public int Limit { get; init; } = DefaultPageSize;

        /// <summary>The top level of a library: films for Movies, series for Shows.</summary>
        public static ItemQuery ForLibrary(MediaLibrary library)
        {
            switch (library.Kind)
            {
                case LibraryKind.Movies:
                    return new ItemQuery { ParentId = library.Id, Kinds = new[] { ItemKind.Movie } };
                case LibraryKind.TvShows:
                    return new ItemQuery { ParentId = library.Id, Kinds = new[] { ItemKind.Series } };
                case LibraryKind.HomeVideos:
                    return new ItemQuery { ParentId = library.Id, Kinds = new[] { ItemKind.Video } };
                case LibraryKind.MusicVideos:
                    return new ItemQuery { ParentId = library.Id, Kinds = new[] { ItemKind.MusicVideo } };
                case LibraryKind.Mixed:
                    return new ItemQuery
                    {
                        ParentId = library.Id,
                        Kinds = new[] { ItemKind.Movie, ItemKind.Series, ItemKind.Video },
                    };
                default:
                    return new ItemQuery { ParentId = library.Id, Recursive = false };
            }
        }

        /// <summary>Switches sort, with that sort's natural direction.</summary>
        public ItemQuery WithSort(LibrarySort sort) =>
            this with { Sort = sort, Descending = sort != LibrarySort.Title, StartIndex = 0 };

        public ItemQuery NextPage(ItemPage current) => this with { StartIndex = current.NextStartIndex };

        internal IEnumerable<KeyValuePair<string, string>> ToParameters()
        {
            var primaryOrder = Descending ? "Descending" : "Ascending";
            var (sortBy, tieBreakers) = SortFields(Sort);
            var sortOrder = string.Join(",", Enumerable.Repeat(primaryOrder, 1)
                .Concat(Enumerable.Repeat("Ascending", tieBreakers)));

            if (ParentId != null)
            {
                yield return Param("ParentId", ParentId);
            }

            if (Kinds.Count > 0)
            {
                yield return Param("IncludeItemTypes", string.Join(",", Kinds));
            }

            yield return Param("Recursive", Recursive ? "true" : "false");
            yield return Param("SortBy", sortBy);
            yield return Param("SortOrder", sortOrder);
            if (UnwatchedOnly)
            {
                yield return Param("IsPlayed", "false");
            }

            if (Genres.Count > 0)
            {
                yield return Param("Genres", string.Join("|", Genres));
            }

            yield return Param("Fields", ListFields);
            yield return Param("EnableImageTypes", "Primary,Thumb");
            yield return Param("ImageTypeLimit", "1");
            yield return Param("EnableUserData", "true");
            yield return Param("EnableTotalRecordCount", "true");
            yield return Param("StartIndex", StartIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
            yield return Param("Limit", Limit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>The Jellyfin sort fields, then how many tie-breakers follow the first.</summary>
        private static (string SortBy, int TieBreakers) SortFields(LibrarySort sort)
        {
            switch (sort)
            {
                case LibrarySort.DateAdded:
                    return ("DateCreated,SortName", 1);
                case LibrarySort.ReleaseDate:
                    return ("PremiereDate,ProductionYear,SortName", 2);
                case LibrarySort.Rating:
                    return ("CommunityRating,SortName", 1);
                default:
                    return ("SortName", 0);
            }
        }

        private static KeyValuePair<string, string> Param(string key, string value) =>
            new KeyValuePair<string, string>(key, value);
    }
}
