namespace Flummeri.Core.Playback
{
    /// <summary>
    /// The user's own playback settings, kept on their Jellyfin account so every
    /// Jellyfin app shares them. Languages are ISO 639 codes ("eng"), or null:
    /// for audio, the headset's language; for subtitles, none chosen.
    /// </summary>
    public sealed record PlaybackPreferences(string? AudioLanguage)
    {
        public static readonly PlaybackPreferences None = new PlaybackPreferences((string?)null);

        public string? SubtitleLanguage { get; init; }

        /// <summary>When subtitles show without being asked for (Jellyfin's subtitle mode).</summary>
        public SubtitleMode SubtitleMode { get; init; } = SubtitleMode.Default;
    }
}
