namespace Flummeri.Core.Playback
{
    /// <summary>What happens to an HDR film's picture on its way to the (SDR) screen.</summary>
    public enum HdrHandling
    {
        /// <summary>Not HDR, or not known yet.</summary>
        None,

        /// <summary>The decoder converts it to SDR, so it looks as graded.</summary>
        ToneMapped,

        /// <summary>The decoder couldn't convert it: shown as if SDR, so flat and washed out.</summary>
        Unconverted,
    }
}
