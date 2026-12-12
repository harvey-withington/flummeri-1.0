using System.Collections.Generic;

namespace Flummeri.UI.Widgets
{
    /// <summary>A headed group of options; <see cref="EmptyText"/> says why there are none.</summary>
    public sealed class MenuSection
    {
        public MenuSection(string heading, IReadOnlyList<MenuOption> options, string emptyText)
        {
            Heading = heading;
            Options = options;
            EmptyText = emptyText;
        }

        public string Heading { get; }

        public IReadOnlyList<MenuOption> Options { get; }

        public string EmptyText { get; }
    }
}
