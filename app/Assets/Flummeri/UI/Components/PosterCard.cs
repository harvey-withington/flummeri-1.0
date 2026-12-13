using System;
using System.Threading;
using Flummeri.Core.Library;
using Flummeri.Platform;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Components
{
    /// <summary>
    /// One film or series: poster, title, a Watched badge and a resume bar
    /// (<see cref="ItemImage"/>). A series says how many episodes are left; an
    /// episode is titled by its series, with its number and name below.
    /// Shared by every browser and selection prototype (docs/UI-CONVENTIONS.md).
    /// </summary>
    public sealed class PosterCard
    {
        public const float PosterAspect = 2f / 3f;

        private readonly ItemImage _poster;
        private readonly TextMeshProUGUI _title;
        private readonly TextMeshProUGUI _caption;

        public PosterCard(UiKit kit, Transform parent, MediaItem item, Action<MediaItem> onSelect)
        {
            Item = item;
            var theme = kit.Theme;
            Root = kit.Column("Poster", parent, gap: kit.Mm(theme.Spacing) * 0.35f);
            _poster = new ItemImage(kit, Root, item, PosterAspect, kit.Mm(theme.PosterWidth) / PosterAspect);

            // The whole card is the target; a drag scrolls the grid instead of selecting.
            var hit = Root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var select = Root.gameObject.AddComponent<Button>();
            select.targetGraphic = _poster.Backing;
            select.onClick.AddListener(() => onSelect(Item));

            _title = kit.Text(Root, string.Empty);
            _title.maxVisibleLines = 2;
            _caption = kit.Text(Root, string.Empty, TextStyle.Caption);
            Bind(item);
        }

        /// <summary>The room a card takes: its poster, two lines of title and a caption.</summary>
        public static Vector2 Size(UiKit kit)
        {
            var width = kit.Mm(kit.Theme.PosterWidth);
            return new Vector2(width, width / PosterAspect + kit.Mm(kit.Theme.TextBody) * 2.6f + kit.Mm(kit.Theme.TextCaption) * 1.6f);
        }

        /// <summary>The item the card shows now.</summary>
        public MediaItem Item { get; private set; }

        public RectTransform Root { get; }

        /// <summary>Shows <paramref name="item"/> instead (a grid recycles cards as it scrolls), with no poster till <see cref="ShowPoster"/>.</summary>
        public void Bind(MediaItem item)
        {
            Item = item;
            _poster.Bind(item);
            _title.text = item.Kind == ItemKind.Episode && item.SeriesName != null ? item.SeriesName : item.Name;
            var caption = Caption(item);
            _caption.text = caption ?? string.Empty;
            _caption.gameObject.SetActive(caption != null);
        }

        /// <summary>Loads and shows the poster, held till <see cref="HidePoster"/> or the card goes.</summary>
        public void ShowPoster(PosterImageLoader loader, Uri url, CancellationToken lifetime) =>
            _poster.Show(loader, url, lifetime);

        /// <summary>Gives the poster back (the card left the view), leaving the plain frame.</summary>
        public void HidePoster() => _poster.Hide();

        // The year; for a series with episodes to go, how many as well; for an episode
        // (titled by its series), which one.
        private static string? Caption(MediaItem item)
        {
            if (item.Kind == ItemKind.Episode && item.SeriesName != null)
            {
                return item.ParentIndexNumber is int season && item.IndexNumber is int number
                    ? Strings.Get("poster.episode", season, number, item.Name)
                    : item.Name;
            }

            var year = item.ProductionYear?.ToString();
            if (item.Kind != ItemKind.Series || !(item.WatchState.UnplayedCount is int left) || left <= 0 || item.WatchState.Played)
            {
                return year;
            }

            var episodes = Strings.Get("poster.episodesLeft", left);
            return year == null ? episodes : Strings.Get("poster.yearAndEpisodes", year, episodes);
        }
    }
}
