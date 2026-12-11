using System.Collections.Generic;
using UnityEngine.XR;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// Reads controller buttons once a frame and reports presses (the frame a
    /// button goes down). Call <see cref="Update"/> each frame before asking.
    /// The playback mapping lives in docs/UI-CONVENTIONS.md (Input).
    /// </summary>
    public sealed class ControllerButtons
    {
        private readonly Dictionary<(XRNode, string), bool> _wasDown = new Dictionary<(XRNode, string), bool>();
        private readonly HashSet<(XRNode, string)> _pressed = new HashSet<(XRNode, string)>();

        private static readonly (XRNode Hand, InputFeatureUsage<bool> Usage)[] Watched =
        {
            (XRNode.RightHand, CommonUsages.primaryButton),   // A
            (XRNode.RightHand, CommonUsages.secondaryButton), // B
            (XRNode.LeftHand, CommonUsages.primaryButton),    // X
            (XRNode.LeftHand, CommonUsages.secondaryButton),  // Y
        };

        public void Update()
        {
            _pressed.Clear();
            foreach (var (hand, usage) in Watched)
            {
                var key = (hand, usage.name);
                var down = IsDown(hand, usage);
                _wasDown.TryGetValue(key, out var was);
                if (down && !was)
                {
                    _pressed.Add(key);
                }

                _wasDown[key] = down;
            }
        }

        /// <summary>A on the right controller or X on the left.</summary>
        public bool PrimaryPressed =>
            _pressed.Contains((XRNode.RightHand, CommonUsages.primaryButton.name)) ||
            _pressed.Contains((XRNode.LeftHand, CommonUsages.primaryButton.name));

        /// <summary>B on the right controller or Y on the left.</summary>
        public bool SecondaryPressed =>
            _pressed.Contains((XRNode.RightHand, CommonUsages.secondaryButton.name)) ||
            _pressed.Contains((XRNode.LeftHand, CommonUsages.secondaryButton.name));

        public static bool IsDown(XRNode hand, InputFeatureUsage<bool> usage) =>
            InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(usage, out var down) && down;
    }
}
