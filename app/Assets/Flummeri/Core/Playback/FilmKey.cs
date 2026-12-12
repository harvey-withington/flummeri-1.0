namespace Flummeri.Core.Playback
{
    /// <summary>One film for one user on one server: what per-film settings are kept under.</summary>
    public sealed record FilmKey(string ServerId, string UserId, string ItemId);
}
