namespace Flummeri.Core.Playback
{
    /// <summary>
    /// The user's own playback settings, kept on their Jellyfin account so every
    /// Jellyfin app shares them. AudioLanguage is an ISO 639 code ("eng"), or
    /// null to use the headset's language.
    /// </summary>
    public sealed record PlaybackPreferences(string? AudioLanguage)
    {
        public static readonly PlaybackPreferences None = new PlaybackPreferences((string?)null);
    }
}
