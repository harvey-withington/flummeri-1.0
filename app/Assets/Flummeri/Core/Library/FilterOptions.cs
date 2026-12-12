using System;
using System.Collections.Generic;

namespace Flummeri.Core.Library
{
    /// <summary>A language a filter can pick: its name to show and the code Jellyfin filters by.</summary>
    public sealed record LanguageOption(string Name, string Code);

    /// <summary>
    /// The choices a library's filters offer, as the server lists them for that
    /// library: only genres, years and so on its items actually have.
    /// </summary>
    public sealed record FilterOptions
    {
        public static readonly FilterOptions Empty = new FilterOptions();

        public IReadOnlyList<string> Genres { get; init; } = Array.Empty<string>();

        /// <summary>Newest first.</summary>
        public IReadOnlyList<int> Years { get; init; } = Array.Empty<int>();

        public IReadOnlyList<string> ParentalRatings { get; init; } = Array.Empty<string>();

        public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();

        public IReadOnlyList<string> Studios { get; init; } = Array.Empty<string>();

        public IReadOnlyList<LanguageOption> AudioLanguages { get; init; } = Array.Empty<LanguageOption>();

        public IReadOnlyList<LanguageOption> SubtitleLanguages { get; init; } = Array.Empty<LanguageOption>();
    }
}
