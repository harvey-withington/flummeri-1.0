using System;
using System.Collections.Generic;
using System.Linq;
using Flummeri.Core.Library;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Browse
{
    /// <summary>
    /// The library screen's tabs: Home, then each library. Private libraries
    /// (those the user keeps off Jellyfin's home lists) stay out of sight, so
    /// they don't show in screenshots or to anyone looking on, behind a "…"
    /// that shows or hides them; they're hidden again when the app starts.
    /// The open tab is shown by being the one you can't press, not by colour
    /// alone; with nothing open (Settings, a series), every tab can be pressed.
    /// </summary>
    public sealed class LibraryTabs
    {
        private readonly UiKit _kit;
        private readonly Button _home;
        private readonly Dictionary<string, Button> _libraries = new Dictionary<string, Button>();
        private readonly HashSet<string> _private = new HashSet<string>();
        private readonly IconButton _more;

        public LibraryTabs(UiKit kit, Transform parent, Action onHome)
        {
            _kit = kit;
            Root = kit.Row("Tabs", parent);
            Root.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _home = kit.Button(Root, Strings.Get("home.tab"), onHome);
            _more = kit.IconButton(Root, Icon.More, Strings.Get("library.private.show"), () => ShowPrivate(!PrivateShown));
            _more.Button.gameObject.SetActive(false);
        }

        public RectTransform Root { get; }

        public bool PrivateShown { get; private set; }

        /// <summary>Raised when the private libraries are hidden again (a private one that was open should close).</summary>
        public event Action? PrivateHidden;

        /// <summary>Adds a library's tab, before the "…"; a private one only shows while the private ones do.</summary>
        public void Add(MediaLibrary library, bool isPrivate, Action<MediaLibrary> onSelect)
        {
            var tab = _kit.Button(Root, library.Name, () => onSelect(library));
            _libraries.Add(library.Id, tab);
            _more.Button.transform.SetAsLastSibling();
            if (isPrivate)
            {
                _private.Add(library.Id);
                tab.gameObject.SetActive(PrivateShown);
                _more.Button.gameObject.SetActive(true);
            }
        }

        public bool IsPrivate(string libraryId) => _private.Contains(libraryId);

        /// <summary>Marks Home open, a library by id, or (both off) nothing.</summary>
        public void ShowOpen(bool home, string? libraryId)
        {
            _home.interactable = !home;
            foreach (var tab in _libraries)
            {
                tab.Value.interactable = home || tab.Key != libraryId;
            }
        }

        private void ShowPrivate(bool shown)
        {
            PrivateShown = shown;
            foreach (var id in _private.Where(_libraries.ContainsKey))
            {
                _libraries[id].gameObject.SetActive(shown);
            }

            _more.Selected = shown;
            _more.Name = Strings.Get(shown ? "library.private.hide" : "library.private.show");
            if (!shown)
            {
                PrivateHidden?.Invoke();
            }
        }
    }
}
