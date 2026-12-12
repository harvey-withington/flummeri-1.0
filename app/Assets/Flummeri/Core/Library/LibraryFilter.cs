using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Flummeri.Core.Library
{
    /// <summary>Watched state and the user's marks: what Jellyfin calls status.</summary>
    public enum WatchStatus
    {
        Unplayed,
        Played,
        Resumable,
        Favourite,
        Liked,
    }

    /// <summary>Extras an item has.</summary>
    public enum ItemFeature
    {
        Subtitles,
        Trailer,
        SpecialFeatures,
        ThemeSong,
        ThemeVideo,
    }

    /// <summary>The picture's resolution and source.</summary>
    public enum VideoKind
    {
        Sd,
        Hd,
        Uhd4K,
        ThreeD,
        BluRay,
        Dvd,
        Iso,
    }

    /// <summary>Whether a show is still running (shows only).</summary>
    public enum ShowStatus
    {
        Continuing,
        Ended,
        Unreleased,
    }

    /// <summary>
    /// What a library listing is narrowed to: everything Jellyfin filters films
    /// and shows by. Within a group, choices widen the list (any genre picked);
    /// across groups they narrow it (a picked genre and a picked year), as in
    /// Jellyfin's own apps. Status and extras are marks every item must have.
    /// </summary>
    public sealed record LibraryFilter
    {
        public static readonly LibraryFilter None = new LibraryFilter();

        public IReadOnlyList<WatchStatus> Status { get; init; } = Array.Empty<WatchStatus>();

        public IReadOnlyList<string> Genres { get; init; } = Array.Empty<string>();

        public IReadOnlyList<int> Years { get; init; } = Array.Empty<int>();

        public IReadOnlyList<string> ParentalRatings { get; init; } = Array.Empty<string>();

        public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();

        public IReadOnlyList<string> Studios { get; init; } = Array.Empty<string>();

        /// <summary>Language codes, as Jellyfin lists them for the library.</summary>
        public IReadOnlyList<string> AudioLanguages { get; init; } = Array.Empty<string>();

        public IReadOnlyList<string> SubtitleLanguages { get; init; } = Array.Empty<string>();

        public IReadOnlyList<ItemFeature> Features { get; init; } = Array.Empty<ItemFeature>();

        public IReadOnlyList<VideoKind> Video { get; init; } = Array.Empty<VideoKind>();

        public IReadOnlyList<ShowStatus> ShowStatus { get; init; } = Array.Empty<ShowStatus>();

        /// <summary>How many choices are made, across every group.</summary>
        public int Count =>
            Status.Count + Genres.Count + Years.Count + ParentalRatings.Count + Tags.Count + Studios.Count
            + AudioLanguages.Count + SubtitleLanguages.Count + Features.Count + Video.Count + ShowStatus.Count;

        public bool IsEmpty => Count == 0;

        /// <summary><paramref name="list"/> with <paramref name="value"/> added, or taken out if it was there.</summary>
        public static IReadOnlyList<T> Toggle<T>(IReadOnlyList<T> list, T value) =>
            list.Contains(value) ? list.Where(v => !EqualityComparer<T>.Default.Equals(v, value)).ToArray() : list.Append(value).ToArray();

        // Records compare lists by reference; filters are equal when their choices are.
        public bool Equals(LibraryFilter? other) =>
            other != null
            && Status.SequenceEqual(other.Status) && Genres.SequenceEqual(other.Genres) && Years.SequenceEqual(other.Years)
            && ParentalRatings.SequenceEqual(other.ParentalRatings) && Tags.SequenceEqual(other.Tags)
            && Studios.SequenceEqual(other.Studios) && AudioLanguages.SequenceEqual(other.AudioLanguages)
            && SubtitleLanguages.SequenceEqual(other.SubtitleLanguages) && Features.SequenceEqual(other.Features)
            && Video.SequenceEqual(other.Video) && ShowStatus.SequenceEqual(other.ShowStatus);

        public override int GetHashCode() => Count;

        internal IEnumerable<KeyValuePair<string, string>> ToParameters()
        {
            // Played and unplayed together is everything: no filter.
            var played = Status.Contains(WatchStatus.Played);
            if (played != Status.Contains(WatchStatus.Unplayed))
            {
                yield return Param("IsPlayed", played ? "true" : "false");
            }

            var marks = Status.Select(s => s switch
            {
                WatchStatus.Resumable => "IsResumable",
                WatchStatus.Favourite => "IsFavorite",
                WatchStatus.Liked => "Likes",
                _ => null,
            }).Where(m => m != null).ToArray();
            if (marks.Length > 0)
            {
                yield return Param("Filters", string.Join(",", marks));
            }

            foreach (var (key, values) in new[]
            {
                ("Genres", Genres), ("OfficialRatings", ParentalRatings), ("Tags", Tags), ("Studios", Studios),
            })
            {
                if (values.Count > 0)
                {
                    yield return Param(key, string.Join("|", values));
                }
            }

            if (Years.Count > 0)
            {
                yield return Param("Years", string.Join(",", Years.Select(y => y.ToString(CultureInfo.InvariantCulture))));
            }

            if (AudioLanguages.Count > 0)
            {
                yield return Param("AudioLanguages", string.Join(",", AudioLanguages));
            }

            if (SubtitleLanguages.Count > 0)
            {
                yield return Param("SubtitleLanguages", string.Join(",", SubtitleLanguages));
            }

            foreach (var feature in Features)
            {
                yield return Param(FeatureParameter(feature), "true");
            }

            var sd = Video.Contains(VideoKind.Sd);
            if (sd != Video.Contains(VideoKind.Hd))
            {
                yield return Param("IsHd", sd ? "false" : "true");
            }

            if (Video.Contains(VideoKind.Uhd4K))
            {
                yield return Param("Is4K", "true");
            }

            if (Video.Contains(VideoKind.ThreeD))
            {
                yield return Param("Is3D", "true");
            }

            var sources = Video.Select(v => v switch
            {
                VideoKind.BluRay => "BluRay",
                VideoKind.Dvd => "Dvd",
                VideoKind.Iso => "Iso",
                _ => null,
            }).Where(s => s != null).ToArray();
            if (sources.Length > 0)
            {
                yield return Param("VideoTypes", string.Join(",", sources));
            }

            if (ShowStatus.Count > 0)
            {
                yield return Param("SeriesStatus", string.Join(",", ShowStatus));
            }
        }

        private static string FeatureParameter(ItemFeature feature) => feature switch
        {
            ItemFeature.Subtitles => "HasSubtitles",
            ItemFeature.Trailer => "HasTrailer",
            ItemFeature.SpecialFeatures => "HasSpecialFeature",
            ItemFeature.ThemeSong => "HasThemeSong",
            _ => "HasThemeVideo",
        };

        private static KeyValuePair<string, string> Param(string key, string value) => new KeyValuePair<string, string>(key, value);
    }
}
