using System;
using Flummeri.Core.Storage;

namespace Flummeri.Core.Library
{
    /// <summary>
    /// Each library's sort and direction, kept on the headset per server, user
    /// and library. Filters aren't kept: a library opens unfiltered. An entry
    /// that can't be read counts as the default.
    /// </summary>
    public sealed class LibrarySortStore
    {
        private const string Prefix = "flummeri.librarySort.";

        private readonly IKeyValueStore _store;

        public LibrarySortStore(IKeyValueStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public LibraryView Load(string serverId, string userId, string libraryId)
        {
            var saved = _store.Get(KeyOf(serverId, userId, libraryId));
            var parts = saved?.Split(':');
            if (parts == null || parts.Length != 2
                || !Enum.TryParse<LibrarySort>(parts[0], out var sort) || !Enum.IsDefined(typeof(LibrarySort), sort)
                || !bool.TryParse(parts[1], out var descending))
            {
                return LibraryView.Default;
            }

            return new LibraryView(sort, descending);
        }

        public void Save(string serverId, string userId, string libraryId, LibraryView view) =>
            _store.Set(KeyOf(serverId, userId, libraryId), $"{view.Sort}:{view.Descending}");

        private static string KeyOf(string serverId, string userId, string libraryId) => $"{Prefix}{serverId}.{userId}.{libraryId}";
    }
}
