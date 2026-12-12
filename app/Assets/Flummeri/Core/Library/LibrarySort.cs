namespace Flummeri.Core.Library
{
    /// <summary>
    /// The sort orders a library offers: every one Jellyfin has for films and
    /// shows. Date added is the default.
    /// </summary>
    public enum LibrarySort
    {
        DateAdded,
        Title,
        ReleaseDate,
        CommunityRating,
        CriticRating,
        ParentalRating,
        Runtime,
        DatePlayed,
        PlayCount,
        Random,
    }

    /// <summary>How each sort asks Jellyfin, and which way it naturally runs.</summary>
    public static class LibrarySorts
    {
        public static readonly LibrarySort[] All =
        {
            LibrarySort.DateAdded, LibrarySort.Title, LibrarySort.ReleaseDate, LibrarySort.CommunityRating,
            LibrarySort.CriticRating, LibrarySort.ParentalRating, LibrarySort.Runtime, LibrarySort.DatePlayed,
            LibrarySort.PlayCount, LibrarySort.Random,
        };

        /// <summary>Newest, highest or most first, except names and ratings, which run A to Z and youngest first.</summary>
        public static bool NaturallyDescending(LibrarySort sort) =>
            sort != LibrarySort.Title && sort != LibrarySort.ParentalRating && sort != LibrarySort.Random;

        /// <summary>A random order has no direction to choose.</summary>
        public static bool HasDirection(LibrarySort sort) => sort != LibrarySort.Random;

        /// <summary>The Jellyfin sort fields, then how many tie-breakers (always ascending) follow the first.</summary>
        internal static (string SortBy, int TieBreakers) Fields(LibrarySort sort) => sort switch
        {
            LibrarySort.DateAdded => ("DateCreated,SortName", 1),
            LibrarySort.ReleaseDate => ("PremiereDate,ProductionYear,SortName", 2),
            LibrarySort.CommunityRating => ("CommunityRating,SortName", 1),
            LibrarySort.CriticRating => ("CriticRating,SortName", 1),
            LibrarySort.ParentalRating => ("OfficialRating,SortName", 1),
            LibrarySort.Runtime => ("Runtime,SortName", 1),
            LibrarySort.DatePlayed => ("DatePlayed,SortName", 1),
            LibrarySort.PlayCount => ("PlayCount,SortName", 1),
            LibrarySort.Random => ("Random", 0),
            _ => ("SortName", 0),
        };
    }
}
