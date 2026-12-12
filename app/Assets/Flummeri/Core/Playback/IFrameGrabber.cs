using System;
using System.Collections.Generic;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// Reads small frames of a film from the server, away from the player, so
    /// its picture can be tuned. Returns at once; poll the job each frame.
    /// </summary>
    public interface IFrameGrabber
    {
        /// <param name="exact">The frame at each time (slower), not the nearest key frame.</param>
        IFrameGrab Start(Uri url, IReadOnlyDictionary<string, string> headers, IReadOnlyList<TimeSpan> times, bool exact);
    }
}
