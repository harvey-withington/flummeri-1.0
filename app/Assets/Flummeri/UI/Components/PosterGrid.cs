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
    /// A scrolling grid of <see cref="PosterCard"/>s over a list of items, kept
    /// once by item id. Asks for more (<see cref="NearEnd"/>) when the user
    /// scrolls close to the bottom. Only the rows on screen, and one either side,
    /// have cards: as the grid scrolls, cards leaving the view are bound to the
    /// items coming in, so a library of thousands costs no more to draw, lay out
    /// or hold in memory than one screenful.
    /// </summary>
    public sealed class PosterGrid
    {
        private const float NearEndFraction = 0.15f;

        // Rows above and below the view that have cards, so a short scroll doesn't show blanks.
        private const int MarginRows = 1;

        private readonly UiKit _kit;
        private readonly PosterImageLoader _posters;
        private readonly Func<MediaItem, Uri?> _posterUrl;
        private readonly Action<MediaItem> _onSelect;
        private readonly ScrollRect _scroll;
        private readonly RectTransform _content;
        private readonly Vector2 _cell;
        private readonly Vector2 _spacing;
        private readonly List<MediaItem> _items = new List<MediaItem>();
        private readonly HashSet<string> _ids = new HashSet<string>();
        private readonly Dictionary<int, PosterCard> _shown = new Dictionary<int, PosterCard>();
        private readonly Stack<PosterCard> _spare = new Stack<PosterCard>();
        private readonly List<int> _leaving = new List<int>();
        private (int First, int Last, int Columns) _window = (0, -1, 0);
        private CancellationToken _lifetime;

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

            var width = kit.Mm(kit.Theme.PosterWidth);
            var gap = kit.Mm(kit.Theme.Spacing);
            _cell = new Vector2(width, width / PosterCard.PosterAspect + kit.Mm(kit.Theme.TextBody) * 2.6f + kit.Mm(kit.Theme.TextCaption) * 1.6f);
            _spacing = new Vector2(gap, gap * 1.5f);

            // Cards are placed by hand: a layout group would lay out every item's card.
            _content = UiKit.Node("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = Vector2.zero;
            _scroll.content = _content;
            _scroll.onValueChanged.AddListener(_ =>
            {
                Refresh();
                CheckNearEnd();
            });

            // The first page comes before the view has its size, and the columns follow its width.
            ViewSignals.For(viewport.gameObject).Resized += () => Refresh(relayout: true);
        }

        /// <summary>Raised when the user has scrolled near the end of what's loaded.</summary>
        public event Action? NearEnd;

        public RectTransform Root { get; }

        public int Count => _items.Count;

        public void Append(IEnumerable<MediaItem> items, CancellationToken cancellationToken)
        {
            _lifetime = cancellationToken;
            foreach (var item in items)
            {
                if (_ids.Add(item.Id))
                {
                    _items.Add(item);
                }
            }

            Refresh(relayout: true);
        }

        public void Clear()
        {
            foreach (var index in new List<int>(_shown.Keys))
            {
                Retire(index);
            }

            _items.Clear();
            _ids.Clear();
            _scroll.verticalNormalizedPosition = 1f;
            Refresh(relayout: true);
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

        private float Pitch => _cell.y + _spacing.y;

        // Sizes the content for every item, then gives cards to the rows in view (and a margin), from the spare ones first.
        private void Refresh(bool relayout = false)
        {
            var columns = Mathf.Max(1, Mathf.FloorToInt((_scroll.viewport.rect.width + _spacing.x) / (_cell.x + _spacing.x)));
            var rows = (_items.Count + columns - 1) / columns;
            if (relayout)
            {
                _content.sizeDelta = new Vector2(0f, Mathf.Max(0f, rows * Pitch - _spacing.y));
            }

            var top = Mathf.Max(0f, _content.anchoredPosition.y);
            var window = (
                First: Mathf.Max(0, Mathf.FloorToInt(top / Pitch) - MarginRows),
                Last: Mathf.Min(rows - 1, Mathf.FloorToInt((top + _scroll.viewport.rect.height) / Pitch) + MarginRows),
                Columns: columns);
            if (!relayout && window == _window)
            {
                return;
            }

            var moved = relayout || window.Columns != _window.Columns;
            _window = window;
            var first = window.First * columns;
            var last = Mathf.Min(_items.Count - 1, (window.Last + 1) * columns - 1);

            _leaving.Clear();
            foreach (var index in _shown.Keys)
            {
                if (index < first || index > last)
                {
                    _leaving.Add(index);
                }
            }

            foreach (var index in _leaving)
            {
                Retire(index);
            }

            for (var index = first; index <= last; index++)
            {
                if (_shown.TryGetValue(index, out var card))
                {
                    if (moved)
                    {
                        Place(card, index, columns);
                    }

                    continue;
                }

                card = Take(_items[index]);
                _shown[index] = card;
                Place(card, index, columns);
                if (_posterUrl(_items[index]) is Uri url)
                {
                    card.ShowPoster(_posters, url, _lifetime);
                }
            }
        }

        private PosterCard Take(MediaItem item)
        {
            if (_spare.Count == 0)
            {
                var created = new PosterCard(_kit, _content, item, _onSelect);
                created.Root.anchorMin = created.Root.anchorMax = created.Root.pivot = new Vector2(0f, 1f);
                created.Root.sizeDelta = _cell;
                return created;
            }

            var card = _spare.Pop();
            card.Bind(item);
            card.Root.gameObject.SetActive(true);
            return card;
        }

        private void Retire(int index)
        {
            var card = _shown[index];
            _shown.Remove(index);
            card.HidePoster();
            card.Root.gameObject.SetActive(false);
            _spare.Push(card);
        }

        // Centred columns, rows down from the top.
        private void Place(PosterCard card, int index, int columns)
        {
            var used = columns * _cell.x + (columns - 1) * _spacing.x;
            var left = (_scroll.viewport.rect.width - used) / 2f;
            card.Root.anchoredPosition = new Vector2(
                left + index % columns * (_cell.x + _spacing.x),
                -(index / columns) * Pitch);
        }
    }
}
