namespace Flummeri.Core.Library
{
    /// <summary>
    /// How the user is looking at a library: its sort and direction (kept for the
    /// library), and the filters, search and A–Z jump (for this visit only).
    /// </summary>
    public sealed record LibraryView(LibrarySort Sort, bool Descending)
    {
        public static readonly LibraryView Default = new LibraryView(LibrarySort.DateAdded, true);

        public LibraryFilter Filter { get; init; } = LibraryFilter.None;

        public string? Search { get; init; }

        /// <summary>The A–Z jump's letter, used only while sorting by name.</summary>
        public string? StartsFrom { get; init; }

        /// <summary>Whether anything narrows the list (filters, search or a jump).</summary>
        public bool IsNarrowed => !Filter.IsEmpty || !string.IsNullOrWhiteSpace(Search) || StartsFrom != null;

        /// <summary>A new sort, run its natural way; a jump only makes sense by name.</summary>
        public LibraryView WithSort(LibrarySort sort) => this with
        {
            Sort = sort,
            Descending = LibrarySorts.NaturallyDescending(sort),
            StartsFrom = sort == LibrarySort.Title ? StartsFrom : null,
        };

        /// <summary>The same sort, filters cleared: what a library opens with.</summary>
        public LibraryView Reopened() => new LibraryView(Sort, Descending);

        /// <summary>The query for the first page of <paramref name="library"/>.</summary>
        public ItemQuery ToQuery(MediaLibrary library) => ItemQuery.ForLibrary(library) with
        {
            Sort = Sort,
            Descending = Descending,
            Filter = Filter,
            Search = string.IsNullOrWhiteSpace(Search) ? null : Search,
            StartsFrom = Sort == LibrarySort.Title && !Descending ? StartsFrom : null,
        };
    }
}
