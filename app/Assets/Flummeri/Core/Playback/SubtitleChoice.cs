using System;
using System.Collections.Generic;
using System.Linq;
using Flummeri.Core.Library;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// Which subtitles a film starts with, following the user's Jellyfin
    /// subtitle mode and language, as Jellyfin's own apps do. Only text
    /// subtitles can be shown here; picture subtitles (PGS, DVD) are listed but
    /// never chosen.
    /// </summary>
    public static class SubtitleChoice
    {
        /// <summary>The film's subtitle tracks, in Jellyfin's order.</summary>
        public static IReadOnlyList<ItemStream> Tracks(MediaItem item) =>
            item.Streams.Where(s => s.Kind == ItemStreamKind.Subtitle).ToList();

        /// <summary>Whether a track can be drawn here: text, which the server hands over as SRT.</summary>
        public static bool CanShow(ItemStream track) => track.IsText;

        /// <summary>The track to start with (Jellyfin's index), or null for none.</summary>
        public static int? Initial(MediaItem item, PlaybackPreferences preferences)
        {
            var tracks = Tracks(item).Where(CanShow).ToList();
            var language = preferences.SubtitleLanguage;
            ItemStream? InLanguage(IEnumerable<ItemStream> from) => language == null
                ? null
                : from.FirstOrDefault(t => string.Equals(t.Language, language, StringComparison.OrdinalIgnoreCase));
            // Forced subtitles in the user's language (another language's are for another audio track).
            ItemStream? Forced() => language == null ? tracks.FirstOrDefault(t => t.IsForced) : InLanguage(tracks.Where(t => t.IsForced));
            ItemStream? Full() => InLanguage(tracks.Where(t => !t.IsForced)) ?? InLanguage(tracks);

            var chosen = preferences.SubtitleMode switch
            {
                SubtitleMode.None => null,
                SubtitleMode.OnlyForced => Forced(),
                SubtitleMode.Always => Full() ?? (language == null ? tracks.FirstOrDefault(t => !t.IsForced) : null) ?? Forced(),
                SubtitleMode.Smart => AudioIsForeign(item, preferences) ? Full() ?? Forced() : Forced(),
                _ => InLanguage(tracks.Where(t => t.IsDefault || t.IsForced)) ?? tracks.FirstOrDefault(t => t.IsDefault || t.IsForced),
            };
            return chosen?.Index;
        }

        // Whether the audio the film starts with (the user's audio language, else the default track)
        // is in a language other than their subtitle language.
        private static bool AudioIsForeign(MediaItem item, PlaybackPreferences preferences)
        {
            if (preferences.SubtitleLanguage == null)
            {
                return false;
            }

            var audio = item.Streams.Where(s => s.Kind == ItemStreamKind.Audio).ToList();
            var playing = audio.FirstOrDefault(a => string.Equals(a.Language, preferences.AudioLanguage, StringComparison.OrdinalIgnoreCase))
                ?? audio.FirstOrDefault(a => a.IsDefault)
                ?? audio.FirstOrDefault();
            return playing?.Language != null && !string.Equals(playing.Language, preferences.SubtitleLanguage, StringComparison.OrdinalIgnoreCase);
        }
    }
}
