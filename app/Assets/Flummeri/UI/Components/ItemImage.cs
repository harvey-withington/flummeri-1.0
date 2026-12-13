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
    /// An item's picture in a fixed frame (a poster, an episode still), with
    /// its Watched badge (text as well as colour) or resume bar. Until the image
    /// loads, or if it can't, the frame shows the raised surface. The picture is
    /// held from <see cref="Show"/> till <see cref="Hide"/>, another item is
    /// bound (<see cref="Bind"/>, for a recycled card) or the frame is destroyed,
    /// so the loader can free it once nothing shows it.
    /// </summary>
    public sealed class ItemImage
    {
        private readonly float _aspect;
        private readonly RawImage _image;
        private readonly AspectRatioFitter _fit;
        private readonly RectTransform _watched;
        private readonly RectTransform _progress;
        private readonly RectTransform _played;
        private string _itemId = string.Empty;
        private CancellationTokenSource? _loading;
        private (PosterImageLoader Loader, Uri Url)? _held;
        private bool _failed;

        /// <param name="height">The frame's height in canvas units; its width comes from the layout.</param>
        public ItemImage(UiKit kit, Transform parent, MediaItem item, float aspect, float height)
        {
            _aspect = aspect;
            Frame = UiKit.Node("Frame", parent);
            UiKit.SetPreferredHeight(Frame, height);
            Backing = Frame.gameObject.AddComponent<Image>();
            Backing.color = kit.Theme.SurfaceRaised;
            Backing.raycastTarget = false;

            // Images keep their own shape: a wide screenshot (what Jellyfin serves when
            // there's no poster) fills the frame and is cropped, not squashed.
            Frame.gameObject.AddComponent<RectMask2D>();
            _image = UiKit.Node("Image", Frame).gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            // Hidden by colour, never by disabling: a RectMask2D turns clipping off for
            // a graphic enabled outside it and culls it a frame late, so a poster that
            // loaded off-screen would flash outside the panel. Clear meshes aren't drawn.
            _image.canvasRenderer.cullTransparentMesh = true;
            _image.color = Color.clear;
            _fit = _image.gameObject.AddComponent<AspectRatioFitter>();
            _fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            ViewSignals.For(Frame.gameObject).Destroyed += Hide;

            _watched = AddWatchedBadge(kit, Frame);
            (_progress, _played) = AddProgressBar(kit, Frame);
            Bind(item);
        }

        public RectTransform Frame { get; }

        /// <summary>The frame's backing: the graphic a card's button tints.</summary>
        public Image Backing { get; }

        /// <summary>Whether the picture is showing or on its way.</summary>
        public bool IsShown => _loading != null || _held != null;

        /// <summary>Shows <paramref name="item"/>'s watched state instead, with no picture till <see cref="Show"/>.</summary>
        public void Bind(MediaItem item)
        {
            Hide();
            _itemId = item.Id;
            _failed = false;
            _fit.aspectRatio = _aspect;
            var state = item.WatchState;
            _watched.gameObject.SetActive(state.Played);
            var resumable = !state.Played && state.IsResumable && state.PlayedPercentage is double;
            _progress.gameObject.SetActive(resumable);
            if (resumable)
            {
                _played.anchorMax = new Vector2(Mathf.Clamp01((float)(state.PlayedPercentage!.Value / 100.0)), 1f);
            }
        }

        /// <summary>
        /// Loads and shows the picture, holding it until <see cref="Hide"/> or the
        /// frame is destroyed. A failed download leaves the plain backing; it isn't
        /// an error to report.
        /// </summary>
        public void Show(PosterImageLoader loader, Uri url, CancellationToken lifetime)
        {
            if (IsShown || _failed)
            {
                return;
            }

            _loading = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            _ = LoadAsync(loader, url, _loading);
        }

        /// <summary>Stops loading the picture, or gives it back, leaving the plain backing.</summary>
        public void Hide()
        {
            _loading?.Cancel();
            _loading = null;
            if (_held is (PosterImageLoader loader, Uri url))
            {
                loader.Release(url);
                _held = null;
            }

            if (_image != null)
            {
                _image.texture = null;
                _image.color = Color.clear;
            }
        }

        private async Task LoadAsync(PosterImageLoader loader, Uri url, CancellationTokenSource loading)
        {
            try
            {
                var texture = await loader.AcquireAsync(url, loading.Token);
                if (_loading != loading || _image == null)
                {
                    loader.Release(url);
                    return;
                }

                _held = (loader, url);
                _fit.aspectRatio = (float)texture.width / texture.height;
                _image.texture = texture;
                _image.color = Color.white;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e) when (!(e is ObjectDisposedException))
            {
                // Not tried again for this item: scrolling past it would ask every time.
                if (_loading == loading)
                {
                    _failed = true;
                }

                Debug.LogWarning($"[FLUMMERI] Image for {_itemId}: {e.Message}");
            }
            finally
            {
                if (_loading == loading)
                {
                    _loading = null;
                }

                loading.Dispose();
            }
        }

        private static RectTransform AddWatchedBadge(UiKit kit, RectTransform frame)
        {
            var badge = kit.Row("Watched", frame);
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, 1f);
            var pad = (int)(kit.Mm(kit.Theme.Spacing) * 0.4f);
            badge.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(pad * 2, pad * 2, pad, pad);
            var fitter = badge.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            badge.anchoredPosition = new Vector2(-pad, -pad);
            var background = badge.gameObject.AddComponent<Image>();
            background.color = kit.Theme.Watched;
            background.raycastTarget = false;
            var label = kit.Text(badge, Strings.Get("poster.watched"), TextStyle.Caption);
            label.color = kit.Theme.AccentText;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return badge;
        }

        // The track, and the played part, whose width Bind sets.
        private static (RectTransform Track, RectTransform Played) AddProgressBar(UiKit kit, RectTransform frame)
        {
            var height = kit.Mm(kit.Theme.Spacing) * 0.5f;
            var track = kit.Fill(frame, "Progress", new Color(0f, 0f, 0f, 0.6f)).rectTransform;
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.sizeDelta = new Vector2(0f, height);
            var bar = kit.Fill(track, "Played", kit.Theme.Progress).rectTransform;
            bar.anchorMin = Vector2.zero;
            bar.offsetMin = bar.offsetMax = Vector2.zero;
            return (track, bar);
        }
    }
}
