using System;
using System.Linq;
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
    /// Home (Continue Watching and Next Up, where it opens) and the user's
    /// libraries as tabs; a library shows as a poster grid that loads more as
    /// the user scrolls. Under the tabs, the toolbar sorts,
    /// filters, searches and jumps A–Z; each library keeps its sort, and opens
    /// unfiltered. The gear after the tabs opens Settings in the grid's place;
    /// a tab goes back. Then Refresh, and who is signed in where, which opens
    /// the Servers screen. A rejected token hands back to sign-in through
    /// <c>onSignedOut</c>; a server that stopped answering offers Reconnect.
    /// </summary>
    public sealed class LibraryScreen : AppScreen
    {
        private const int PosterPixelHeight = 480;

        private readonly JellyfinClient _client;
        private readonly LibrarySortStore _sorts;
        private readonly Action<string> _onSignedOut;
        private readonly LibraryAccount _account;
        private readonly LibraryTabs _tabs;
        private readonly FilterOptionsCache _filterOptions;
        private readonly RectTransform _browse;
        private readonly LibraryToolbar _toolbar;
        private readonly PosterGrid _grid;
        private readonly StatusMessage _status;
        private readonly SettingsPage _settings;
        private readonly IconButton _settingsButton;
        private readonly SeriesPage _series;
        private readonly HomePage _home;
        private string? _optionsLoading;
        private LibraryBrowser? _browser;

        public LibraryScreen(
            UiKit kit,
            Transform parent,
            JellyfinClient client,
            PosterImageLoader posters,
            UserSettings settings,
            LibrarySortStore sorts,
            Action<MediaItem> onPlay,
            Action<string> onSignedOut,
            Action resetPanels,
            LibraryAccount account)
            : base(kit, parent, "Library")
        {
            _account = account;
            _client = client;
            _sorts = sorts;
            _filterOptions = new FilterOptionsCache(client);
            _onSignedOut = onSignedOut;

            var header = kit.Row("Header", Root);
            _tabs = new LibraryTabs(kit, header, ShowHome);
            // Hiding the private libraries leaves one that was open, and its series.
            _tabs.PrivateHidden += () =>
            {
                if (!_home.IsOpen && _browser != null && _tabs.IsPrivate(_browser.Library.Id))
                {
                    ShowHome();
                }
            };
            _settingsButton = kit.IconButton(header, Icon.Settings, Strings.Get("settings.open"), ShowSettings);
            kit.IconButton(header, Icon.Refresh, Strings.Get("library.refresh"), account.Refresh);
            var who = kit.Button(header, Strings.Get("library.account", client.Session?.UserName ?? string.Empty, account.ServerName), account.OpenServers);
            var whoText = who.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            kit.ApplyStyle(whoText, TextStyle.Caption);
            whoText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

            // The toolbar, grid and status share one area, which Settings takes over while open;
            // the toolbar's menus cover the grid below it.
            _browse = kit.Column("Browse", Root);
            _browse.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var results = kit.Column("Results", _browse);
            results.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _status = new StatusMessage(kit, results);
            // A series opens its seasons and episodes in the grid's place; anything else plays.
            _grid = new PosterGrid(kit, results, posters, PosterUrl, item =>
            {
                if (item.Kind == ItemKind.Series)
                {
                    SetSeriesOpen(item);
                    return;
                }

                onPlay(item);
            });
            _toolbar = new LibraryToolbar(kit, _browse, results, Lifetime);
            _toolbar.Root.SetAsFirstSibling();
            _toolbar.Changed += Browse;
            _series = new SeriesPage(kit, _browse, client, posters, onPlay, () => SetSeriesOpen(null), SignedOut);
            _home = new HomePage(kit, _browse, client, posters, onPlay, SignedOut);
            _toolbar.MenuOpened += () => LoadOptions(_browser?.Library);
            _settings = new SettingsPage(kit, Root, settings, resetPanels, account, client);
            _settings.SetVisible(false);
            _grid.NearEnd += LoadMore;

            LoadLibraries();
        }

        private Uri? PosterUrl(MediaItem item) => _client.GetPosterUrl(item, PosterPixelHeight);

        private void LoadLibraries()
        {
            _status.ShowLoading();
            Run(async cancellation =>
            {
                var librariesRead = _client.GetLibrariesAsync(cancellation);
                var privateRead = _client.GetPrivateLibraryIdsAsync(cancellation);
                await Task.WhenAll(librariesRead, privateRead);
                var libraries = librariesRead.Result;
                foreach (var library in libraries)
                {
                    _tabs.Add(library, privateRead.Result.Any(id => JellyfinIds.Same(id, library.Id)), Select);
                }

                if (libraries.Count == 0)
                {
                    _status.ShowInfo(Strings.Get("library.none"));
                    return;
                }

                ShowHome();
            }, error => ShowError(error, LoadLibraries));
        }

        /// <summary>Continue Watching and Next Up in place of the toolbar and grid, read afresh.</summary>
        private void ShowHome()
        {
            _toolbar.CloseMenu();
            _series.Close();
            _home.Open(Lifetime);
            _toolbar.Root.gameObject.SetActive(false);
            _grid.Root.parent.gameObject.SetActive(false);
            SetSettingsOpen(false);
        }

        // Back from a film: Home shows where the user has got to.
        protected override void OnShownAgain()
        {
            if (_home.IsOpen && _browse.gameObject.activeSelf)
            {
                _home.Open(Lifetime);
            }
        }

        private void ShowSettings()
        {
            SetSettingsOpen(true);
            _settings.ReadAudioLanguage(_client, Lifetime);
        }

        private void SetSettingsOpen(bool open)
        {
            _toolbar.CloseMenu();
            _settings.SetVisible(open);
            _browse.gameObject.SetActive(!open);
            _settingsButton.Interactable = !open;
            _tabs.ShowOpen(!open && _home.IsOpen, open || _series.IsOpen ? null : _browser?.Library.Id);
        }

        protected override void OnDisposed() => _settings.Detach();

        private void Select(MediaLibrary library)
        {
            _home.Close();
            SetSeriesOpen(null);
            if (_browser?.Library.Id == library.Id)
            {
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

        /// <summary>Shows a series in place of the toolbar and grid, or (null) goes back to them as they were.</summary>
        private void SetSeriesOpen(MediaItem? series)
        {
            _toolbar.CloseMenu();
            if (series == null)
            {
                _series.Close();
            }
            else
            {
                _series.Open(series, Lifetime);
            }

            _toolbar.Root.gameObject.SetActive(series == null);
            _grid.Root.parent.gameObject.SetActive(series == null);
            SetSettingsOpen(false);
        }

        private void StartBrowsing(MediaLibrary library, LibraryView view)
        {
            _grid.Clear();
            _browser = new LibraryBrowser(_client, library, view);
            _status.ShowLoading();
            LoadMore();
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
            if (SignedOut(error))
            {
                return;
            }

            // A server that stopped answering may answer at another of its addresses (home, Tailscale).
            var unreachable = (error as JellyfinException)?.Kind == JellyfinErrorKind.Network;
            _status.ShowError(ErrorText.For(error, _client.ServerUrl), unreachable ? _account.Reconnect : retry, unreachable ? Strings.Get("library.reconnect") : null);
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
