using Flummeri.Core.Library;

namespace Flummeri.Core.Formats
{
    /// <summary>
    /// One film's format as the user can change it: the format chosen for the
    /// film, the default for its library, and what those (with the file name
    /// and the server's hint) resolve to (<see cref="VideoFormatResolver"/>).
    /// </summary>
    public sealed class FormatChoice
    {
        private readonly string? _fileName;
        private readonly string? _serverFormat;

        /// <param name="library">The film's library, or null if it isn't known (then it can't have a default).</param>
        public FormatChoice(VideoFormat? forFilm, MediaLibrary? library, VideoFormat? forLibrary, string? fileName, string? serverFormat)
        {
            ForFilm = forFilm;
            Library = library;
            ForLibrary = library == null ? null : forLibrary;
            _fileName = fileName;
            _serverFormat = serverFormat;
        }

        /// <summary>The format chosen for this film, or null to work it out.</summary>
        public VideoFormat? ForFilm { get; set; }

        public MediaLibrary? Library { get; }

        /// <summary>The default for the film's library, or null for none.</summary>
        public VideoFormat? ForLibrary { get; set; }

        public ResolvedFormat Resolved => VideoFormatResolver.Resolve(ForFilm, ForLibrary, _fileName, _serverFormat);
    }
}
