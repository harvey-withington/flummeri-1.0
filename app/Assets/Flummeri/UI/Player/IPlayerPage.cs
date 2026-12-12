using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// One of the option pages under the controls' toolbar (speed, audio, format,
    /// screen, picture, info). Only one shows at a time. The chosen option is the
    /// button you can't press, as library tabs are.
    /// </summary>
    internal interface IPlayerPage
    {
        RectTransform Root { get; }

        /// <summary>Shows the session's current state; called when it changes and while the page is open.</summary>
        void Refresh();
    }
}
