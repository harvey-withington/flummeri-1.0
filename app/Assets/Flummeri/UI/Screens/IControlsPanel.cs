using UnityEngine;

namespace Flummeri.UI.Screens
{
    /// <summary>What the player needs from the panel its controls are drawn on.</summary>
    public interface IControlsPanel
    {
        /// <summary>The user's level front: films play centred on it.</summary>
        Vector3 Front { get; }

        bool IsVisible { get; }

        void SetVisible(bool visible);

        /// <summary>Brings the panel in front of where the user is looking now.</summary>
        void Summon();

        /// <summary>Whether the right controller's UI ray is on the visible panel now.</summary>
        bool IsPointedAtByRightHand { get; }
    }
}
