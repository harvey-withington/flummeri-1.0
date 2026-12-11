using System;
using System.Collections;
using System.Collections.Generic;
using Flummeri.UI.Screens;
using Flummeri.UI.Theme;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Flummeri.UI.App
{
    /// <summary>
    /// The world-space panel the screens are drawn on: canvas units are
    /// millimetres. It's placed once, in front of where the user is looking
    /// when tracking starts, and then stays put in the room (never head-locked).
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
        /// While a video plays the panel becomes a short strip below the picture,
        /// nearer than the picture's apparent depth (see the theme); afterwards it
        /// goes back to full size where it was.
        /// </summary>
        public void SetPlaybackLayout(bool playing)
        {
            _playing = playing;
            SetVisible(true);
            var height = playing ? _theme.PlaybackPanelHeight : _theme.PanelHeight;
            ((RectTransform)transform).sizeDelta = new Vector2(_theme.PanelWidth, height) * 1000f;
            Place(Front, playing);
        }

        /// <summary>Brings the panel in front of where the user is looking now, at eye level, whatever the layout.</summary>
        public void Summon() => Place(Gaze(), lowered: false);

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

        public bool IsPointedAtByRightHand => IsPointedAt(InteractorHandedness.Right);

        /// <summary>Whether a <paramref name="hand"/> controller's UI ray is on the visible panel now.</summary>
        private bool IsPointedAt(InteractorHandedness hand)
        {
            if (!IsVisible)
            {
                return false;
            }

            foreach (var interactor in FindObjectsByType<XRBaseInteractor>(FindObjectsSortMode.None))
            {
                if (interactor.handedness == hand &&
                    interactor is IUIInteractor ui &&
                    ui.TryGetUIModel(out var model) &&
                    model.currentRaycast.gameObject is GameObject hit &&
                    hit.transform.IsChildOf(transform))
                {
                    return true;
                }
            }

            return false;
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
        private void Place(Vector3 forward, bool lowered)
        {
            var distance = _playing ? _theme.PlaybackPanelDistance : _theme.PanelDistance;
            var ratio = distance / _theme.PanelDistance;
            var drop = (lowered ? _theme.PlaybackPanelDrop : _theme.PanelDrop) * ratio;
            transform.localScale = Vector3.one * (0.001f * ratio);
            transform.SetPositionAndRotation(
                _head.transform.position + forward * distance + Vector3.down * drop,
                Quaternion.LookRotation(forward, Vector3.up));
        }
    }
}
