using System.Collections.Generic;
using System.Linq;

namespace Flummeri.Core.Library
{
    /// <summary>Which library the browser opens first: the first Movies library, else the first one.</summary>
    public static class DefaultLibrary
    {
        public static MediaLibrary? Choose(IReadOnlyList<MediaLibrary> libraries) =>
            libraries.FirstOrDefault(l => l.Kind == LibraryKind.Movies) ?? libraries.FirstOrDefault();
    }
}
