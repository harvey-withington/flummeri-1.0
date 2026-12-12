using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Preferences;
using Flummeri.Platform;
using Flummeri.UI.Browse;
using Flummeri.UI.Components;
using Flummeri.UI.Localization;
using Flummeri.UI.Settings;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// The user's libraries as tabs, and the chosen one as a poster grid that
    /// loads more as the user scrolls. Under the tabs, the toolbar sorts,
    /// filters, searches and jumps A–Z; each library keeps its sort, and opens
    /// unfiltered. The gear after the tabs opens Settings in the grid's place;
    /// a tab goes back. A rejected token hands back to sign-in through
    /// <c>onSignedOut</c>.
    /// </summary>
    public sealed class LibraryScreen : AppScreen
    {
        private const int PosterPixelHeight = 480;
        private const int SearchPauseMs = 600;

        private readonly JellyfinClient _client;
        private readonly LibrarySortStore _sorts;
        private readonly Action<string> _onSignedOut;
        private readonly RectTransform _tabs;
        private readonly Dictionary<string, Button> _tabButtons = new Dictionary<string, Button>();
        private readonly FilterOptionsCache _filterOptions;
        private readonly RectTransform _browse;
        private readonly LibraryToolbar _toolbar;
        private readonly PosterGrid _grid;
        private readonly StatusMessage _status;
        private readonly SettingsPage _settings;
        private readonly IconButton _settingsButton;
        private bool _audioLanguageRead;
        private string? _optionsLoading;
        private int _searchTyped;
        private LibraryBrowser? _browser;

        public LibraryScreen(
            UiKit kit,
            Transform parent,
            JellyfinClient client,
            PosterImageLoader posters,
            UserSettings settings,
            LibrarySortStore sorts,
            Action<MediaItem> onPlay,
            Action<string> onSignedOut)
            : base(kit, parent, "Library")
        {
            _client = client;
            _sorts = sorts;
            _filterOptions = new FilterOptionsCache(client);
            _onSignedOut = onSignedOut;

            var header = kit.Row("Header", Root);
            _tabs = kit.Row("Tabs", header);
            _tabs.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _settingsButton = kit.IconButton(header, Icon.Settings, Strings.Get("settings.open"), ShowSettings);
            var user = kit.Text(header, Strings.Get("library.signedInAs", client.Session?.UserName ?? string.Empty), TextStyle.Caption);
            user.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

            // The toolbar, grid and status share one area, which Settings takes over while open;
            // the toolbar's menus cover the grid below it.
            _browse = kit.Column("Browse", Root);
            _browse.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var results = kit.Column("Results", _browse);
            results.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _status = new StatusMessage(kit, results);
            _grid = new PosterGrid(kit, results, posters, PosterUrl, onPlay);
            _toolbar = new LibraryToolbar(kit, _browse, results);
            _toolbar.Root.SetAsFirstSibling();
            _toolbar.Changed += Browse;
            _toolbar.SearchTyped += WaitForSearch;
            _toolbar.MenuOpened += () => LoadOptions(_browser?.Library);
            _settings = new SettingsPage(kit, Root, settings);
            _settings.SetVisible(false);
            _grid.NearEnd += LoadMore;

            LoadLibraries();
        }

        private Uri? PosterUrl(MediaItem item) =>
            item.PrimaryImageTag == null ? null : _client.GetPrimaryImageUrl(item.Id, item.PrimaryImageTag, PosterPixelHeight);

        private void LoadLibraries()
        {
            _status.ShowLoading();
            Run(async cancellation =>
            {
                var libraries = await _client.GetLibrariesAsync(cancellation);
                foreach (var library in libraries)
                {
                    var button = Kit.Button(_tabs, library.Name, () => Select(library));
                    _tabButtons.Add(library.Id, button);
                }

                var first = DefaultLibrary.Choose(libraries);
                if (first == null)
                {
                    _status.ShowInfo(Strings.Get("library.none"));
                    return;
                }

                Select(first);
            }, error => ShowError(error, LoadLibraries));
        }

        private void ShowSettings()
        {
            SetSettingsOpen(true);
            if (_audioLanguageRead)
            {
                return;
            }

            _audioLanguageRead = true;
            Run(async cancellation => _settings.ShowAudioLanguage(await _client.GetPlaybackPreferencesAsync(cancellation)),
                error =>
                {
                    _audioLanguageRead = false;
                    _settings.ShowAudioLanguageFailed(ErrorText.For(error, _client.ServerUrl));
                });
        }

        private void SetSettingsOpen(bool open)
        {
            _toolbar.CloseMenu();
            _settings.SetVisible(open);
            _browse.gameObject.SetActive(!open);
            _settingsButton.Interactable = !open;
            foreach (var tab in _tabButtons)
            {
                tab.Value.interactable = open || tab.Key != _browser?.Library.Id;
            }
        }

        protected override void OnDisposed() => _settings.Detach();

        private void Select(MediaLibrary library)
        {
            if (_browser?.Library.Id == library.Id)
            {
                SetSettingsOpen(false);
                return;
            }

            var session = _client.Session!;
            var view = _sorts.Load(session.ServerId, session.UserId, library.Id).Reopened();
            _toolbar.Show(view, library.Kind == LibraryKind.TvShows);
            StartBrowsing(library, view);
            // The open tab is shown by being the one you can't press, not by colour alone.
            SetSettingsOpen(false);
            LoadOptions(library);
        }

        /// <summary>The user changed the sort, a filter, the search or the jump.</summary>
        private void Browse(LibraryView view)
        {
            var browser = _browser;
            if (browser == null)
            {
                return;
            }

            if (view.Sort != browser.View.Sort || view.Descending != browser.View.Descending)
            {
                var session = _client.Session!;
                _sorts.Save(session.ServerId, session.UserId, browser.Library.Id, view);
            }

            StartBrowsing(browser.Library, view);
        }

        private void StartBrowsing(MediaLibrary library, LibraryView view)
        {
            _grid.Clear();
            _browser = new LibraryBrowser(_client, library, view);
            _status.ShowLoading();
            LoadMore();
        }

        // Search runs once the user stops typing, not on every letter.
        private void WaitForSearch()
        {
            var typed = ++_searchTyped;
            Run(async cancellation =>
            {
                await Task.Delay(SearchPauseMs, cancellation);
                if (typed == _searchTyped)
                {
                    _toolbar.ApplySearch();
                }
            }, _ => { });
        }

        /// <summary>The library's genres, years and so on for the menus; opening a menu after a failure tries again.</summary>
        private void LoadOptions(MediaLibrary? library)
        {
            if (library == null || !_toolbar.NeedsOptions || _optionsLoading == library.Id)
            {
                return;
            }

            _optionsLoading = library.Id;
            Run(async cancellation =>
            {
                var options = await _filterOptions.GetAsync(library, cancellation);
                Loaded(library, () => _toolbar.ShowOptions(options));
            }, error =>
            {
                if (!SignedOut(error))
                {
                    Loaded(library, () => _toolbar.ShowOptionsFailed(ErrorText.For(error, _client.ServerUrl)));
                }
            });
        }

        private void Loaded(MediaLibrary library, Action show)
        {
            _optionsLoading = null;
            if (_browser?.Library.Id == library.Id)
            {
                show();
            }
        }

        private void LoadMore()
        {
            var browser = _browser;
            if (browser == null || browser.IsLoading || !browser.HasMore)
            {
                return;
            }

            Run(async cancellation =>
            {
                var added = await browser.LoadMoreAsync(cancellation);
                if (browser != _browser)
                {
                    return;
                }

                _grid.Append(added, cancellation);
                if (_grid.Count == 0)
                {
                    ShowNothing(browser.View);
                    return;
                }

                _status.Hide();
                _grid.CheckNearEnd();
            }, error =>
            {
                if (browser == _browser)
                {
                    ShowError(error, LoadMore);
                }
            });
        }

        // An empty library says so; an empty filtered list offers the way back.
        private void ShowNothing(LibraryView view)
        {
            if (view.IsNarrowed)
            {
                _status.ShowInfo(Strings.Get("library.noMatch"), _toolbar.ClearFilters, Strings.Get("library.clearFilters"));
                return;
            }

            _status.ShowInfo(Strings.Get("library.empty"));
        }

        private void ShowError(Exception error, Action retry)
        {
            if (!SignedOut(error))
            {
                _status.ShowError(ErrorText.For(error, _client.ServerUrl), retry);
            }
        }

        // A rejected token ends the session, whatever was being loaded.
        private bool SignedOut(Exception error)
        {
            if ((error as JellyfinException)?.Kind != JellyfinErrorKind.Unauthorized)
            {
                return false;
            }

            _onSignedOut(ErrorText.For(error, _client.ServerUrl));
            return true;
        }
    }
}
