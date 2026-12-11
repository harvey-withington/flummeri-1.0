using System;
using Flummeri.Core.Formats;
using Flummeri.Core.Playback;
using Unity.XR.CompositionLayers;
using Unity.XR.CompositionLayers.Services;
using UnityEngine;

namespace Flummeri.Rendering
{
    /// <summary>
    /// The compositor layer a video plays on: a sphere around the viewer for
    /// 180°/360° video, a flat screen otherwise. It sits under the eye buffer,
    /// so anything Unity draws (the controls) shows over it wherever the eye
    /// buffer isn't transparent. Read <see cref="Surface"/> each frame: it
    /// becomes non-zero once the runtime has made the Android Surface.
    /// </summary>
    public sealed class VideoSurface : MonoBehaviour
    {
        /// <summary>How far away, and how wide, a flat video screen is (metres).</summary>
        public const float ScreenDistance = 3.5f;
        public const float ScreenWidth = 3.2f;

        private CompositionLayer? _layer;
        private VideoLayerData? _data;
        private bool _immersive;

        /// <summary>
        /// Stereo video shown flat (both eyes see the left picture), so it looks
        /// further away than anything drawn in front of it, such as the controls.
        /// </summary>
        public bool Flattened
        {
            set
            {
                if (_data != null)
                {
                    _data.Flattened = value;
                }
            }
        }

        /// <summary>The android.view.Surface JNI reference, or zero until it exists.</summary>
        public IntPtr Surface { get; private set; }

        /// <summary>Whether this format can play on a surface layer (fisheye can't yet).</summary>
        public static bool Supports(VideoFormat format) => format.Projection != Projection.Fisheye;

        /// <summary>
        /// Makes the layer for a video, centred on <paramref name="front"/> (level) from the viewer's
        /// eye position. Pass the user's chosen front, not their gaze, so the film doesn't follow
        /// whichever poster they happened to be looking at.
        /// </summary>
        public static VideoSurface Create(VideoFormat format, int frameWidth, int frameHeight, Vector3 eye, Vector3 front)
        {
            if (!Supports(format))
            {
                throw new NotSupportedException($"No surface layer for {format.Projection} video yet.");
            }

            var eyes = StereoFrame.For(format, frameWidth, frameHeight);
            var host = new GameObject("Video layer");
            host.SetActive(false);
            var surface = host.AddComponent<VideoSurface>();
            surface._immersive = format.Projection == Projection.Equirectangular;
            surface.Place(eye, front);
            VideoLayerData data;
            if (surface._immersive)
            {
                data = new VideoSphereLayerData
                {
                    CentralHorizontalAngle = Mathf.Deg2Rad * format.CoverageDegrees,
                };
            }
            else
            {
                data = new VideoScreenLayerData
                {
                    Width = ScreenWidth,
                    Height = ScreenWidth / (float)eyes.DisplayAspect,
                };
            }

            Debug.Log($"[FLUMMERI] Video layer {data.GetType().Name}: frame {frameWidth}x{frameHeight}, {format}, " +
                $"left {eyes.Left}, right {eyes.Right}, aspect {eyes.DisplayAspect:0.###}");
            data.FrameWidth = frameWidth;
            data.FrameHeight = frameHeight;
            data.Eyes = eyes;
            surface._data = data;

            surface._layer = host.AddComponent<CompositionLayer>();
            surface._layer.ChangeLayerDataType(data);
            // Below the eye buffer (negative order), so the controls draw over the video.
            // Left to itself the first layer takes the free order 0, which is on top of everything.
            surface._layer.Order = CompositionLayerManager.GetFirstUnusedLayer(false);
            host.SetActive(true);
            Debug.Log($"[FLUMMERI] Video layer order {surface._layer.Order}");
            return surface;
        }

        /// <summary>Centres the video on <paramref name="front"/> from <paramref name="eye"/>, e.g. again after a recentre.</summary>
        public void Place(Vector3 eye, Vector3 front)
        {
            var forward = Vector3.ProjectOnPlane(front, Vector3.up);
            forward = forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
            Aim(eye, Quaternion.LookRotation(forward, Vector3.up));
        }

        /// <summary>Which way the picture's centre faces from the viewer.</summary>
        public Quaternion Facing => transform.rotation;

        /// <summary>
        /// Turns the picture to <paramref name="facing"/> around <paramref name="eye"/>: the sphere
        /// rotates in place; a flat screen moves round the viewer at its distance, facing them.
        /// </summary>
        public void Aim(Vector3 eye, Quaternion facing)
        {
            var position = _immersive ? eye : eye + facing * Vector3.forward * ScreenDistance;
            transform.SetPositionAndRotation(position, facing);
        }

        private void Update()
        {
            if (Surface != IntPtr.Zero || _layer == null)
            {
                return;
            }

            if (CompositionLayerManager.TryGetLayerId(_layer, out var id))
            {
                Surface = VideoLayers.SurfaceFor(id);
            }
        }
    }
}
