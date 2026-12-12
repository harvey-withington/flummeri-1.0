using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;

namespace Flummeri.Core.Library
{
    /// <summary>
    /// Each library's filter choices, asked of the server once per sign-in. A
    /// failed load isn't kept, so asking again retries.
    /// </summary>
    public sealed class FilterOptionsCache
    {
        private readonly JellyfinClient _client;
        private readonly Dictionary<string, FilterOptions> _loaded = new Dictionary<string, FilterOptions>();

        public FilterOptionsCache(JellyfinClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public async Task<FilterOptions> GetAsync(MediaLibrary library, CancellationToken cancellationToken)
        {
            if (_loaded.TryGetValue(library.Id, out var known))
            {
                return known;
            }

            var options = await _client.GetFilterOptionsAsync(library, cancellationToken);
            _loaded[library.Id] = options;
            return options;
        }
    }
}
