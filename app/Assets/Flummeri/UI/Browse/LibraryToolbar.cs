using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Library;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Browse
{
    /// <summary>
    /// The library's sort and filter row: Sort, its direction, Status,
    /// Genres, Years, More filters and A–Z open menus over the grid; then
    /// search and Clear filters. A button with choices made says how many and
    /// shows in the accent colour. Every change raises <see cref="Changed"/>
    /// with the new view; search waits for the user to stop typing.
    /// </summary>
    public sealed class LibraryToolbar
    {
        private readonly UiKit _kit;
        private readonly MenuPopup _menu;
        private readonly LibraryMenus _menus;
        private readonly Button _sort;
        private readonly IconButton _direction;
        private readonly Button _status;
        private readonly Button _genres;
        private readonly Button _years;
        private readonly Button _more;
        private readonly Button _jump;
        private readonly TMP_InputField _search;
        private readonly IconButton _clear;
        private readonly Dictionary<Button, Action> _menuButtons = new Dictionary<Button, Action>();
        private Action? _reopen;
        private LibraryView _view = LibraryView.Default;
        private const int SearchPauseMs = 600;

        private readonly CancellationToken _lifetime;
        private bool _shows;
        private int _searchTyped;

        /// <param name="parent">Where the row goes.</param>
        /// <param name="menuArea">The area the menus cover (the grid's).</param>
        /// <param name="lifetime">Ends the wait for a pause in typing.</param>
        public LibraryToolbar(UiKit kit, Transform parent, Transform menuArea, CancellationToken lifetime)
        {
            _kit = kit;
            _lifetime = lifetime;
            _menus = new LibraryMenus(() => _view, SetView);
            _menu = new MenuPopup(kit, menuArea);
            _menu.Closed += () =>
            {
                _reopen = null;
                ShowView();
            };

            var row = Root = kit.Row("Toolbar", parent);
            _sort = MenuButton(row, () => _menu.Open(Strings.Get("library.sort.title"), _menus.Sort(), closeOnPick: true));
            _direction = kit.IconButton(row, Icon.ArrowDownward, Strings.Get("library.direction"),
                () => SetView(_view with { Descending = !_view.Descending }));
            _status = MenuButton(row, () => _menu.Open(Strings.Get("library.status"), _menus.Status(), _menus.ClearStatus));
            _genres = MenuButton(row, () => _menu.Open(Strings.Get("library.genres"), _menus.Genres(), _menus.ClearGenres));
            _years = MenuButton(row, () => _menu.Open(Strings.Get("library.years"), _menus.Years(), _menus.ClearYears));
            _more = MenuButton(row, () => _menu.Open(Strings.Get("library.more"), _menus.More(_shows), _menus.ClearMore));
            _jump = MenuButton(row, () => _menu.Open(Strings.Get("library.jump"), _menus.Jump(), _menus.ClearJump, closeOnPick: true));

            _search = kit.InputField(row, Strings.Get("library.search"));
            var searchLayout = _search.GetComponent<LayoutElement>();
            searchLayout.flexibleWidth = 1f;
            searchLayout.minWidth = kit.Mm(kit.Theme.TargetMin) * 4f;
            _search.onValueChanged.AddListener(_ => WaitForSearch());
            _clear = kit.IconButton(row, Icon.Close, Strings.Get("library.clearFilters"), ClearFilters);
            ShowView();
        }

        public RectTransform Root { get; }

        /// <summary>Raised when a menu opens, so choices that failed to load can be tried again.</summary>
        public event Action? MenuOpened;

        /// <summary>Raised with each new view the user picks.</summary>
        public event Action<LibraryView>? Changed;


        /// <summary>Shows a library's view (its kept sort, nothing filtered) and its kind's choices.</summary>
        public void Show(LibraryView view, bool shows)
        {
            _shows = shows;
            _menu.Close();
            _view = view;
            _menus.Options = null;
            _menus.OptionsError = null;
            _search.SetTextWithoutNotify(view.Search ?? string.Empty);
            ShowView();
        }

        /// <summary>The library's genres, years and so on, once loaded.</summary>
        public void ShowOptions(FilterOptions options)
        {
            _menus.Options = options;
            _menus.OptionsError = null;
            _reopen?.Invoke();
        }

        public void ShowOptionsFailed(string error)
        {
            _menus.OptionsError = error;
            _reopen?.Invoke();
        }

        /// <summary>Whether the choices still need loading (never loaded, or failed).</summary>
        public bool NeedsOptions => _menus.Options == null;

        public void CloseMenu() => _menu.Close();

        // Search runs once the user stops typing, so a word is one query, not one per letter.
        private void WaitForSearch()
        {
            var typed = ++_searchTyped;
            AsyncWork.Run(async cancellation =>
            {
                await Task.Delay(SearchPauseMs, cancellation);
                if (typed == _searchTyped)
                {
                    ApplySearch();
                }
            }, _lifetime, _ => { });
        }

        // Takes up what's in the search field, if it differs from the view's search.
        private void ApplySearch()
        {
            var text = _search.text.Trim();
            if (text != (_view.Search ?? string.Empty))
            {
                SetView(_view with { Search = text.Length == 0 ? null : text });
            }
        }

        public void ClearFilters()
        {
            _search.SetTextWithoutNotify(string.Empty);
            SetView(_view.Reopened());
        }

        private Button MenuButton(Transform row, Action open)
        {
            Button? button = null;
            button = _kit.Button(row, string.Empty, () =>
            {
                if (_menu.IsOpen && _reopen == _menuButtons[button!])
                {
                    _menu.Close();
                    return;
                }

                _reopen = _menuButtons[button!];
                open();
                ShowView();
                MenuOpened?.Invoke();
            });
            _menuButtons.Add(button, open);
            return button;
        }

        private void SetView(LibraryView view)
        {
            if (view == _view)
            {
                return;
            }

            _view = view;
            ShowView();
            Changed?.Invoke(view);
        }

        private void ShowView()
        {
            var filter = _view.Filter;
            UiKit.SetLabel(_sort, Strings.Get("library.sort.button", LibraryMenus.SortName(_view.Sort)));
            _direction.Interactable = LibrarySorts.HasDirection(_view.Sort);
            _direction.SetIcon(_view.Descending ? Icon.ArrowDownward : Icon.ArrowUpward);
            _direction.Name = Strings.Get(LibrarySorts.HasDirection(_view.Sort) ? "library.direction" : "library.direction.none");
            Counted(_status, "library.status", filter.Status.Count);
            Counted(_genres, "library.genres", filter.Genres.Count);
            Counted(_years, "library.years", filter.Years.Count);
            Counted(_more, "library.more", LibraryMenus.MoreCount(filter));
            UiKit.SetLabel(_jump, _view.StartsFrom == null ? Strings.Get("library.jump") : Strings.Get("library.filterCount", Strings.Get("library.jump"), _view.StartsFrom));
            _kit.SetSelected(_jump, _view.StartsFrom != null);
            _clear.Interactable = _view.IsNarrowed;
            _kit.SetSelected(_sort, false);
            foreach (var button in _menuButtons)
            {
                // The open menu's button is lit too, so it reads as the way to close it.
                if (_menu.IsOpen && _reopen == button.Value)
                {
                    _kit.SetSelected(button.Key, true);
                }
            }

            if (_menu.IsOpen)
            {
                _menu.Refresh();
            }
        }

        private void Counted(Button button, string key, int count)
        {
            UiKit.SetLabel(button, count == 0 ? Strings.Get(key) : Strings.Get("library.filterCount", Strings.Get(key), count));
            _kit.SetSelected(button, count > 0);
        }
    }
}
