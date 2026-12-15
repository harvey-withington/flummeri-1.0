namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// Something in a cinema set that changes while the film is watched with
    /// the controls away (lights dimming, glass tinting). Put the component
    /// anywhere under the set's <see cref="CinemaSet"/>; it is found when the set loads.
    /// </summary>
    public interface IWatchingResponder
    {
        void SetWatching(bool watching);
    }
}
