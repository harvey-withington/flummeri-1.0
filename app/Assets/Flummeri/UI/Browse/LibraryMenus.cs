using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Flummeri.Core.Library;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;

namespace Flummeri.UI.Browse
{
    /// <summary>
    /// What each of the library header's menus offers, built from the current
    /// view and the library's filter choices. Picking an option hands the new
    /// view to <c>change</c>; the toolbar owns the view.
    /// </summary>
    internal sealed class LibraryMenus
    {
        private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        private readonly Func<LibraryView> _view;
        private readonly Action<LibraryView> _change;

        public LibraryMenus(Func<LibraryView> view, Action<LibraryView> change)
        {
            _view = view;
            _change = change;
        }

        /// <summary>The library's choices, or null while they load.</summary>
        public FilterOptions? Options { get; set; }

        /// <summary>Why the choices couldn't be loaded, if they couldn't.</summary>
        public string? OptionsError { get; set; }

        public static string SortName(LibrarySort sort) => Strings.Get("library.sort." + sort);

        public IReadOnlyList<MenuSection> Sort() => new[]
        {
            new MenuSection(string.Empty, LibrarySorts.All.Select(sort => new MenuOption(
                SortName(sort),
                () => _view().Sort == sort,
                () => _change(_view().WithSort(sort)))).ToArray(), string.Empty),
        };

        public IReadOnlyList<MenuSection> Status() => new[]
        {
            Fixed(string.Empty, Enum.GetValues(typeof(WatchStatus)).Cast<WatchStatus>(), "library.status.",
                f => f.Status, (f, v) => f with { Status = v }),
        };

        public IReadOnlyList<MenuSection> Genres() => new[]
        {
            Listed(string.Empty, o => o.Genres, g => g, f => f.Genres, (f, v) => f with { Genres = v }),
        };

        public IReadOnlyList<MenuSection> Years() => new[]
        {
            Listed(string.Empty, o => o.Years, y => y.ToString(CultureInfo.InvariantCulture), f => f.Years, (f, v) => f with { Years = v }),
        };

        /// <summary>Everything else Jellyfin filters by; show status only in a TV library.</summary>
        public IReadOnlyList<MenuSection> More(bool shows)
        {
            var sections = new List<MenuSection>
            {
                Listed(Strings.Get("library.filter.parentalRatings"), o => o.ParentalRatings, r => r,
                    f => f.ParentalRatings, (f, v) => f with { ParentalRatings = v }),
                Fixed(Strings.Get("library.filter.video"), Enum.GetValues(typeof(VideoKind)).Cast<VideoKind>(), "library.video.",
                    f => f.Video, (f, v) => f with { Video = v }),
                Fixed(Strings.Get("library.filter.features"), Enum.GetValues(typeof(ItemFeature)).Cast<ItemFeature>(), "library.feature.",
                    f => f.Features, (f, v) => f with { Features = v }),
                Languages(Strings.Get("library.filter.audio"), o => o.AudioLanguages,
                    f => f.AudioLanguages, (f, v) => f with { AudioLanguages = v }),
                Languages(Strings.Get("library.filter.subtitles"), o => o.SubtitleLanguages,
                    f => f.SubtitleLanguages, (f, v) => f with { SubtitleLanguages = v }),
                Listed(Strings.Get("library.filter.studios"), o => o.Studios, s => s, f => f.Studios, (f, v) => f with { Studios = v }),
                Listed(Strings.Get("library.filter.tags"), o => o.Tags, t => t, f => f.Tags, (f, v) => f with { Tags = v }),
            };
            if (shows)
            {
                sections.Insert(1, Fixed(Strings.Get("library.filter.showStatus"), Enum.GetValues(typeof(ShowStatus)).Cast<ShowStatus>(),
                    "library.showStatus.", f => f.ShowStatus, (f, v) => f with { ShowStatus = v }));
            }

            return sections;
        }

        /// <summary>The A–Z jump: a letter sorts by title, A to Z, from that letter on.</summary>
        public IReadOnlyList<MenuSection> Jump() => new[]
        {
            new MenuSection(Strings.Get("library.jump.heading"), Letters.Select(letter => letter.ToString()).Select(letter => new MenuOption(
                letter,
                () => _view().StartsFrom == letter,
                () => _change(_view().WithSort(LibrarySort.Title) with { Descending = false, StartsFrom = letter }))).ToArray(), string.Empty),
        };

        public void ClearJump() => _change(_view() with { StartsFrom = null });

        public void ClearStatus() => Filter(f => f with { Status = Array.Empty<WatchStatus>() });

        public void ClearGenres() => Filter(f => f with { Genres = Array.Empty<string>() });

        public void ClearYears() => Filter(f => f with { Years = Array.Empty<int>() });

        /// <summary>Clears what the More menu holds, keeping status, genres and years.</summary>
        public void ClearMore() => Filter(f => LibraryFilter.None with { Status = f.Status, Genres = f.Genres, Years = f.Years });

        /// <summary>How many of the More menu's choices are made.</summary>
        public static int MoreCount(LibraryFilter filter) => filter.Count - filter.Status.Count - filter.Genres.Count - filter.Years.Count;

        private void Filter(Func<LibraryFilter, LibraryFilter> update)
        {
            var view = _view();
            _change(view with { Filter = update(view.Filter) });
        }

        // A group whose choices are the app's own (status, video, extras).
        private MenuSection Fixed<T>(string heading, IEnumerable<T> values, string keyPrefix,
            Func<LibraryFilter, IReadOnlyList<T>> get, Func<LibraryFilter, IReadOnlyList<T>, LibraryFilter> set) =>
            new MenuSection(heading, values.Select(v => Toggle(Strings.Get(keyPrefix + v), v, get, set)).ToArray(), string.Empty);

        // A group whose choices come from the server (genres, years, studios…).
        private MenuSection Listed<T>(string heading, Func<FilterOptions, IReadOnlyList<T>> available, Func<T, string> label,
            Func<LibraryFilter, IReadOnlyList<T>> get, Func<LibraryFilter, IReadOnlyList<T>, LibraryFilter> set) =>
            new MenuSection(heading, Options == null ? Array.Empty<MenuOption>()
                : available(Options).Select(v => Toggle(label(v), v, get, set)).ToArray(), EmptyText());

        private MenuSection Languages(string heading, Func<FilterOptions, IReadOnlyList<LanguageOption>> available,
            Func<LibraryFilter, IReadOnlyList<string>> get, Func<LibraryFilter, IReadOnlyList<string>, LibraryFilter> set) =>
            new MenuSection(heading, Options == null ? Array.Empty<MenuOption>()
                : available(Options).Select(l => Toggle(l.Name, l.Code, get, set)).ToArray(), EmptyText());

        private MenuOption Toggle<T>(string label, T value,
            Func<LibraryFilter, IReadOnlyList<T>> get, Func<LibraryFilter, IReadOnlyList<T>, LibraryFilter> set) =>
            new MenuOption(label, () => get(_view().Filter).Contains(value), () => Filter(f => set(f, LibraryFilter.Toggle(get(f), value))));

        private string EmptyText() =>
            OptionsError != null ? Strings.Get("library.filter.failed", OptionsError)
            : Options == null ? Strings.Get("common.loading")
            : Strings.Get("library.filter.none");
    }
}
