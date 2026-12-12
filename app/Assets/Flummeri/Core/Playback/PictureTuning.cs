using System;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// What tuning found a film needs to look like the reference film: blacks
    /// that look black on the headset and a full range of contrast. On the same
    /// scales as the picture dials (-1 to 1), and kept per film. It's correction,
    /// not taste: the user's <see cref="PictureTaste"/> applies on top, the same
    /// for every film.
    /// </summary>
    public sealed record PictureTuning(float Brightness, float Contrast)
    {
        /// <summary>Not tuned: the film is taken to be like the reference.</summary>
        public static readonly PictureTuning None = new PictureTuning(0f, 0f);

        public PictureTuning Clamped() => new PictureTuning(Math.Clamp(Brightness, -1f, 1f), Math.Clamp(Contrast, -1f, 1f));
    }
}
