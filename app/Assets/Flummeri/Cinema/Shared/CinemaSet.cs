using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// The root of a cinema environment's scene: everything in the set goes
    /// under it. The set is built round its <see cref="_viewpoint"/> (where
    /// the viewer's eyes are, looking along its blue axis at the screen) and,
    /// when it's shown, is turned and moved as one so the viewpoint lands on
    /// the viewer's eyes, facing their front. While it shows, its lighting
    /// (<see cref="SetLighting"/>) is the scene's; and it tells each
    /// <see cref="IWatchingResponder"/> under it when the film is being watched.
    /// </summary>
    public sealed class CinemaSet : MonoBehaviour
    {
        [Tooltip("Where the viewer's eyes are, looking along its blue (forward) axis at the screen.")]
        [SerializeField] private Transform _viewpoint = null!;

        [Tooltip("Copied from the Lighting window when the scene is saved.")]
        [SerializeField] private SetLighting _lighting;

        private SetLighting _before;
        private IWatchingResponder[] _responders = new IWatchingResponder[0];

        public Transform Viewpoint => _viewpoint;

        /// <summary>The set in <paramref name="scene"/>, or null.</summary>
        public static CinemaSet? In(Scene scene) =>
            scene.GetRootGameObjects().Select(root => root.GetComponent<CinemaSet>()).FirstOrDefault(set => set != null);

        /// <summary>Called by the editor when the set's scene is saved.</summary>
        public void KeepLighting(SetLighting lighting) => _lighting = lighting;

        /// <summary>Turns and moves the set so its viewpoint is at <paramref name="eye"/>, facing along <paramref name="facing"/> (level).</summary>
        public void Place(Vector3 eye, Quaternion facing)
        {
            var forward = Vector3.ProjectOnPlane(facing * Vector3.forward, Vector3.up);
            forward = forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
            var viewpointForward = Vector3.ProjectOnPlane(transform.InverseTransformDirection(_viewpoint.forward), Vector3.up);
            var turn = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(viewpointForward, Vector3.up));
            transform.rotation = turn;
            transform.position += eye - _viewpoint.position;
        }

        public void SetWatching(bool watching)
        {
            foreach (var responder in _responders)
            {
                responder.SetWatching(watching);
            }
        }

        private void Awake() => _responders = GetComponentsInChildren<IWatchingResponder>(true);

        private void OnEnable()
        {
            _before = SetLighting.Current();
            _lighting.Apply();
        }

        private void OnDisable() => _before.Apply();
    }
}
