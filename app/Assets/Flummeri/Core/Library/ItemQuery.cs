using System;
using System.Collections.Generic;
using System.Linq;

namespace Flummeri.Core.Library
{
    /// <summary>One page of a library listing: what to include, how to sort, filter and search.</summary>
    public sealed record ItemQuery
    {
        public const int DefaultPageSize = 60;

        /// <summary>Fields every listing asks for: the path feeds format detection.</summary>
        internal const string ListFields = "Path,DateCreated,Genres,PrimaryImageAspectRatio";

        public string? ParentId { get; init; }

        public IReadOnlyList<ItemKind> Kinds { get; init; } = Array.Empty<ItemKind>();

        public bool Recursive { get; init; } = true;

        public LibrarySort Sort { get; init; } = LibrarySort.DateAdded;

        /// <summary>Which way the sort runs; each sort starts its natural way (<see cref="LibrarySorts.NaturallyDescending"/>).</summary>
        public bool Descending { get; init; } = true;

        public LibraryFilter Filter { get; init; } = LibraryFilter.None;

        /// <summary>Words to find in names, or null for everything.</summary>
        public string? Search { get; init; }

        /// <summary>
        /// The A–Z jump: names from this letter on (with a name sort), or null
        /// for the whole list.
        /// </summary>
        public string? StartsFrom { get; init; }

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

        /// <summary>Switches sort, with that sort's natural direction, from the first page.</summary>
        public ItemQuery WithSort(LibrarySort sort) =>
            this with { Sort = sort, Descending = LibrarySorts.NaturallyDescending(sort), StartIndex = 0 };

        public ItemQuery NextPage(ItemPage current) => this with { StartIndex = current.NextStartIndex };

        internal IEnumerable<KeyValuePair<string, string>> ToParameters()
        {
            var primaryOrder = Descending ? "Descending" : "Ascending";
            var (sortBy, tieBreakers) = LibrarySorts.Fields(Sort);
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
            foreach (var parameter in Filter.ToParameters())
            {
                yield return parameter;
            }

            if (!string.IsNullOrWhiteSpace(Search))
            {
                yield return Param("SearchTerm", Search!.Trim());
            }

            if (!string.IsNullOrEmpty(StartsFrom))
            {
                yield return Param("NameStartsWithOrGreater", StartsFrom!);
            }

            yield return Param("Fields", ListFields);
            yield return Param("EnableImageTypes", "Primary,Thumb");
            yield return Param("ImageTypeLimit", "1");
            yield return Param("EnableUserData", "true");
            yield return Param("EnableTotalRecordCount", "true");
            yield return Param("StartIndex", StartIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
            yield return Param("Limit", Limit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        private static KeyValuePair<string, string> Param(string key, string value) =>
            new KeyValuePair<string, string>(key, value);
    }
}
