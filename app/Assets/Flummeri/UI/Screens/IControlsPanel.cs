using UnityEngine;
using UnityEngine.XR;

namespace Flummeri.UI.Screens
{
    /// <summary>What the player needs from the panel its controls are drawn on.</summary>
    public interface IControlsPanel
    {
        /// <summary>The user's level front: films play centred on it.</summary>
        Vector3 Front { get; }

        bool IsVisible { get; }

        void SetVisible(bool visible);

        /// <summary>Brings the panel back where the user last moved it, or else in front of where they're looking now.</summary>
        void Summon();

        /// <summary>Whether a <paramref name="hand"/> controller's UI ray is on the visible panel now.</summary>
        bool IsPointedAtBy(XRNode hand);

        /// <summary>Whether either controller's UI ray is on the visible panel now.</summary>
        bool IsPointedAt { get; }

        /// <summary>Whether the user is holding the panel with the grip to move it.</summary>
        bool IsHeld { get; }

        /// <summary>Makes the user's current gaze their front and puts the panel there; recentres anything that follows it.</summary>
        void Recentre();
    }
}
