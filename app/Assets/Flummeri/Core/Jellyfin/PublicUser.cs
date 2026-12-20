namespace Flummeri.Core.Jellyfin
{
    /// <summary>A user the server lists on its sign-in screen (one not hidden from it).</summary>
    public sealed record PublicUser(string Id, string Name, bool HasPassword);
}
