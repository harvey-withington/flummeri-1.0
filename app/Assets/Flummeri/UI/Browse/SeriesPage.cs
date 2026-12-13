using System;
using System.Collections.Generic;
using System.Threading;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Platform;
using Flummeri.UI.Components;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Browse
{
    /// <summary>
    /// A TV series in the library's place: its name with Back, its seasons as
    /// tabs, and the chosen season's episodes. It opens on the season the user
    /// is part-way through, scrolled to the next episode. Picking an episode
    /// plays it. Errors show in place with Retry; a rejected token goes to
    /// <c>onError</c>, like the library's.
    /// </summary>
    public sealed class SeriesPage
    {
        private const int StillPixelHeight = 360;

        private readonly UiKit _kit;
        private readonly JellyfinClient _client;
        private readonly PosterImageLoader _images;
        private readonly Action<MediaItem> _onPlay;
        private readonly Func<Exception, bool> _signedOut;
        private readonly TMPro.TextMeshProUGUI _title;
        private readonly RectTransform _seasons;
        private readonly StatusMessage _status;
        private readonly ScrollRect _scroll;
        private readonly RectTransform _episodes;
        private readonly Dictionary<string, Button> _seasonButtons = new Dictionary<string, Button>();
        private CancellationTokenSource? _open;
        private MediaItem? _series;
        private string? _seasonId;

        /// <param name="signedOut">Handles a rejected token (true) or leaves the error to this page (false).</param>
        public SeriesPage(UiKit kit, Transform parent, JellyfinClient client, PosterImageLoader images,
            Action<MediaItem> onPlay, Action onBack, Func<Exception, bool> signedOut)
        {
            _kit = kit;
            _client = client;
            _images = images;
            _onPlay = onPlay;
            _signedOut = signedOut;
            Root = kit.Column("Series", parent);
            Root.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var top = kit.Row("Top", Root);
            kit.IconButton(top, Icon.ArrowBack, Strings.Get("series.back"), onBack);
            _title = kit.Text(top, string.Empty, TextStyle.Title);
            _title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _title.maxVisibleLines = 1;
            _seasons = kit.Row("Seasons", Root);
            _status = new StatusMessage(kit, Root);
            _scroll = kit.VerticalScroll("Episodes", Root, out _episodes, kit.Mm(kit.Theme.Spacing) * 0.5f);
            Root.gameObject.SetActive(false);
        }

        public RectTransform Root { get; }

        public bool IsOpen => Root.gameObject.activeSelf;

        /// <summary>Shows <paramref name="series"/> and loads its seasons; ends with <paramref name="lifetime"/> or <see cref="Close"/>.</summary>
        public void Open(MediaItem series, CancellationToken lifetime)
        {
            Close();
            _open = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            _series = series;
            _title.text = series.ProductionYear is int year ? Strings.Get("series.titleAndYear", series.Name, year) : series.Name;
            Root.gameObject.SetActive(true);
            LoadSeasons();
        }

        public void Close()
        {
            _open?.Cancel();
            _open?.Dispose();
            _open = null;
            _series = null;
            _seasonId = null;
            UiKit.ClearChildren(_seasons);
            _seasonButtons.Clear();
            UiKit.ClearChildren(_episodes);
            Root.gameObject.SetActive(false);
        }

        private void LoadSeasons()
        {
            var series = _series!;
            _status.ShowLoading();
            AsyncWork.Run(async cancellation =>
            {
                var seasons = (await _client.GetSeasonsAsync(series.Id, cancellation)).Items;
                foreach (var season in seasons)
                {
                    _seasonButtons[season.Id] = _kit.Button(_seasons, season.Name, () => ShowSeason(season.Id));
                }

                var start = SeriesGuide.StartingSeason(seasons);
                if (start == null)
                {
                    _status.ShowInfo(Strings.Get("series.empty"));
                    return;
                }

                ShowSeason(start.Id);
            }, _open!.Token, error => ShowError(error, LoadSeasons));
        }

        private void ShowSeason(string seasonId)
        {
            _seasonId = seasonId;
            foreach (var tab in _seasonButtons)
            {
                _kit.SetSelected(tab.Value, tab.Key == seasonId);
            }

            UiKit.ClearChildren(_episodes);
            LoadEpisodes();
        }

        private void LoadEpisodes()
        {
            var series = _series!;
            var seasonId = _seasonId!;
            _status.ShowLoading();
            AsyncWork.Run(async cancellation =>
            {
                var episodes = (await _client.GetEpisodesAsync(series.Id, seasonId, cancellation)).Items;
                if (seasonId != _seasonId)
                {
                    return;
                }

                if (episodes.Count == 0)
                {
                    _status.ShowInfo(Strings.Get("series.noEpisodes"));
                    return;
                }

                _status.Hide();
                var next = SeriesGuide.NextEpisode(episodes);
                RectTransform? nextRow = null;
                foreach (var episode in episodes)
                {
                    var row = new EpisodeRow(_kit, _episodes, episode, _onPlay);
                    if (episode == next)
                    {
                        nextRow = row.Root;
                    }

                    if (episode.PrimaryImageTag != null)
                    {
                        row.ShowStill(_images,_client.GetPrimaryImageUrl(episode.Id, episode.PrimaryImageTag, StillPixelHeight), cancellation);
                    }
                }

                ScrollTo(nextRow);
            }, _open!.Token, error => ShowError(error, LoadEpisodes));
        }

        // Brings the next episode to the top of the list (or as near as the list's end allows).
        private void ScrollTo(RectTransform? row)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_episodes);
            var overflow = _episodes.rect.height - _scroll.viewport.rect.height;
            _scroll.verticalNormalizedPosition = row == null || overflow <= 0f
                ? 1f
                : 1f - Mathf.Clamp01((-row.anchoredPosition.y - row.rect.height * (1f - row.pivot.y)) / overflow);
        }

        private void ShowError(Exception error, Action retry)
        {
            if (!_signedOut(error))
            {
                _status.ShowError(ErrorText.For(error, _client.ServerUrl), retry);
            }
        }
    }
}
