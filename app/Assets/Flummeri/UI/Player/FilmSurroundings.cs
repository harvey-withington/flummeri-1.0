using System;
using Flummeri.Cinema.BlackHole;
using Flummeri.Core.Preferences;
using Flummeri.Rendering;
using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// What's round the film while it plays: the user's cinema environment
    /// round a flat screen (none round a 180°/360° picture, which fills the
    /// view), and the library's room, which the playback stage hides. The
    /// environment's glass tints while the film is watched with the controls away.
    /// The environment is read afresh each time the picture is shown, so one
    /// chosen in Settings while the film waits under the library is there on return.
    /// </summary>
    public sealed class FilmSurroundings : IDisposable
    {
        private readonly Func<CinemaEnvironment> _environment;
        private BlackHoleScene? _scene;
        private bool _watching;

        /// <param name="environment">The user's environment as it is now.</param>
        public FilmSurroundings(GameObject? room, Func<CinemaEnvironment> environment)
        {
            Room = room;
            _environment = environment;
        }

        /// <summary>The library's room, hidden while a film plays.</summary>
        public GameObject? Room { get; }

        /// <summary>Whether the film is being watched (controls away): the view outside dims.</summary>
        public bool Watching
        {
            set
            {
                _watching = value;
                if (_scene != null)
                {
                    _scene.Watching = value;
                }
            }
        }

        /// <summary>
        /// Puts the environment round <paramref name="surface"/>, facing it from
        /// <paramref name="eye"/> the first time; hides it for a 180°/360° picture.
        /// </summary>
        public void Surround(VideoSurface surface, Vector3 eye)
        {
            if (_environment() == CinemaEnvironment.None)
            {
                Dispose();
                return;
            }

            if (surface.Immersive)
            {
                if (_scene != null)
                {
                    _scene.gameObject.SetActive(false);
                }

                return;
            }

            if (_scene == null)
            {
                _scene = BlackHoleScene.Create(eye, surface.Facing);
                _scene.Watching = _watching;
            }

            _scene.gameObject.SetActive(true);
        }

        /// <summary>Turns the environment to face the user's new front, as the picture was.</summary>
        public void Recentre(Vector3 eye, Quaternion facing)
        {
            if (_scene != null)
            {
                _scene.Place(eye, facing);
            }
        }

        /// <summary>Takes the environment away (the library is showing), till the next <see cref="Surround"/>.</summary>
        public void Dispose()
        {
            if (_scene != null)
            {
                UnityEngine.Object.Destroy(_scene.gameObject);
            }

            _scene = null;
        }
    }
}
