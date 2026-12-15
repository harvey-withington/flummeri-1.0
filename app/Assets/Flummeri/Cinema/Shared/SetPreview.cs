using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// Lets a cinema set be tried on its own: open its scene and press Play.
    /// With a headset on Quest Link it starts XR and puts your eyes at the set's
    /// viewpoint; without one, the Game view looks from there (hold the right
    /// mouse button to look round). Space or A toggles "watching" (lights down,
    /// glass dark); R or a click on the right thumbstick recentres.
    /// Lives on an EditorOnly object, so it never reaches the app, and stands
    /// aside when the set is loaded by the app or a test (another scene is open).
    /// </summary>
    public sealed class SetPreview : MonoBehaviour
    {
        private const float LookSpeed = 0.15f;

        [SerializeField] private CinemaSet _set = null!;
        [SerializeField] private Camera _camera = null!;

        private InputAction _toggle = null!;
        private InputAction _recentre = null!;
        private bool _watching;
        private bool _startedXR;
        private Vector2 _look;

        private void Awake()
        {
            if (SceneManager.sceneCount > 1)
            {
                Destroy(gameObject);
                return;
            }

            _toggle = new InputAction("Toggle watching", InputActionType.Button);
            _toggle.AddBinding("<Keyboard>/space");
            _toggle.AddBinding("<XRController>{RightHand}/primaryButton");
            _recentre = new InputAction("Recentre", InputActionType.Button);
            _recentre.AddBinding("<Keyboard>/r");
            _recentre.AddBinding("<XRController>{RightHand}/thumbstickClicked");
            _toggle.Enable();
            _recentre.Enable();

            var head = _camera.gameObject.AddComponent<TrackedPoseDriver>();
            head.positionInput = new InputActionProperty(new InputAction(binding: "<XRHMD>/centerEyePosition"));
            head.rotationInput = new InputActionProperty(new InputAction(binding: "<XRHMD>/centerEyeRotation"));
        }

        private IEnumerator Start()
        {
            var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager != null && manager.activeLoader == null)
            {
                yield return manager.InitializeLoader();
                if (manager.activeLoader != null)
                {
                    manager.StartSubsystems();
                    _startedXR = true;
                }
                else
                {
                    Debug.Log("[FLUMMERI] No headset on Quest Link: previewing in the Game view.");
                }
            }

            // Let the headset report a pose first.
            yield return new WaitForSecondsRealtime(0.5f);
            Recentre();
        }

        private void Update()
        {
            if (_toggle.WasPressedThisFrame())
            {
                _watching = !_watching;
                _set.SetWatching(_watching);
            }

            if (_recentre.WasPressedThisFrame())
            {
                Recentre();
            }

            var mouse = Mouse.current;
            if (!_startedXR && mouse != null && mouse.rightButton.isPressed)
            {
                _look += mouse.delta.ReadValue() * LookSpeed;
                _look.y = Mathf.Clamp(_look.y, -89f, 89f);
                _camera.transform.localRotation = Quaternion.Euler(-_look.y, _look.x, 0f);
            }
        }

        // Moves the rig (this object) so the eyes are at the set's viewpoint, facing the way it does.
        private void Recentre()
        {
            var viewpoint = _set.Viewpoint;
            var headYaw = Vector3.ProjectOnPlane(_camera.transform.forward, Vector3.up);
            var wantedYaw = Vector3.ProjectOnPlane(viewpoint.forward, Vector3.up);
            if (headYaw.sqrMagnitude > 0.0001f && wantedYaw.sqrMagnitude > 0.0001f)
            {
                var turn = Quaternion.FromToRotation(headYaw.normalized, wantedYaw.normalized);
                transform.rotation = Quaternion.Euler(0f, turn.eulerAngles.y, 0f) * transform.rotation;
            }

            transform.position += viewpoint.position - _camera.transform.position;
        }

        private void OnDestroy()
        {
            _toggle?.Dispose();
            _recentre?.Dispose();
            if (_startedXR)
            {
                var manager = XRGeneralSettings.Instance.Manager;
                manager.StopSubsystems();
                manager.DeinitializeLoader();
            }
        }
    }
}
