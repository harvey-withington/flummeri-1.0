using System.Collections.Generic;
using Flummeri.Rendering;
using Flummeri.UI.Screens;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.XR;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// The picture under the pointer, with either controller: the front trigger on
    /// the picture plays or pauses; the grip holds it. A held screen follows the
    /// pointer from the point it was gripped at, turning to face the viewer; a held
    /// 180°/360° picture turns with the pointer (heading and elevation separately,
    /// never rolling). Pointing at the controls leaves both to them. Movement is
    /// smoothed against controller jitter. Call <see cref="Update"/> once a frame.
    /// </summary>
    public sealed class PictureGrab
    {
        // Beyond this a sphere's picture would face nearly straight up or down.
        private const float MaxPitchDegrees = 75f;

        // Turning: smooth while nearly still, close behind a quick swing (degrees).
        private const float TurnMinCutoff = 1.2f;
        private const float TurnBeta = 0.04f;

        private readonly PlaybackSession _session;
        private readonly IControlsPanel _panel;
        private readonly Camera _head;
        private readonly RayGrab _grab = new RayGrab();
        private readonly SmoothedVector _turn = new SmoothedVector(TurnMinCutoff, TurnBeta);
        private readonly Dictionary<(XRNode, string), bool> _wasDown = new Dictionary<(XRNode, string), bool>();
        private XRNode? _holding;
        private Vector2 _startPointer;
        private Vector2 _startFacing;

        public PictureGrab(PlaybackSession session, IControlsPanel panel, Camera head)
        {
            _session = session;
            _panel = panel;
            _head = head;
        }

        /// <summary>Whether the picture is held, or was just tapped (input, for anything waiting for a quiet moment).</summary>
        public bool Update()
        {
            var surface = _session.Surface;
            var active = false;
            foreach (var hand in ControllerRays.Hands)
            {
                var grip = Pressed(hand, CommonUsages.gripButton, out var gripDown);
                var trigger = Pressed(hand, CommonUsages.triggerButton, out _);
                if (_holding == hand && !gripDown)
                {
                    _holding = null;
                }

                if (surface == null || _panel.IsPointedAtBy(hand) || !ControllerRays.TryGetRay(hand, out var ray))
                {
                    continue;
                }

                if (trigger && surface.TryHit(ray, out _))
                {
                    _session.PlayOrPause();
                    active = true;
                }

                if (grip && _holding == null && !_panel.IsHeld && surface.TryHit(ray, out var hit))
                {
                    _holding = hand;
                    _grab.Begin(ray, hit, surface.ScreenCentre);
                    _startPointer = PitchAndYaw(Quaternion.LookRotation(ray.direction));
                    _startFacing = PitchAndYaw(surface.Facing);
                    _turn.Reset(_startFacing);
                }
            }

            if (_holding is XRNode holding && surface != null && ControllerRays.TryGetRay(holding, out var pointer))
            {
                Follow(surface, pointer);
                active = true;
            }

            return active;
        }

        private void Follow(VideoSurface surface, Ray pointer)
        {
            if (!surface.Immersive)
            {
                surface.MoveScreen(_grab.Follow(pointer, Time.unscaledDeltaTime), _head.transform.position);
                return;
            }

            var now = PitchAndYaw(Quaternion.LookRotation(pointer.direction));
            var target = new Vector2(
                Mathf.Clamp(_startFacing.x + Mathf.DeltaAngle(_startPointer.x, now.x), -MaxPitchDegrees, MaxPitchDegrees),
                _startFacing.y + Mathf.DeltaAngle(_startPointer.y, now.y));
            var smoothed = _turn.Next(target, Time.unscaledDeltaTime);
            surface.Aim(_head.transform.position, Quaternion.Euler(smoothed.x, smoothed.y, 0f));
        }

        private bool Pressed(XRNode hand, InputFeatureUsage<bool> usage, out bool down)
        {
            down = ControllerButtons.IsDown(hand, usage);
            var key = (hand, usage.name);
            _wasDown.TryGetValue(key, out var was);
            _wasDown[key] = down;
            return down && !was;
        }

        // Unity's Euler order applies roll, then pitch, then heading: x and y are elevation and heading, roll dropped.
        private static Vector2 PitchAndYaw(Quaternion rotation)
        {
            var euler = rotation.eulerAngles;
            return new Vector2(Mathf.DeltaAngle(0f, euler.x), euler.y);
        }
    }
}
