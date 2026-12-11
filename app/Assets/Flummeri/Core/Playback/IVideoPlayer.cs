using System;
using System.Collections.Generic;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// Plays one video. The Quest implementation decodes into a compositor
    /// surface (decision 0003); where the picture goes is the implementation's
    /// business, not Core's. Commands return at once; read <see cref="Snapshot"/>
    /// each frame for the outcome.
    /// </summary>
    public interface IVideoPlayer : IDisposable
    {
        PlaybackSnapshot Snapshot { get; }

        void Open(Uri url, IReadOnlyDictionary<string, string> headers, TimeSpan start);

        void Play();

        void Pause();

        void SeekTo(TimeSpan position);

        void SelectAudioTrack(string trackId);
    }
}
