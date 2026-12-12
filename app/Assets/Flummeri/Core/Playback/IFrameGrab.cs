using System;
using System.Collections.Generic;

namespace Flummeri.Core.Playback
{
    /// <summary>One frame-reading job. Dispose to cancel it.</summary>
    public interface IFrameGrab : IDisposable
    {
        FrameGrabStatus Status { get; }

        /// <summary>Frames read so far.</summary>
        int Frames { get; }

        /// <summary>Every frame's pixels, packed ARGB, once <see cref="FrameGrabStatus.Done"/>.</summary>
        IReadOnlyList<int> Pixels { get; }

        /// <summary>Why it failed, once <see cref="FrameGrabStatus.Failed"/>.</summary>
        string? Error { get; }
    }
}
