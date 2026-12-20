using System;
using System.Collections.Generic;
using Flummeri.Core.Library;

namespace Flummeri.Core.Servers
{
    /// <summary>
    /// A Jellyfin server the user has connected to: Jellyfin's id for it, the
    /// name it gives itself, every address it has answered at (the last one
    /// that worked first), and the user signed in to it, if any.
    /// </summary>
    public sealed record SavedServer(string Id, string Name, IReadOnlyList<Uri> Addresses, AuthSession? Session)
    {
        /// <summary>The address to try first: the last one that worked.</summary>
        public Uri Address => Addresses[0];

        public bool IsSignedIn => Session != null;
    }
}
