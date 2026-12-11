using System;
using System.Collections.Generic;
using System.Threading;
using Flummeri.Core.Library;
using Flummeri.Platform;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Components
{
    /// <summary>
    /// A scrolling grid of <see cref="PosterCard"/>s, keyed by item id. Asks
    /// for more (<see cref="NearEnd"/>) when the user scrolls close to the bottom.
    /// </summary>
    public sealed class PosterGrid
    {
        private const float NearEndFraction = 0.15f;

        private readonly UiKit _kit;
        private readonly PosterImageLoader _posters;
        private readonly Func<MediaItem, Uri?> _posterUrl;
        private readonly Action<MediaItem> _onSelect;
        private readonly ScrollRect _scroll;
        private readonly RectTransform _content;
        private readonly Dictionary<string, PosterCard> _cards = new Dictionary<string, PosterCard>();

        public PosterGrid(UiKit kit, Transform parent, PosterImageLoader posters, Func<MediaItem, Uri?> posterUrl, Action<MediaItem> onSelect)
        {
            _kit = kit;
            _posters = posters;
            _posterUrl = posterUrl;
            _onSelect = onSelect;

            Root = UiKit.Node("Poster Grid", parent);
            Root.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _scroll = Root.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = kit.Mm(kit.Theme.ScrollStep);

            var viewport = UiKit.Node("Viewport", Root);
            UiKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            // A clear graphic so the ray can grab and drag anywhere on the grid.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            _scroll.viewport = viewport;

            _content = UiKit.Node("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = Vector2.zero;
            var grid = _content.gameObject.AddComponent<GridLayoutGroup>();
            var width = kit.Mm(kit.Theme.PosterWidth);
            var gap = kit.Mm(kit.Theme.Spacing);
            grid.cellSize = new Vector2(width, width / PosterCard.PosterAspect + kit.Mm(kit.Theme.TextBody) * 2.6f + kit.Mm(kit.Theme.TextCaption) * 1.6f);
            grid.spacing = new Vector2(gap, gap * 1.5f);
            grid.childAlignment = TextAnchor.UpperCenter;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.content = _content;
            _scroll.onValueChanged.AddListener(_ => CheckNearEnd());
        }

        /// <summary>Raised when the user has scrolled near the end of what's loaded.</summary>
        public event Action? NearEnd;

        public RectTransform Root { get; }

        public int Count => _cards.Count;

        public void Append(IEnumerable<MediaItem> items, CancellationToken cancellationToken)
        {
            foreach (var item in items)
            {
                if (_cards.ContainsKey(item.Id))
                {
                    continue;
                }

                var card = new PosterCard(_kit, _content, item, _onSelect);
                _cards.Add(item.Id, card);
                var url = _posterUrl(item);
                if (url != null)
                {
                    _ = card.LoadPosterAsync(_posters, url, cancellationToken);
                }
            }

            // Size the content now, so CheckNearEnd sees the new height.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
        }

        public void Clear()
        {
            foreach (var card in _cards.Values)
            {
                UnityEngine.Object.Destroy(card.Root.gameObject);
            }

            _cards.Clear();
            _scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>Call after appending: a short first page may not fill the view, so there's nothing to scroll.</summary>
        public void CheckNearEnd()
        {
            var overflow = _content.rect.height - _scroll.viewport.rect.height;
            if (overflow <= 0f || _scroll.verticalNormalizedPosition <= NearEndFraction)
            {
                NearEnd?.Invoke();
            }
        }
    }
}
