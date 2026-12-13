using System;
using System.Collections.Generic;
using Flummeri.Core.Playback;
using UnityEngine;

namespace Flummeri.Platform
{
    /// <summary>
    /// Media3 ExoPlayer on the Quest, through FlummeriVideoPlayer.java. Frames
    /// go straight to a compositor surface (decision 0003): hand the layer's
    /// Surface to <see cref="AttachSurface"/> before or after <see cref="Open"/>.
    /// Call from Unity's main thread only.
    /// </summary>
    public sealed class AndroidVideoPlayer : IVideoPlayer
    {
        private const string JavaClass = "com.goodeggsoftware.flummeri.video.FlummeriVideoPlayer";

        private AndroidJavaObject? _player;
        private IntPtr _setSurface;
        private int _tracksVersion = -1;
        private IReadOnlyList<AudioTrack> _audioTracks = Array.Empty<AudioTrack>();

        public AndroidVideoPlayer()
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            _player = new AndroidJavaObject(JavaClass, activity);
            _setSurface = AndroidJNIHelper.GetMethodID(_player.GetRawClass(), "setSurface", "(Landroid/view/Surface;)V");
        }

        private static string[]? _decodableVideoTypes;
        private static string[]? _decodableAudioTypes;

        /// <summary>The video MIME types the headset has decoders for, asked once (see <c>VideoCodecs</c>).</summary>
        public static IReadOnlyCollection<string> DecodableVideoTypes => _decodableVideoTypes ??= DecodableTypes("decodableVideoTypes");

        /// <summary>The audio MIME types the headset has decoders for, asked once (see <c>AudioCodecs</c>).</summary>
        public static IReadOnlyCollection<string> DecodableAudioTypes => _decodableAudioTypes ??= DecodableTypes("decodableAudioTypes");

        private static string[] DecodableTypes(string method)
        {
            using var player = new AndroidJavaClass(JavaClass);
            return player.CallStatic<string[]>(method);
        }

        public PlaybackSnapshot Snapshot => _player == null ? PlaybackSnapshot.Idle : Read(_player);

        /// <summary>Sends frames to an android.view.Surface (a JNI reference), or detaches with IntPtr.Zero.</summary>
        public void AttachSurface(IntPtr surface)
        {
            if (_player == null)
            {
                return;
            }

            AndroidJNI.CallVoidMethod(_player.GetRawObject(), _setSurface, new[] { new jvalue { l = surface } });
        }

        public void Open(Uri url, IReadOnlyDictionary<string, string> headers, TimeSpan start)
        {
            var flat = new List<string>(headers.Count * 2);
            foreach (var header in headers)
            {
                flat.Add(header.Key);
                flat.Add(header.Value);
            }

            _tracksVersion = -1;
            _player?.Call("open", url.AbsoluteUri, flat.ToArray(), (long)start.TotalMilliseconds);
        }

        public void Play() => _player?.Call("play");

        public void Pause() => _player?.Call("pause");

        public void SeekTo(TimeSpan position) => _player?.Call("seekTo", (long)position.TotalMilliseconds);

        public void SelectAudioTrack(string trackId) => _player?.Call("selectAudioTrack", trackId);

        public void PreferAudioLanguage(string? language) => _player?.Call("preferAudioLanguage", language ?? string.Empty);

        public void ToneMapHdr(bool on, int width, int height) => _player?.Call("toneMapHdr", on, width, height);

        public void SetSpeed(float speed) => _player?.Call("setSpeed", speed);

        public DecoderInfo ReadDecoderInfo()
        {
            if (_player == null)
            {
                return DecoderInfo.Unknown;
            }

            // [video decoder, video format, audio decoder, audio format, dropped frames, HDR handling]; "" when unknown.
            var info = _player.Call<string[]>("decoderInfo");
            static string? Known(string value) => value.Length == 0 ? null : value;
            return new DecoderInfo(
                Known(info[0]),
                Known(info[1]),
                Known(info[2]),
                Known(info[3]),
                long.TryParse(info[4], out var dropped) ? dropped : 0,
                int.TryParse(info[5], out var hdr) ? (HdrHandling)hdr : HdrHandling.None);
        }

        public void Dispose()
        {
            if (_player == null)
            {
                return;
            }

            _player.Call("release");
            _player.Dispose();
            _player = null;
        }

        private PlaybackSnapshot Read(AndroidJavaObject player)
        {
            var state = player.Call<long[]>("state");
            var status = (PlaybackStatus)state[0];
            if ((int)state[5] != _tracksVersion)
            {
                _tracksVersion = (int)state[5];
                _audioTracks = ParseTracks(player.Call<string[]>("audioTracks"));
            }

            var error = status == PlaybackStatus.Failed ? player.Call<string>("error") : null;
            return new PlaybackSnapshot(
                status,
                state[1] != 0,
                TimeSpan.FromMilliseconds(state[2]),
                TimeSpan.FromMilliseconds(state[3]),
                TimeSpan.FromMilliseconds(state[4]),
                _audioTracks,
                error);
        }

        private static IReadOnlyList<AudioTrack> ParseTracks(string[] entries)
        {
            var tracks = new List<AudioTrack>(entries.Length);
            foreach (var entry in entries)
            {
                var parts = entry.Split('\t');
                if (parts.Length < 4)
                {
                    continue;
                }

                tracks.Add(new AudioTrack(parts[0], parts[1], parts[2].Length == 0 ? null : parts[2], parts[3] == "1"));
            }

            return tracks;
        }
    }
}
