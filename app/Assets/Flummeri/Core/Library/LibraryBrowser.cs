using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;

namespace Flummeri.Core.Library
{
    /// <summary>
    /// One library's listing, loaded a page at a time as the user scrolls.
    /// Items are kept by id: an item the server repeats across pages (because
    /// something was added meanwhile) appears once.
    /// </summary>
    public sealed class LibraryBrowser
    {
        private readonly JellyfinClient _client;
        private readonly List<MediaItem> _items = new List<MediaItem>();
        private readonly HashSet<string> _ids = new HashSet<string>();
        private ItemQuery _next;
        private bool _started;

        public LibraryBrowser(JellyfinClient client, MediaLibrary library, LibraryView? view = null)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            Library = library ?? throw new ArgumentNullException(nameof(library));
            View = view ?? LibraryView.Default;
            _next = View.ToQuery(library);
        }

        public MediaLibrary Library { get; }

        /// <summary>The sort, filters and search this listing was made with.</summary>
        public LibraryView View { get; }

        public IReadOnlyList<MediaItem> Items => _items;

        /// <summary>The library's size as the server last reported it.</summary>
        public int TotalCount { get; private set; }

        public bool IsLoading { get; private set; }

        public bool HasMore => !_started || _next.StartIndex < TotalCount;

        /// <summary>
        /// Loads the next page and returns the items it added (none if a load
        /// is already running or the end was reached). Errors propagate as
        /// <see cref="JellyfinException"/>; calling again retries the same page.
        /// </summary>
        public async Task<IReadOnlyList<MediaItem>> LoadMoreAsync(CancellationToken cancellationToken)
        {
            if (IsLoading || !HasMore)
            {
                return Array.Empty<MediaItem>();
            }

            IsLoading = true;
            try
            {
                var page = await _client.GetItemsAsync(_next, cancellationToken);
                _started = true;
                TotalCount = page.TotalCount;
                _next = page.Items.Count == 0
                    ? _next with { StartIndex = TotalCount }
                    : _next.NextPage(page);

                var added = new List<MediaItem>(page.Items.Count);
                foreach (var item in page.Items)
                {
                    if (_ids.Add(item.Id))
                    {
                        _items.Add(item);
                        added.Add(item);
                    }
                }

                return added;
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
