using System;
using Flummeri.Rendering;
using UnityEngine;
using UnityEngine.XR;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// Hold the right trigger and move the controller to drag the picture round
    /// the viewer: swinging left or right turns it about the vertical, tilting up
    /// or down raises or lowers it, and it always stays upright. A pull that starts
    /// while pointing at the controls is a click, so it's left alone.
    /// Call <see cref="Update"/> once a frame.
    /// </summary>
    public sealed class PictureDrag
    {
        // Beyond this the picture would face nearly straight up or down.
        private const float MaxPitchDegrees = 75f;

        private readonly Camera _head;
        private readonly Func<bool> _isPointingAtControls;
        private bool _held;
        private bool _dragging;
        private Vector2 _startController;
        private Vector2 _startFacing;

        public PictureDrag(Camera head, Func<bool> isPointingAtControls)
        {
            _head = head;
            _isPointingAtControls = isPointingAtControls;
        }

        public void Update(VideoSurface? surface)
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            var held = device.TryGetFeatureValue(CommonUsages.triggerButton, out var down) && down;
            var pressed = held && !_held;
            _held = held;
            if (!held || surface == null || !device.TryGetFeatureValue(CommonUsages.deviceRotation, out var tracked))
            {
                _dragging = false;
                return;
            }

            // The controller's pose is in tracking space, like the head's local pose.
            var origin = _head.transform.parent;
            var controller = PitchAndYaw(origin == null ? tracked : origin.rotation * tracked);
            if (pressed)
            {
                _dragging = !_isPointingAtControls();
                _startController = controller;
                _startFacing = PitchAndYaw(surface.Facing);
                return;
            }

            if (!_dragging)
            {
                return;
            }

            // Turn by the change in heading and in elevation separately, so a tilted wrist can't roll the picture.
            var pitch = Mathf.Clamp(
                _startFacing.x + Mathf.DeltaAngle(_startController.x, controller.x),
                -MaxPitchDegrees,
                MaxPitchDegrees);
            var yaw = _startFacing.y + Mathf.DeltaAngle(_startController.y, controller.y);
            surface.Aim(_head.transform.position, Quaternion.Euler(pitch, yaw, 0f));
        }

        // Unity's Euler order applies roll, then pitch, then heading: x and y are elevation and heading, roll dropped.
        private static Vector2 PitchAndYaw(Quaternion rotation)
        {
            var euler = rotation.eulerAngles;
            return new Vector2(Mathf.DeltaAngle(0f, euler.x), euler.y);
        }
    }
}
