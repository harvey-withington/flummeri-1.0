using System;

namespace Flummeri.UI.Widgets
{
    /// <summary>One choice in a <see cref="MenuPopup"/>: its label, whether it's chosen now, and what picking it does.</summary>
    public sealed class MenuOption
    {
        public MenuOption(string label, Func<bool> isSelected, Action onPick)
        {
            Label = label;
            IsSelected = isSelected;
            OnPick = onPick;
        }

        public string Label { get; }

        public Func<bool> IsSelected { get; }

        public Action OnPick { get; }
    }
}
