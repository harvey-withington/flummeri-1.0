using System;
using Flummeri.Cinema.Shared;
using Flummeri.Core.Preferences;
using Flummeri.Rendering;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// What's round the film while it plays: the user's cinema environment
    /// round a flat screen (none round a 180°/360° picture, which fills the
    /// view), and the library's room, which the playback stage hides. Each
    /// environment is a scene with a <see cref="CinemaSet"/>, loaded beside the
    /// app's while a film shows and placed round the viewer. The environment is
    /// read afresh each time the picture is shown, so one chosen in Settings
    /// while the film waits under the library is there on return.
    /// </summary>
    public sealed class FilmSurroundings : IDisposable
    {
        private readonly Func<CinemaEnvironment> _environment;
        private CinemaSet? _set;
        private string? _setScene;  // the scene loaded, or loading
        private int _generation;    // moves on when the set is taken away, so a late load is dropped
        private bool _watching;
        private bool _visible;

        /// <param name="environment">The user's environment as it is now.</param>
        public FilmSurroundings(GameObject? room, Func<CinemaEnvironment> environment)
        {
            Room = room;
            _environment = environment;
        }

        /// <summary>The library's room, hidden while a film plays.</summary>
        public GameObject? Room { get; }

        /// <summary>Whether the film is being watched (controls away): the environment dims.</summary>
        public bool Watching
        {
            set
            {
                _watching = value;
                _set?.SetWatching(value);
            }
        }

        /// <summary>
        /// Puts the environment round <paramref name="surface"/>, facing it from
        /// <paramref name="eye"/> the first time; hides it for a 180°/360° picture.
        /// </summary>
        public void Surround(VideoSurface surface, Vector3 eye)
        {
            var scene = SceneFor(_environment());
            if (scene != _setScene)
            {
                Dispose();
            }

            _visible = !surface.Immersive;
            if (scene == null)
            {
                return;
            }

            if (_set != null)
            {
                _set.gameObject.SetActive(_visible);
            }
            else if (_setScene == null)
            {
                Load(scene, eye, surface.Facing);
            }
        }

        /// <summary>Turns the environment to face the user's new front, as the picture was.</summary>
        public void Recentre(Vector3 eye, Quaternion facing) => _set?.Place(eye, facing);

        /// <summary>Takes the environment away (the library is showing), till the next <see cref="Surround"/>.</summary>
        public void Dispose()
        {
            _generation++;
            if (_set != null)
            {
                SceneManager.UnloadSceneAsync(_set.gameObject.scene);
            }

            _set = null;
            _setScene = null;
        }

        private static string? SceneFor(CinemaEnvironment environment) => environment switch
        {
            CinemaEnvironment.BlackHole => "BlackHole",
            _ => null,
        };

        private void Load(string sceneName, Vector3 eye, Quaternion facing)
        {
            _setScene = sceneName;
            var generation = _generation;
            var loading = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (loading == null)
            {
                // Not in the build: the film plays in the dark.
                Debug.LogError($"[FLUMMERI] Cinema set scene '{sceneName}' is not in the build.");
                return;
            }

            // The scene joins the list as its load starts: this one, not another of the same name.
            var scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            loading.completed += _ =>
            {
                var set = CinemaSet.In(scene);
                if (generation != _generation || set == null)
                {
                    if (set == null)
                    {
                        Debug.LogError($"[FLUMMERI] Scene '{sceneName}' has no CinemaSet at its root.");
                    }

                    SceneManager.UnloadSceneAsync(scene);
                    return;
                }

                _set = set;
                set.Place(eye, facing);
                set.SetWatching(_watching);
                set.gameObject.SetActive(_visible);
            };
        }
    }
}
