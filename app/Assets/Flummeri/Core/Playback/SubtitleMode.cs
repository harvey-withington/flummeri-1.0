namespace Flummeri.Core.Playback
{
    /// <summary>Jellyfin's subtitle modes: which subtitles show when a film starts.</summary>
    public enum SubtitleMode
    {
        /// <summary>The track the file marks as default or forced.</summary>
        Default,

        /// <summary>A track in the subtitle language, always.</summary>
        Always,

        /// <summary>Only forced subtitles (foreign dialogue in a film otherwise in your language).</summary>
        OnlyForced,

        /// <summary>None unless asked for.</summary>
        None,

        /// <summary>Subtitles in the subtitle language when the audio is in another; forced ones otherwise.</summary>
        Smart,
    }
}
