using System;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>
    /// Jellyfin writes the same id two ways (with dashes in user settings,
    /// without in item lists), in either case.
    /// </summary>
    public static class JellyfinIds
    {
        public static bool Same(string a, string b) =>
            string.Equals(a.Replace("-", string.Empty), b.Replace("-", string.Empty), StringComparison.OrdinalIgnoreCase);
    }
}
