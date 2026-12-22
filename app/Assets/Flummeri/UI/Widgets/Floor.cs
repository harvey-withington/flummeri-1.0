using UnityEngine;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// Keeps what the user places above the room's floor. The floor is there to
    /// show which way is down, not where their feet are, so it sits well below
    /// the real floor (<see cref="Theme.FlummeriTheme.FloorHeight"/>): a panel can
    /// go low and still never sinks into it.
    /// </summary>
    public static class Floor
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>Lifts a world-space rect, if it needs it, so its lowest corner is <paramref name="clearance"/> above a floor at <paramref name="height"/>.</summary>
        public static void KeepAbove(RectTransform rect, float height, float clearance)
        {
            rect.GetWorldCorners(Corners);
            var lowest = Mathf.Min(Mathf.Min(Corners[0].y, Corners[1].y), Mathf.Min(Corners[2].y, Corners[3].y));
            var under = height + clearance - lowest;
            if (under > 0f)
            {
                rect.position += Vector3.up * under;
            }
        }
    }
}
