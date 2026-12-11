using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Flummeri.Platform
{
    /// <summary>
    /// Downloads poster images into mipmapped textures (posters are seen at a
    /// slant and a distance, so they need mips to stay sharp without
    /// shimmering). Caches by URL, which changes when the image does, and
    /// limits how many downloads run at once so scrolling stays smooth.
    /// Dispose to free every texture it made.
    /// </summary>
    public sealed class PosterImageLoader : IDisposable
    {
        private readonly Dictionary<Uri, Texture2D> _cache = new Dictionary<Uri, Texture2D>();
        private readonly SemaphoreSlim _slots;
        private bool _disposed;

        public PosterImageLoader(int maxConcurrentDownloads = 4)
        {
            _slots = new SemaphoreSlim(maxConcurrentDownloads);
        }

        public async Task<Texture2D> LoadAsync(Uri url, CancellationToken cancellationToken)
        {
            if (_cache.TryGetValue(url, out var cached))
            {
                return cached;
            }

            await _slots.WaitAsync(cancellationToken);
            try
            {
                if (_cache.TryGetValue(url, out cached))
                {
                    return cached;
                }

                using var web = UnityWebRequest.Get(url);
                await WebRequests.SendAsync(web, cancellationToken);
                if (web.result != UnityWebRequest.Result.Success)
                {
                    throw new IOException($"Poster download failed: {web.error}");
                }

                ThrowIfDisposed();
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
                {
                    anisoLevel = 4,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp,
                };
                if (!texture.LoadImage(web.downloadHandler.data, markNonReadable: true))
                {
                    UnityEngine.Object.Destroy(texture);
                    throw new IOException("Poster image couldn't be decoded.");
                }

                _cache[url] = texture;
                return texture;
            }
            finally
            {
                _slots.Release();
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var texture in _cache.Values)
            {
                UnityEngine.Object.Destroy(texture);
            }

            _cache.Clear();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(PosterImageLoader));
            }
        }
    }
}
