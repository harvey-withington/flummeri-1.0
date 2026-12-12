using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// The space the option pages share: as tall as the tallest of them, whichever
    /// is open (or none), so opening a page or a page's contents changing never
    /// moves anything else on the controls. Pages sit on top of each other; the
    /// closed ones are invisible and take no pointer input.
    /// </summary>
    internal sealed class PageArea
    {
        private readonly LayoutElement _size;
        private readonly List<(IPlayerPage Page, CanvasGroup Group)> _pages = new List<(IPlayerPage, CanvasGroup)>();
        private float _height;

        public PageArea(Transform parent)
        {
            Root = Widgets.UiKit.Node("Pages", parent);
            _size = Root.gameObject.AddComponent<LayoutElement>();
        }

        public RectTransform Root { get; }

        /// <summary>Takes a page built under <see cref="Root"/>: pinned to the top, full width, as tall as its content.</summary>
        public void Add(IPlayerPage page)
        {
            var rect = page.Root;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            _pages.Add((page, group));
            Show(page, false);
        }

        public void Show(IPlayerPage page, bool shown)
        {
            foreach (var (each, group) in _pages)
            {
                if (each == page)
                {
                    group.alpha = shown ? 1f : 0f;
                    group.interactable = group.blocksRaycasts = shown;
                }
            }
        }

        /// <summary>
        /// Once a frame while the controls show: refreshes every page (so a closed one
        /// is ready, and its size known), and grows the area to the tallest. It never
        /// shrinks, so nothing jumps back either.
        /// </summary>
        public void Refresh()
        {
            foreach (var (page, _) in _pages)
            {
                page.Refresh();
                _height = Mathf.Max(_height, LayoutUtility.GetPreferredHeight(page.Root));
            }

            if (!Mathf.Approximately(_size.preferredHeight, _height))
            {
                _size.minHeight = _size.preferredHeight = _height;
            }
        }
    }
}
