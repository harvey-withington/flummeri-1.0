using System;
using System.Collections.Generic;
using System.Linq;
using Flummeri.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// A menu opened from a header button: a sheet over the area below the
    /// header, with a title, Clear and Done along the top and headed groups of
    /// big option tiles, scrolling when there are many. Chosen options are
    /// shown in the accent colour; picking one again unpicks it. A
    /// single-choice menu closes on a pick.
    /// </summary>
    public sealed class MenuPopup
    {
        private const float TileWidthTargets = 5.5f;

        private readonly UiKit _kit;
        private readonly RectTransform _root;
        private readonly TextMeshProUGUI _title;
        private readonly Button _clear;
        private readonly ScrollRect _scroll;
        private readonly RectTransform _content;
        private readonly List<(Button Button, MenuOption Option)> _tiles = new List<(Button, MenuOption)>();
        private Action? _onClear;
        private bool _closeOnPick;

        public MenuPopup(UiKit kit, Transform parent)
        {
            _kit = kit;
            var gap = kit.Mm(kit.Theme.Spacing);
            _root = UiKit.Node("Menu", parent);
            _root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(_root);
            // Opaque, and a ray target all over, so nothing behind it can be pressed.
            _root.gameObject.AddComponent<Image>().color = kit.Theme.Surface;
            var layout = _root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = gap;
            layout.padding = new RectOffset((int)gap, (int)gap, (int)gap, (int)gap);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var top = kit.Row("Top", _root);
            _title = kit.Text(top, string.Empty, TextStyle.Title);
            _title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _clear = kit.Button(top, Strings.Get("menu.clear"), Clear);
            kit.Button(top, Strings.Get("menu.done"), Close, primary: true);

            _scroll = Scroller(kit, _root, out _content);
            _root.gameObject.SetActive(false);
        }

        public bool IsOpen => _root.gameObject.activeSelf;

        /// <summary>Raised when the menu closes, by Done, a single-choice pick or <see cref="Close"/>.</summary>
        public event Action? Closed;

        /// <summary>
        /// Opens (or rebuilds) the menu. <paramref name="onClear"/> unpicks the
        /// menu's choices; without it there's no Clear (a sort can't be cleared).
        /// </summary>
        public void Open(string title, IReadOnlyList<MenuSection> sections, Action? onClear = null, bool closeOnPick = false)
        {
            var rebuilding = IsOpen && _title.text == title;
            var scrolled = _scroll.verticalNormalizedPosition;
            _title.text = title;
            _onClear = onClear;
            _closeOnPick = closeOnPick;
            _clear.gameObject.SetActive(onClear != null);
            Build(sections);
            _root.SetAsLastSibling();
            _root.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_root);
            _scroll.verticalNormalizedPosition = rebuilding ? scrolled : 1f;
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _root.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        /// <summary>Shows which options are chosen now, without rebuilding.</summary>
        public void Refresh()
        {
            foreach (var (button, option) in _tiles)
            {
                _kit.SetSelected(button, option.IsSelected());
            }

            _clear.interactable = _tiles.Any(t => t.Option.IsSelected());
        }

        private void Build(IReadOnlyList<MenuSection> sections)
        {
            foreach (Transform child in _content)
            {
                // Hidden at once: Destroy waits for the frame's end, and the layout runs before then.
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }

            _tiles.Clear();
            foreach (var section in sections)
            {
                if (!string.IsNullOrEmpty(section.Heading))
                {
                    _kit.Text(_content, section.Heading, TextStyle.Muted);
                }

                if (section.Options.Count == 0)
                {
                    _kit.Text(_content, section.EmptyText, TextStyle.Caption);
                    continue;
                }

                var grid = Tiles(_content);
                foreach (var option in section.Options)
                {
                    var tile = _kit.Button(grid, option.Label, () => Pick(option));
                    var label = tile.GetComponentInChildren<TextMeshProUGUI>();
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    _tiles.Add((tile, option));
                }
            }
        }

        private void Pick(MenuOption option)
        {
            option.OnPick();
            if (_closeOnPick)
            {
                Close();
                return;
            }

            Refresh();
        }

        private void Clear()
        {
            _onClear?.Invoke();
            Refresh();
        }

        private RectTransform Tiles(Transform parent)
        {
            var target = _kit.Mm(_kit.Theme.TargetMin);
            var gap = _kit.Mm(_kit.Theme.Spacing);
            var rect = UiKit.Node("Options", parent);
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            // Wide enough for most names, tall enough to point at with a ray.
            grid.cellSize = new Vector2(target * TileWidthTargets, target * 1.3f);
            grid.spacing = new Vector2(gap, gap);
            grid.childAlignment = TextAnchor.UpperLeft;
            return rect;
        }

        private static ScrollRect Scroller(UiKit kit, Transform parent, out RectTransform content)
        {
            var rect = UiKit.Node("Scroll", parent);
            rect.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var scroll = rect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = kit.Mm(kit.Theme.ScrollStep);

            var viewport = UiKit.Node("Viewport", rect);
            UiKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            scroll.viewport = viewport;

            content = kit.Column("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            return scroll;
        }
    }
}
