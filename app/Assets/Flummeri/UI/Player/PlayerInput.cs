using System;
using System.Collections.Generic;
using Flummeri.UI.Screens;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// The controller while a film plays (docs/UI-CONVENTIONS.md, Input): A or X
    /// shows or hides the controls, either thumbstick seeks (left/right) and
    /// sizes the picture (up/down), the trigger on the picture plays or pauses
    /// and the grip moves it (<see cref="PictureGrab"/>). The controls
    /// hide by themselves after a while without input. Snap turn is paused, so
    /// the thumbsticks are free. B or Y belongs to the app (film and library).
    /// </summary>
    public sealed class PlayerInput : IDisposable
    {
        public static readonly TimeSpan SkipBack = TimeSpan.FromSeconds(-10);
        public static readonly TimeSpan SkipForward = TimeSpan.FromSeconds(30);

        private const float StickPress = 0.7f;
        private const float StickRelease = 0.4f;
        private const float StickDeadZone = 0.2f;
        private const float RepeatDelay = 0.5f;
        private const float RepeatInterval = 0.3f;
        // Size multiplies by e^(rate × seconds) at full tilt: about ×2 a second.
        private const float SizeRate = 0.7f;

        private readonly PlaybackSession _session;
        private readonly IControlsPanel _panel;
        private readonly float _hideDelay;
        private readonly ControllerButtons _buttons = new ControllerButtons();
        private readonly PictureGrab _grab;
        private readonly List<LocomotionProvider> _paused = new List<LocomotionProvider>();
        private int _seekDirection;
        private float _nextRepeat;
        private float _idle;

        public PlayerInput(PlaybackSession session, IControlsPanel panel, Camera head, float hideDelay)
        {
            _session = session;
            _panel = panel;
            _hideDelay = hideDelay;
            _grab = new PictureGrab(session, panel, head);
        }

        /// <summary>Takes the thumbsticks from locomotion (true) or gives them back (false).</summary>
        public void SetActive(bool active)
        {
            if (active)
            {
                foreach (var provider in UnityEngine.Object.FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Exclude))
                {
                    if (provider.enabled)
                    {
                        provider.enabled = false;
                        _paused.Add(provider);
                    }
                }

                return;
            }

            foreach (var provider in _paused)
            {
                if (provider != null)
                {
                    provider.enabled = true;
                }
            }

            _paused.Clear();
        }

        /// <summary>Shows the controls in front of the user's gaze, or hides them.</summary>
        public void ShowControls(bool shown)
        {
            if (shown && !_panel.IsVisible)
            {
                _panel.Summon();
            }

            _panel.SetVisible(shown);
            _session.SetControlsShown(shown);
            _idle = 0f;
        }

        /// <param name="busy">Whether the user is in the middle of something on the controls (holding the seek bar).</param>
        public void Update(bool busy)
        {
            _buttons.Update();
            var active = busy;
            if (_buttons.PrimaryPressed)
            {
                ShowControls(!_panel.IsVisible);
                active = true;
            }

            active |= _grab.Update() || _panel.IsHeld;
            active |= Thumbsticks();
            AutoHide(active);
        }

        private bool Thumbsticks()
        {
            var stick = Stick(XRNode.RightHand) + Stick(XRNode.LeftHand);
            var direction = stick.x > StickPress ? 1 : stick.x < -StickPress ? -1 : 0;
            var now = Time.unscaledTime;
            if (direction != 0 && direction != _seekDirection)
            {
                Seek(direction);
                _nextRepeat = now + RepeatDelay;
            }
            else if (direction != 0 && now >= _nextRepeat)
            {
                Seek(direction);
                _nextRepeat = now + RepeatInterval;
            }

            if (direction != 0 || Mathf.Abs(stick.x) < StickRelease)
            {
                _seekDirection = direction;
            }

            var sizing = Mathf.Abs(stick.y) > StickDeadZone && Mathf.Abs(stick.y) > Mathf.Abs(stick.x);
            if (sizing)
            {
                var view = _session.View;
                _session.SetView(view.WithSize(view.Size * Mathf.Exp(stick.y * SizeRate * Time.unscaledDeltaTime)));
            }

            return direction != 0 || sizing;
        }

        private void Seek(int direction) => _session.Skip(direction > 0 ? SkipForward : SkipBack);

        // Pointing at the controls, or any input, keeps them up; they only hide while the film plays.
        private void AutoHide(bool active)
        {
            if (!_panel.IsVisible || active || _panel.IsPointedAt || !_session.Snapshot.IsPlaying)
            {
                _idle = 0f;
                return;
            }

            _idle += Time.unscaledDeltaTime;
            if (_idle >= _hideDelay)
            {
                ShowControls(false);
            }
        }

        private static Vector2 Stick(XRNode hand) =>
            InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.primary2DAxis, out var value) ? value : Vector2.zero;

        public void Dispose() => SetActive(false);
    }
}
