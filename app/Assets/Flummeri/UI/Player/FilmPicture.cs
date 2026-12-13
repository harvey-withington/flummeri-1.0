using System;
using Flummeri.Core.Formats;
using Flummeri.Core.Playback;
using Flummeri.Rendering;
using Flummeri.UI.Screens;
using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// Where a film is seen: its compositor layer (<see cref="VideoSurface"/>),
    /// the darkened stage and the environment around it (<see cref="FilmSurroundings"/>), and where the user has put it (dragged,
    /// recentred, tilted for lying down), kept when the layer is rebuilt for a
    /// new format or screen shape, or comes back after the library.
    /// </summary>
    public sealed class FilmPicture : IDisposable
    {
        // "Lying down" tilts the picture up by this much.
        private const float LyingDownPitch = -55f;

        private readonly Camera _head;
        private readonly IControlsPanel _panel;
        private readonly FilmSurroundings _surroundings;
        private readonly Color _dim;
        private PlaybackStage? _stage;
        private (Pose Pose, ScreenShape Shape)? _placed; // where the picture was when its layer went, until a recentre
        private bool _controlsShown = true;
        private bool _playing;

        public FilmPicture(Camera head, IControlsPanel panel, FilmSurroundings surroundings, Color dim)
        {
            _head = head;
            _panel = panel;
            _surroundings = surroundings;
            _dim = dim;
        }

        /// <summary>The layer showing now, or null.</summary>
        public VideoSurface? Surface { get; private set; }

        public bool LyingDown { get; private set; }

        /// <summary>Makes a layer for <paramref name="format"/> (in place of any before), where the last one was.</summary>
        public VideoSurface Show(VideoFormat format, int frameWidth, int frameHeight, ViewSettings view)
        {
            _stage ??= new PlaybackStage(_head, _surroundings.Room, _dim);
            Remove();
            var surface = VideoSurface.Create(format, frameWidth, frameHeight, _head.transform.position, _panel.Front, view);
            if (_placed is var (pose, shape))
            {
                // Where the user moved it; a new shape stands at its own distance, facing the same way.
                if (shape == surface.Shape)
                {
                    surface.Pose = pose;
                }
                else
                {
                    surface.Aim(_head.transform.position, pose.rotation);
                }
            }

            Surface = surface;
            _surroundings.Surround(surface, _head.transform.position);
            SetControlsShown(_controlsShown);
            return surface;
        }

        /// <summary>Takes the layer away, remembering where it was. Detach the decoder from it first.</summary>
        public void Remove()
        {
            if (Surface == null)
            {
                return;
            }

            _placed = (Surface.Pose, Surface.Shape);
            UnityEngine.Object.Destroy(Surface.gameObject);
            Surface = null;
        }

        /// <summary>Gives up the darkened stage too (the library is showing), till the next <see cref="Show"/>.</summary>
        public void RemoveStage()
        {
            _surroundings.Dispose();
            _stage?.Dispose();
            _stage = null;
        }

        /// <summary>Puts the picture back in front of the user (their new front), level, forgetting any drag.</summary>
        public void Recentre()
        {
            _placed = null;
            LyingDown = false;
            if (Surface != null)
            {
                Surface.Place(_head.transform.position, _panel.Front);
                _surroundings.Recentre(_head.transform.position, Surface.Facing);
            }
        }

        /// <summary>Tilts the picture up for watching lying back, or back to level.</summary>
        public void ToggleLyingDown()
        {
            if (Surface == null)
            {
                return;
            }

            LyingDown = !LyingDown;
            var yaw = Surface.Facing.eulerAngles.y;
            Surface.Aim(_head.transform.position, Quaternion.Euler(LyingDown ? LyingDownPitch : 0f, yaw, 0f));
        }

        /// <summary>
        /// While the controls show, the film is flat and dimmed: stereo depth could
        /// otherwise put the picture in front of them.
        /// </summary>
        public void SetControlsShown(bool shown)
        {
            _controlsShown = shown;
            _surroundings.Watching = _playing && !shown;
            if (Surface != null)
            {
                Surface.Flattened = shown;
            }

            if (_stage != null)
            {
                _stage.Dimmed = shown;
            }
        }

        /// <summary>Whether the film is playing: the surroundings dim only while it plays with the controls away.</summary>
        public void SetPlaying(bool playing)
        {
            _playing = playing;
            _surroundings.Watching = playing && !_controlsShown;
        }

        public void Dispose()
        {
            Remove();
            RemoveStage();
        }
    }
}
