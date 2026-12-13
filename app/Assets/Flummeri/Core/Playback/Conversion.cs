namespace Flummeri.Core.Playback
{
    /// <summary>What the server converts as a film plays, if anything.</summary>
    public enum Conversion
    {
        /// <summary>The file plays as it is.</summary>
        None,

        /// <summary>The video, to H.264 (and the audio with it where needed): the headset can't decode the video.</summary>
        Video,

        /// <summary>The audio only, to AC-3 / E-AC-3; the video is copied untouched.</summary>
        Audio,
    }
}
