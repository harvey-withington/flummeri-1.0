using System;
using System.Threading;
using System.Threading.Tasks;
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
    /// One film or series: poster, title, a Watched badge and a resume bar.
    /// Shared by every browser and selection prototype (docs/UI-CONVENTIONS.md).
    /// The watched state is shown as text as well as colour.
    /// </summary>
    public sealed class PosterCard
    {
        public const float PosterAspect = 2f / 3f;

        private readonly RawImage _poster;
        private readonly AspectRatioFitter _fit;

        public PosterCard(UiKit kit, Transform parent, MediaItem item, Action<MediaItem> onSelect)
        {
            ItemId = item.Id;
            var theme = kit.Theme;
            Root = kit.Column("Poster " + item.Id, parent, gap: kit.Mm(theme.Spacing) * 0.35f);

            var frame = UiKit.Node("Frame", Root);
            frame.gameObject.AddComponent<LayoutElement>().preferredHeight = kit.Mm(theme.PosterWidth) / PosterAspect;
            var backing = frame.gameObject.AddComponent<Image>();
            backing.color = theme.SurfaceRaised;
            backing.raycastTarget = false;

            // The whole card is the target; a drag scrolls the grid instead of selecting.
            var hit = Root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var select = Root.gameObject.AddComponent<Button>();
            select.targetGraphic = backing;
            select.onClick.AddListener(() => onSelect(item));

            // Images keep their own shape: a wide screenshot (what Jellyfin serves when
            // there's no poster) fills the frame and is cropped, not squashed.
            frame.gameObject.AddComponent<RectMask2D>();
            _poster = UiKit.Node("Image", frame).gameObject.AddComponent<RawImage>();
            _poster.raycastTarget = false;
            _poster.enabled = false;
            _fit = _poster.gameObject.AddComponent<AspectRatioFitter>();
            _fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            _fit.aspectRatio = PosterAspect;

            if (item.WatchState.Played)
            {
                AddWatchedBadge(kit, frame);
            }
            else if (item.WatchState.IsResumable && item.WatchState.PlayedPercentage is double percent)
            {
                AddProgressBar(kit, frame, (float)(percent / 100.0));
            }

            var title = kit.Text(Root, item.Name);
            title.maxVisibleLines = 2;
            if (item.ProductionYear is int year)
            {
                kit.Text(Root, year.ToString(), TextStyle.Caption);
            }
        }

        public string ItemId { get; }

        public RectTransform Root { get; }

        /// <summary>Loads the poster; a failed download leaves the plain backing, it isn't an error to report.</summary>
        public async Task LoadPosterAsync(PosterImageLoader loader, Uri url, CancellationToken cancellationToken)
        {
            try
            {
                var texture = await loader.LoadAsync(url, cancellationToken);
                if (_poster != null)
                {
                    _fit.aspectRatio = (float)texture.width / texture.height;
                    _poster.texture = texture;
                    _poster.enabled = true;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e) when (!(e is ObjectDisposedException))
            {
                Debug.LogWarning($"[FLUMMERI] Poster for {ItemId}: {e.Message}");
            }
        }

        private static void AddWatchedBadge(UiKit kit, RectTransform frame)
        {
            var badge = kit.Row("Watched", frame);
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, 1f);
            var pad = (int)(kit.Mm(kit.Theme.Spacing) * 0.4f);
            badge.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(pad * 2, pad * 2, pad, pad);
            badge.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            badge.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            badge.anchoredPosition = new Vector2(-pad, -pad);
            var background = badge.gameObject.AddComponent<Image>();
            background.color = kit.Theme.Watched;
            background.raycastTarget = false;
            var label = kit.Text(badge, Strings.Get("poster.watched"), TextStyle.Caption);
            label.color = kit.Theme.AccentText;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void AddProgressBar(UiKit kit, RectTransform frame, float fraction)
        {
            var height = kit.Mm(kit.Theme.Spacing) * 0.5f;
            var track = kit.Fill(frame, "Progress", new Color(0f, 0f, 0f, 0.6f)).rectTransform;
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.sizeDelta = new Vector2(0f, height);
            var bar = kit.Fill(track, "Played", kit.Theme.Progress).rectTransform;
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            bar.offsetMin = bar.offsetMax = Vector2.zero;
        }
    }
}
