using System;
using System.Globalization;
using Flummeri.Core.Playback;
using Flummeri.Core.Storage;

namespace Flummeri.Core.Formats
{
    /// <summary>
    /// The formats the user has chosen, kept on the device per server and user:
    /// one per film (it wins over everything) and a default per library (Adult VR
    /// as 180° side-by-side). Kept as "Projection:Coverage:Stereo"; an entry that
    /// can't be read counts as none.
    /// </summary>
    public sealed class FormatStore
    {
        private const string FilmPrefix = "flummeri.format.film.";
        private const string LibraryPrefix = "flummeri.format.library.";

        private readonly IKeyValueStore _store;

        public FormatStore(IKeyValueStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public VideoFormat? LoadFilm(FilmKey film) => Parse(_store.Get(FilmKeyOf(film)));

        /// <summary>Keeps the film's format, or with null, forgets it (the film goes back to being worked out).</summary>
        public void SaveFilm(FilmKey film, VideoFormat? format) => Set(FilmKeyOf(film), format);

        public VideoFormat? LoadLibrary(string serverId, string userId, string libraryId) =>
            Parse(_store.Get(LibraryKeyOf(serverId, userId, libraryId)));

        public void SaveLibrary(string serverId, string userId, string libraryId, VideoFormat? format) =>
            Set(LibraryKeyOf(serverId, userId, libraryId), format);

        private void Set(string key, VideoFormat? format)
        {
            if (format == null)
            {
                _store.Remove(key);
                return;
            }

            _store.Set(key, string.Join(":", format.Projection, format.CoverageDegrees.ToString(CultureInfo.InvariantCulture), format.Stereo));
        }

        private static VideoFormat? Parse(string? saved)
        {
            var parts = saved?.Split(':');
            if (parts == null || parts.Length != 3
                || !Enum.TryParse<Projection>(parts[0], out var projection) || !Enum.IsDefined(typeof(Projection), projection)
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var coverage)
                || !Enum.TryParse<StereoLayout>(parts[2], out var stereo) || !Enum.IsDefined(typeof(StereoLayout), stereo))
            {
                return null;
            }

            try
            {
                return new VideoFormat(projection, coverage, stereo);
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        private static string FilmKeyOf(FilmKey film) => $"{FilmPrefix}{film.ServerId}.{film.UserId}.{film.ItemId}";

        private static string LibraryKeyOf(string serverId, string userId, string libraryId) => $"{LibraryPrefix}{serverId}.{userId}.{libraryId}";
    }
}
