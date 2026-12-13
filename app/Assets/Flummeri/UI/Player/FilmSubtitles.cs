using System;
using System.Collections.Generic;
using System.Threading;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// The film's subtitles: its tracks, the one showing (to start with, as the
    /// user's Jellyfin subtitle mode says), and its text at a moment. A track is
    /// read from the server when first chosen and kept for the film.
    /// </summary>
    public sealed class FilmSubtitles : IDisposable
    {
        private readonly JellyfinClient _client;
        private readonly string _itemId;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly Dictionary<int, SubtitleTrack> _loaded = new Dictionary<int, SubtitleTrack>();
        private CancellationTokenSource? _loading;

        public FilmSubtitles(JellyfinClient client, MediaItem item, PlaybackPreferences preferences)
        {
            _client = client;
            _itemId = item.Id;
            Tracks = SubtitleChoice.Tracks(item);
            Choose(SubtitleChoice.Initial(item, preferences));
        }

        public IReadOnlyList<ItemStream> Tracks { get; }

        /// <summary>Jellyfin's index of the track chosen, or null for none.</summary>
        public int? Chosen { get; private set; }

        public bool IsLoading => _loading != null;

        /// <summary>Why the chosen track isn't showing, if it failed to load.</summary>
        public string? Problem { get; private set; }

        /// <summary>Raised when the choice, or what's known of it, changes.</summary>
        public event Action? Changed;

        public void Choose(int? index)
        {
            _loading?.Cancel();
            _loading = null;
            Chosen = index;
            Problem = null;
            if (index is int track && !_loaded.ContainsKey(track))
            {
                Load(track);
            }

            Changed?.Invoke();
        }

        /// <summary>The text showing at <paramref name="position"/>, or null.</summary>
        public string? TextAt(TimeSpan position) =>
            Chosen is int track && _loaded.TryGetValue(track, out var subtitles) ? subtitles.TextAt(position) : null;

        private void Load(int track)
        {
            var loading = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            _loading = loading;
            AsyncWork.Run(async cancellation =>
            {
                _loaded[track] = await _client.GetSubtitlesAsync(_itemId, track, cancellation);
                Done(loading);
            }, loading.Token, error =>
            {
                if (_loading == loading)
                {
                    Problem = Strings.Get("player.subtitles.failed", ErrorText.For(error, _client.ServerUrl));
                }

                Done(loading);
            });
        }

        private void Done(CancellationTokenSource loading)
        {
            if (_loading == loading)
            {
                _loading = null;
            }

            loading.Dispose();
            Changed?.Invoke();
        }

        public void Dispose() => _lifetime.Cancel();
    }
}
