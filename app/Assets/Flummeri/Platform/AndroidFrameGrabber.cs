using System;
using System.Collections.Generic;
using Flummeri.Core.Playback;
using UnityEngine;

namespace Flummeri.Platform
{
    /// <summary>Frames decoded with MediaCodec, through FrameGrabber.java, as grey luma. Main thread only.</summary>
    public sealed class AndroidFrameGrabber : IFrameGrabber
    {
        private const string JavaClass = "com.goodeggsoftware.flummeri.video.FrameGrabber";

        // Small frames are plenty for levels, and quick to read and pass over.
        private const int MaxSide = 192;

        public IFrameGrab Start(Uri url, IReadOnlyDictionary<string, string> headers, IReadOnlyList<TimeSpan> times, bool exact)
        {
            var flat = new List<string>(headers.Count * 2);
            foreach (var header in headers)
            {
                flat.Add(header.Key);
                flat.Add(header.Value);
            }

            var milliseconds = new long[times.Count];
            for (var i = 0; i < times.Count; i++)
            {
                milliseconds[i] = (long)times[i].TotalMilliseconds;
            }

            return new Grab(new AndroidJavaObject(JavaClass, url.AbsoluteUri, flat.ToArray(), milliseconds, exact, MaxSide));
        }

        private sealed class Grab : IFrameGrab
        {
            private AndroidJavaObject? _grabber;
            private IReadOnlyList<int>? _pixels;
            private string? _error;
            private FrameGrabStatus _status = FrameGrabStatus.Running;
            private int _frames;

            public Grab(AndroidJavaObject grabber)
            {
                _grabber = grabber;
            }

            public FrameGrabStatus Status
            {
                get
                {
                    Poll();
                    return _status;
                }
            }

            public int Frames
            {
                get
                {
                    Poll();
                    return _frames;
                }
            }

            public IReadOnlyList<int> Pixels => _pixels ?? Array.Empty<int>();

            public string? Error => _error;

            public void Dispose()
            {
                if (_grabber == null)
                {
                    return;
                }

                _grabber.Call("cancel");
                _grabber.Dispose();
                _grabber = null;
            }

            // Reads the Java side until it finishes, then keeps the result and lets it go.
            private void Poll()
            {
                if (_grabber == null || _status != FrameGrabStatus.Running)
                {
                    return;
                }

                _frames = _grabber.Call<int>("frames");
                _status = (FrameGrabStatus)_grabber.Call<int>("status");
                if (_status == FrameGrabStatus.Done)
                {
                    _pixels = _grabber.Call<int[]>("pixels");
                }
                else if (_status == FrameGrabStatus.Failed)
                {
                    _error = _grabber.Call<string>("error");
                }

                if (_status != FrameGrabStatus.Running)
                {
                    _grabber.Dispose();
                    _grabber = null;
                }
            }
        }
    }
}
