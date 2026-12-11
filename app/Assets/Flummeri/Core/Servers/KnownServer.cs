using System;

namespace Flummeri.Core.Servers
{
    /// <summary>A Jellyfin server offered on the server list, with the name to show for it.</summary>
    public sealed record KnownServer(string Name, Uri Url);
}
