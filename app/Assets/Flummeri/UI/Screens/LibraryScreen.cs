using System;
using System.Collections.Generic;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Platform;
using Flummeri.UI.Components;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// The user's libraries as tabs, and the chosen one as a poster grid,
    /// newest added first, loading more as the user scrolls. A rejected token
    /// hands back to sign-in through <c>onSignedOut</c>.
    /// </summary>
    public sealed class LibraryScreen : AppScreen
    {
        private const int PosterPixelHeight = 480;

        private readonly JellyfinClient _client;
        private readonly Action<string> _onSignedOut;
        private readonly RectTransform _tabs;
        private readonly Dictionary<string, Button> _tabButtons = new Dictionary<string, Button>();
        private readonly PosterGrid _grid;
        private readonly StatusMessage _status;
        private LibraryBrowser? _browser;

        public LibraryScreen(
            UiKit kit,
            Transform parent,
            JellyfinClient client,
            PosterImageLoader posters,
            Action<MediaItem> onPlay,
            Action<string> onSignedOut)
            : base(kit, parent, "Library")
        {
            _client = client;
            _onSignedOut = onSignedOut;

            var header = kit.Row("Header", Root);
            _tabs = kit.Row("Tabs", header);
            _tabs.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var user = kit.Text(header, Strings.Get("library.signedInAs", client.Session?.UserName ?? string.Empty), TextStyle.Caption);
            user.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

            _status = new StatusMessage(kit, Root);
            _grid = new PosterGrid(kit, Root, posters, PosterUrl, onPlay);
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

        private void Select(MediaLibrary library)
        {
            if (_browser?.Library.Id == library.Id)
            {
                return;
            }

            foreach (var tab in _tabButtons)
            {
                // The open tab is shown by being the one you can't press, not by colour alone.
                tab.Value.interactable = tab.Key != library.Id;
            }

            _grid.Clear();
            _browser = new LibraryBrowser(_client, library);
            _status.ShowLoading();
            LoadMore();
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
                    _status.ShowInfo(Strings.Get("library.empty"));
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

        private void ShowError(Exception error, Action retry)
        {
            if ((error as JellyfinException)?.Kind == JellyfinErrorKind.Unauthorized)
            {
                _onSignedOut(ErrorText.For(error, _client.ServerUrl));
                return;
            }

            _status.ShowError(ErrorText.For(error, _client.ServerUrl), retry);
        }
    }
}
