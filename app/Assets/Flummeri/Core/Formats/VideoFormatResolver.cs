namespace Flummeri.Core.Formats
{
    /// <summary>Where a resolved format came from, so the player can say so.</summary>
    public enum FormatSource
    {
        /// <summary>Nothing said otherwise, so the video plays as flat 2D.</summary>
        Default,

        /// <summary>Jellyfin's own <c>Video3DFormat</c> for the item.</summary>
        Server,

        /// <summary>The default set for the item's library.</summary>
        LibraryDefault,

        /// <summary>Tokens found in the filename.</summary>
        Filename,

        /// <summary>The format the user chose for this item.</summary>
        UserOverride,
    }

    public sealed record ResolvedFormat(VideoFormat Format, FormatSource Source);

    /// <summary>
    /// Decides a video's format (decision record 0002). A user override wins
    /// outright. Otherwise the base is the library default, else the server's
    /// <c>Video3DFormat</c>, else flat 2D; filename tokens are then laid over
    /// the base, so <c>clip_LR.mp4</c> in a 180° library is 180° side-by-side.
    /// </summary>
    public static class VideoFormatResolver
    {
        public static ResolvedFormat Resolve(
            VideoFormat? userOverride,
            VideoFormat? libraryDefault,
            string? fileName,
            string? serverVideo3DFormat)
        {
            if (userOverride != null)
            {
                return new ResolvedFormat(userOverride, FormatSource.UserOverride);
            }

            var baseFormat = VideoFormat.Flat2D;
            var source = FormatSource.Default;

            var serverHint = ServerFormat.ToHint(serverVideo3DFormat);
            if (!serverHint.IsEmpty)
            {
                baseFormat = serverHint.ApplyTo(baseFormat);
                source = FormatSource.Server;
            }

            if (libraryDefault != null)
            {
                baseFormat = libraryDefault;
                source = FormatSource.LibraryDefault;
            }

            var fileHint = fileName == null ? FormatHint.None : FilenameFormatDetector.Detect(fileName);
            if (!fileHint.IsEmpty)
            {
                return new ResolvedFormat(fileHint.ApplyTo(baseFormat), FormatSource.Filename);
            }

            return new ResolvedFormat(baseFormat, source);
        }
    }
}
