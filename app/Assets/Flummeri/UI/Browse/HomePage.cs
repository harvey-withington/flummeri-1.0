using System;
using System.Threading;
using System.Threading.Tasks;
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
    /// The Home tab: what the user is part-way through (Continue Watching) and
    /// the next episode of each show they're watching (Next Up), as strips of
    /// posters that scroll sideways. Read afresh each time it opens, so a film
    /// just watched moves up or leaves. An empty strip says why; errors show in
    /// place with Retry, and a rejected token goes to <c>signedOut</c>.
    /// </summary>
    public sealed class HomePage
    {
        private const int Limit = 24;
        private const int PosterPixelHeight = 480;

        private readonly UiKit _kit;
        private readonly JellyfinClient _client;
        private readonly PosterImageLoader _posters;
        private readonly Action<MediaItem> _onSelect;
        private readonly Func<Exception, bool> _signedOut;
        private readonly StatusMessage _status;
        private readonly Strip _resume;
        private readonly Strip _nextUp;
        private CancellationTokenSource? _open;

        /// <param name="onSelect">An item was picked: it plays.</param>
        /// <param name="signedOut">Handles a rejected token (true) or leaves the error to this page (false).</param>
        public HomePage(UiKit kit, Transform parent, JellyfinClient client, PosterImageLoader posters,
            Action<MediaItem> onSelect, Func<Exception, bool> signedOut)
        {
            _kit = kit;
            _client = client;
            _posters = posters;
            _onSelect = onSelect;
            _signedOut = signedOut;
            Root = kit.Column("Home", parent);
            Root.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _status = new StatusMessage(kit, Root);
            _resume = new Strip(kit, Root, Strings.Get("home.continue"), Strings.Get("home.continue.empty"));
            _nextUp = new Strip(kit, Root, Strings.Get("home.nextUp"), Strings.Get("home.nextUp.empty"));
            Root.gameObject.SetActive(false);
        }

        public RectTransform Root { get; }

        public bool IsOpen => Root.gameObject.activeSelf;

        /// <summary>Shows the page and reads both strips; ends with <paramref name="lifetime"/> or <see cref="Close"/>.</summary>
        public void Open(CancellationToken lifetime)
        {
            Close();
            _open = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            Root.gameObject.SetActive(true);
            Load();
        }

        public void Close()
        {
            _open?.Cancel();
            _open?.Dispose();
            _open = null;
            _resume.Clear();
            _nextUp.Clear();
            Root.gameObject.SetActive(false);
        }

        private void Load()
        {
            _status.ShowLoading();
            _resume.Hide();
            _nextUp.Hide();
            AsyncWork.Run(async cancellation =>
            {
                var resume = _client.GetContinueWatchingAsync(Limit, cancellation);
                var nextUp = _client.GetNextUpAsync(Limit, cancellation);
                await Task.WhenAll(resume, nextUp);
                Show(resume.Result, nextUp.Result, cancellation);
            }, _open!.Token, error =>
            {
                if (!_signedOut(error))
                {
                    _status.ShowError(ErrorText.For(error, _client.ServerUrl), Load);
                }
            });
        }

        /// <summary>Shows the two strips (posters held till <paramref name="lifetime"/> ends or the page reloads).</summary>
        public void Show(ItemPage resume, ItemPage nextUp, CancellationToken lifetime)
        {
            Root.gameObject.SetActive(true);
            _status.Hide();
            Fill(_resume, resume, lifetime);
            Fill(_nextUp, nextUp, lifetime);
        }

        private void Fill(Strip strip, ItemPage page, CancellationToken cancellation)
        {
            strip.Clear();
            foreach (var item in page.Items)
            {
                var card = new PosterCard(_kit, strip.Content, item, _onSelect);
                UiKit.SetPreferredWidth(card.Root, PosterCard.Size(_kit).x);
                if (_client.GetPosterUrl(item, PosterPixelHeight) is Uri url)
                {
                    card.ShowPoster(_posters, url, cancellation);
                }
            }

            strip.Show(page.Items.Count == 0);
        }

        // A heading, then the posters in a sideways strip, or a line saying there's nothing.
        private sealed class Strip
        {
            private readonly RectTransform _root;
            private readonly ScrollRect _scroll;
            private readonly TMPro.TextMeshProUGUI _empty;

            public Strip(UiKit kit, Transform parent, string heading, string empty)
            {
                _root = kit.Column(heading, parent);
                kit.Text(_root, heading, TextStyle.Title);
                _scroll = kit.HorizontalScroll("Posters", _root, PosterCard.Size(kit).y, out var content);
                Content = content;
                _empty = kit.Text(_root, empty, TextStyle.Muted);
            }

            public RectTransform Content { get; }

            public void Show(bool empty)
            {
                _root.gameObject.SetActive(true);
                _scroll.gameObject.SetActive(!empty);
                _empty.gameObject.SetActive(empty);
                _scroll.horizontalNormalizedPosition = 0f;
            }

            public void Hide() => _root.gameObject.SetActive(false);

            public void Clear() => UiKit.ClearChildren(Content);
        }
    }
}
