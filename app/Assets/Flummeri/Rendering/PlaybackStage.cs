using UnityEngine;
using UnityEngine.XR.OpenXR.CompositionLayers;
using UnityEngine.XR.OpenXR.NativeTypes;

namespace Flummeri.Rendering
{
    /// <summary>
    /// Clears the stage for a video under the eye buffer: the room is hidden,
    /// the camera clears to transparent and the eye buffer is composited with
    /// its alpha, so the video shows wherever Unity draws nothing and the
    /// controls stay on top. <see cref="Dispose"/> puts the room back.
    /// </summary>
    public sealed class PlaybackStage : System.IDisposable
    {
        private readonly Camera _camera;
        private readonly GameObject? _room;
        private readonly CameraClearFlags _clearFlags;
        private readonly Color _background;
        private readonly VideoDimmer _dimmer;
        private bool _disposed;

        public PlaybackStage(Camera camera, GameObject? room, Color dim)
        {
            _camera = camera;
            _room = room;
            _dimmer = VideoDimmer.Create(camera.transform, dim);
            _clearFlags = camera.clearFlags;
            _background = camera.backgroundColor;

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            if (room != null)
            {
                room.SetActive(false);
            }

            OpenXRLayerUtility.SetDefaultLayerFlags(XrCompositionLayerFlags.SourceAlpha);
        }

        /// <summary>Darkens the video (fading), e.g. while its controls show.</summary>
        public bool Dimmed
        {
            set => _dimmer.Dimmed = value;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_dimmer != null)
            {
                Object.Destroy(_dimmer.gameObject);
            }

            OpenXRLayerUtility.ClearDefaultLayerFlags();
            if (_camera != null)
            {
                _camera.clearFlags = _clearFlags;
                _camera.backgroundColor = _background;
            }

            if (_room != null)
            {
                _room.SetActive(true);
            }
        }
    }
}
