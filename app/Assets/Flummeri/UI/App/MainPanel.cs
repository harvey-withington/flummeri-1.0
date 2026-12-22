using System;
using System.Collections;
using System.Collections.Generic;
using Flummeri.UI.Screens;
using Flummeri.UI.Theme;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Flummeri.UI.App
{
    /// <summary>
    /// The world-space panel the screens are drawn on: canvas units are
    /// millimetres. It's placed once, in front of where the user is looking
    /// when tracking starts, and then stays put in the room (never head-locked).
    /// Point at it and hold either grip to move it: it follows the pointer, held
    /// where it was gripped, turning to face the user. Where it's let go is kept
    /// for the session (for browsing and for the player's controls apart) until
    /// Settings resets it (<see cref="ResetPlacement"/>).
    /// </summary>
    public sealed class MainPanel : MonoBehaviour, IControlsPanel
    {
        private const float TrackingWaitSeconds = 2f;
        private const int RecentreSettleFrames = 3;

        private FlummeriTheme _theme = null!;
        private Camera _head = null!;
        private Canvas _canvas = null!;
        private TrackedDeviceGraphicRaycaster _raycaster = null!;
        private bool _playing;
        private readonly List<XRInputSubsystem> _inputs = new List<XRInputSubsystem>();
        private readonly RayGrab _grab = new RayGrab();
        private readonly KeptPlacements _kept = new KeptPlacements();
        private XRNode? _holding;
        private readonly Dictionary<XRNode, bool> _gripWasDown = new Dictionary<XRNode, bool>();

        /// <summary>Where screens go: the panel's area inside its padding.</summary>
        public RectTransform Content { get; private set; } = null!;

        public static MainPanel Create(FlummeriTheme theme, Camera head)
        {
            var go = new GameObject("Main Panel", typeof(RectTransform));
            var panel = go.AddComponent<MainPanel>();
            panel._theme = theme;
            panel._head = head;
            panel.Build();
            return panel;
        }

        private void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.worldCamera = _head;
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            _raycaster = gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(_theme.PanelWidth, _theme.PanelHeight) * 1000f;
            rect.localScale = Vector3.one * 0.001f;

            var background = gameObject.AddComponent<Image>();
            background.color = _theme.Surface;

            var padding = _theme.Millimetres(_theme.Spacing) * 2f;
            Content = UiKit.Node("Content", transform);
            UiKit.Stretch(Content);
            Content.offsetMin = new Vector2(padding, padding);
            Content.offsetMax = new Vector2(-padding, -padding);

            PlaceInFront();
        }

        private IEnumerator Start()
        {
            // The head pose arrives a few frames after start; place again once it has.
            var waited = 0f;
            while (_head.transform.localPosition == Vector3.zero && waited < TrackingWaitSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            PlaceInFront();
            SubsystemManager.GetSubsystems(_inputs);
            foreach (var input in _inputs)
            {
                input.trackingOriginUpdated += OnRecentered;
            }
        }

        private void OnDestroy()
        {
            foreach (var input in _inputs)
            {
                input.trackingOriginUpdated -= OnRecentered;
            }
        }

        // Putting the headset on (the app regains focus) or recentring brings the
        // browser back in front: the app may have started while the headset sat on a desk.
        // While a video plays the panel stays with the picture instead.
        private void OnApplicationFocus(bool focused)
        {
            if (focused && !_playing)
            {
                PlaceInFront();
            }
        }

        private void OnRecentered(XRInputSubsystem _) => StartCoroutine(PlaceAfterRecentre());

        // The event comes before the camera has the recentred pose; placing at once used the old one.
        private IEnumerator PlaceAfterRecentre()
        {
            for (var i = 0; i < RecentreSettleFrames; i++)
            {
                yield return null;
            }

            PlaceInFront();
            Recentred?.Invoke();
        }

        /// <summary>
        /// The user's front: level, the way they faced at launch, on putting the
        /// headset on, or at their last recentre. Films play centred on it.
        /// </summary>
        public Vector3 Front { get; private set; } = Vector3.forward;

        /// <summary>Raised after a recentre has moved <see cref="Front"/> (and the panel).</summary>
        public event Action? Recentred;

        /// <summary>
        /// While a video plays the panel drops below the picture, nearer than the
        /// picture's apparent depth (see the theme), and is as tall as the controls;
        /// afterwards it goes back to full size where it was.
        /// </summary>
        public void SetPlaybackLayout(bool playing)
        {
            _playing = playing;
            SetVisible(true);
            ((RectTransform)transform).sizeDelta = new Vector2(_theme.PanelWidth, _theme.PanelHeight) * 1000f;
            Place(Front, playing);
        }

        // During playback the panel is as tall as the controls (their option pages come and go).
        private void LateUpdate()
        {
            if (!_playing)
            {
                return;
            }

            var screen = FirstActiveChild(Content);
            if (screen == null)
            {
                return;
            }

            var rect = (RectTransform)transform;
            var height = LayoutUtility.GetPreferredHeight(screen) + _theme.Millimetres(_theme.Spacing) * 4f;
            if (!Mathf.Approximately(rect.sizeDelta.y, height))
            {
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
                KeepAboveFloor();
            }
        }

        private static RectTransform? FirstActiveChild(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (child.gameObject.activeSelf)
                {
                    return (RectTransform)child;
                }
            }

            return null;
        }

        /// <summary>
        /// Brings the panel back where the user last moved it, or else in front of
        /// where they're looking now, at eye level, whatever the layout.
        /// </summary>
        public void Summon()
        {
            if (!PlaceKept())
            {
                Place(Gaze(), lowered: false);
            }
        }

        /// <summary>Whether the panel is drawn and takes pointer input.</summary>
        public bool IsVisible => _canvas.enabled;

        /// <summary>
        /// Hides or shows the panel. Only the canvas and its raycaster switch off:
        /// the screens under it keep running (the player reads the controller each frame).
        /// </summary>
        public void SetVisible(bool visible)
        {
            _canvas.enabled = visible;
            _raycaster.enabled = visible;
        }

        bool IControlsPanel.IsPointedAt => IsPointedAtBy(XRNode.RightHand) || IsPointedAtBy(XRNode.LeftHand);

        public bool IsHeld => _holding != null;

        /// <summary>A recentre from the controls: as if the user had recentred the headset.</summary>
        public void Recentre()
        {
            PlaceInFront();
            Recentred?.Invoke();
        }

        /// <summary>Forgets where the user moved the panel, and recentres: for a panel lost somewhere odd.</summary>
        public void ResetPlacement()
        {
            _kept.Clear();
            Recentre();
        }

        /// <summary>Whether a <paramref name="hand"/> controller's ray is on the visible panel now.</summary>
        public bool IsPointedAtBy(XRNode hand) =>
            ControllerRays.TryGetRay(hand, out var ray) && TryHit(ray, out _);

        // The panel is solid to the rays by its own shape, whatever the UI module
        // last reported, so a ray on it never reaches the picture behind.
        private bool TryHit(Ray ray, out Vector3 point)
        {
            point = default;
            var plane = new Plane(transform.forward, transform.position);
            if (!IsVisible || !plane.Raycast(ray, out var distance))
            {
                return false;
            }

            point = ray.GetPoint(distance);
            var local = transform.InverseTransformPoint(point);
            return ((RectTransform)transform).rect.Contains(new Vector2(local.x, local.y));
        }

        // A grip pressed while pointing at the panel takes hold of it till it's let go.
        private void Update()
        {
            foreach (var hand in ControllerRays.Hands)
            {
                var down = ControllerButtons.IsDown(hand, CommonUsages.gripButton);
                _gripWasDown.TryGetValue(hand, out var was);
                _gripWasDown[hand] = down;
                if (_holding == hand && !down)
                {
                    _holding = null;
                    _kept.Keep(_playing, transform, _head.transform.position, Front);
                }
                else if (_holding == null && down && !was
                    && ControllerRays.TryGetRay(hand, out var ray)
                    && TryHit(ray, out var hit))
                {
                    _holding = hand;
                    _grab.Begin(ray, hit, transform.position);
                }
            }

            if (_holding is XRNode holding && ControllerRays.TryGetRay(holding, out var pointer))
            {
                var position = _grab.Follow(pointer, Time.unscaledDeltaTime);
                var toward = position - _head.transform.position;
                if (toward.sqrMagnitude > 0.0001f)
                {
                    transform.SetPositionAndRotation(position, Quaternion.LookRotation(toward, Vector3.up));
                    KeepAboveFloor();
                }
            }
        }

        /// <summary>Makes the user's current gaze their front, and puts the panel there.</summary>
        public void PlaceInFront()
        {
            Front = Gaze();
            Place(Front, _playing);
        }

        private Vector3 Gaze()
        {
            var forward = Vector3.ProjectOnPlane(_head.transform.forward, Vector3.up);
            return forward.sqrMagnitude < 0.01f ? Vector3.forward : forward.normalized;
        }

        // Distance changes keep the panel's angular size and position: canvas units are
        // millimetres at the browsing distance, so nearer means proportionally smaller.
        // Where the user moved the panel for this layout wins over the default spot.
        private void Place(Vector3 forward, bool lowered)
        {
            var distance = _playing ? _theme.PlaybackPanelDistance : _theme.PanelDistance;
            var ratio = distance / _theme.PanelDistance;
            var drop = (lowered ? _theme.PlaybackPanelDrop : _theme.PanelDrop) * ratio;
            transform.localScale = Vector3.one * (0.001f * ratio);
            if (PlaceKept())
            {
                return;
            }

            transform.SetPositionAndRotation(
                _head.transform.position + forward * distance + Vector3.down * drop,
                Quaternion.LookRotation(forward, Vector3.up));
            KeepAboveFloor();
        }

        // A kept spot is relative to the head, so a lower head (sitting down) could put it under the floor.
        private bool PlaceKept()
        {
            if (!_kept.TryPlace(_playing, transform, _head.transform.position, Front))
            {
                return false;
            }

            KeepAboveFloor();
            return true;
        }

        private void KeepAboveFloor() => Floor.KeepAbove((RectTransform)transform, _theme.FloorHeight, _theme.FloorClearance);
    }
}
