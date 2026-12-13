using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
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
    /// shimmering), and limits how many downloads run at once so scrolling stays
    /// smooth. Each <see cref="AcquireAsync"/> is matched by a
    /// <see cref="Release"/>: a texture in use is kept, and released ones are kept
    /// only up to a memory budget, the least recently used freed first, so a
    /// long library can be scrolled without filling the headset's memory. Cached
    /// by URL, which changes when the image does. Dispose to free every texture.
    /// </summary>
    public sealed class PosterImageLoader : IDisposable
    {
        private const long DefaultIdleBudgetBytes = 64L * 1024 * 1024;

        // A full mip chain adds a third to the top level.
        private const float MipChainFactor = 4f / 3f;

        private readonly Dictionary<Uri, Entry> _entries = new Dictionary<Uri, Entry>();
        private readonly LinkedList<Uri> _idle = new LinkedList<Uri>();
        private readonly SemaphoreSlim _slots;
        private readonly long _idleBudgetBytes;
        private long _idleBytes;
        private bool _disposed;

        public PosterImageLoader(int maxConcurrentDownloads = 4, long idleBudgetBytes = DefaultIdleBudgetBytes)
        {
            _slots = new SemaphoreSlim(maxConcurrentDownloads);
            _idleBudgetBytes = idleBudgetBytes;
        }

        /// <summary>The image at <paramref name="url"/>, kept until <see cref="Release"/> is called for it as often.</summary>
        public async Task<Texture2D> AcquireAsync(Uri url, CancellationToken cancellationToken)
        {
            if (TryUse(url, out var cached))
            {
                return cached;
            }

            await _slots.WaitAsync(cancellationToken);
            try
            {
                if (TryUse(url, out cached))
                {
                    return cached;
                }

                var texture = await DownloadAsync(url, cancellationToken);
                ThrowIfDisposed(texture);
                var entry = new Entry(texture);
                _entries[url] = entry;
                if (cancellationToken.IsCancellationRequested)
                {
                    // The caller gave up while it came: keep it for the next one that wants it.
                    MakeIdle(url, entry);
                    cancellationToken.ThrowIfCancellationRequested();
                }

                entry.Users = 1;
                return texture;
            }
            finally
            {
                _slots.Release();
            }
        }

        private bool TryUse(Uri url, [NotNullWhen(true)] out Texture2D? texture)
        {
            texture = null;
            if (!_entries.TryGetValue(url, out var entry))
            {
                return false;
            }

            if (entry.Idle != null)
            {
                _idle.Remove(entry.Idle);
                entry.Idle = null;
                _idleBytes -= entry.Bytes;
            }

            entry.Users++;
            texture = entry.Texture;
            return true;
        }

        /// <summary>Gives back an image from <see cref="AcquireAsync"/>; once nothing uses it, it may be freed.</summary>
        public void Release(Uri url)
        {
            if (_disposed || !_entries.TryGetValue(url, out var entry) || entry.Users == 0)
            {
                return;
            }

            entry.Users--;
            if (entry.Users == 0)
            {
                MakeIdle(url, entry);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var entry in _entries.Values)
            {
                UnityEngine.Object.Destroy(entry.Texture);
            }

            _entries.Clear();
            _idle.Clear();
            _idleBytes = 0;
        }

        private static async Task<Texture2D> DownloadAsync(Uri url, CancellationToken cancellationToken)
        {
            using var web = UnityWebRequest.Get(url);
            await WebRequests.SendAsync(web, cancellationToken);
            if (web.result != UnityWebRequest.Result.Success)
            {
                throw new IOException($"Poster download failed: {web.error}");
            }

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

            return texture;
        }

        // Unused now: kept, most recent last, while the unused ones fit the budget.
        private void MakeIdle(Uri url, Entry entry)
        {
            entry.Idle = _idle.AddLast(url);
            _idleBytes += entry.Bytes;
            while (_idleBytes > _idleBudgetBytes && _idle.First != null)
            {
                var oldest = _idle.First.Value;
                var evicted = _entries[oldest];
                _idle.RemoveFirst();
                _idleBytes -= evicted.Bytes;
                _entries.Remove(oldest);
                UnityEngine.Object.Destroy(evicted.Texture);
            }
        }

        private void ThrowIfDisposed(Texture2D downloaded)
        {
            if (_disposed)
            {
                UnityEngine.Object.Destroy(downloaded);
                throw new ObjectDisposedException(nameof(PosterImageLoader));
            }
        }

        private sealed class Entry
        {
            public Entry(Texture2D texture)
            {
                Texture = texture;
                Bytes = (long)(texture.width * (long)texture.height * 4 * MipChainFactor);
            }

            public Texture2D Texture { get; }

            public long Bytes { get; }

            public int Users { get; set; }

            public LinkedListNode<Uri>? Idle { get; set; }
        }
    }
}
