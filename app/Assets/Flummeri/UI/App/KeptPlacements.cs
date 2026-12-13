using System.Collections.Generic;
using UnityEngine;

namespace Flummeri.UI.App
{
    /// <summary>
    /// Where the user has moved the panel to, one place for browsing and one for
    /// the player's controls, kept until the app closes or they reset it. Each is
    /// kept relative to their head and front, so it follows a recentre and comes
    /// back in the same spot when the controls are hidden and shown again.
    /// </summary>
    internal sealed class KeptPlacements
    {
        private readonly Dictionary<bool, Pose> _kept = new Dictionary<bool, Pose>();

        /// <summary>Keeps where <paramref name="panel"/> is now for this layout.</summary>
        public void Keep(bool playing, Transform panel, Vector3 head, Vector3 front)
        {
            var toFront = Quaternion.Inverse(Frame(front));
            _kept[playing] = new Pose(toFront * (panel.position - head), toFront * panel.rotation);
        }

        /// <summary>Puts <paramref name="panel"/> where it was kept for this layout; false when it never was.</summary>
        public bool TryPlace(bool playing, Transform panel, Vector3 head, Vector3 front)
        {
            if (!_kept.TryGetValue(playing, out var kept))
            {
                return false;
            }

            var frame = Frame(front);
            panel.SetPositionAndRotation(head + frame * kept.position, frame * kept.rotation);
            return true;
        }

        public void Clear() => _kept.Clear();

        private static Quaternion Frame(Vector3 front) => Quaternion.LookRotation(front, Vector3.up);
    }
}
