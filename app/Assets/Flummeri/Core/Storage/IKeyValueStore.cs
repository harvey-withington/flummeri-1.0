namespace Flummeri.Core.Storage
{
    /// <summary>
    /// Small string settings kept on the device. The Unity app implements it
    /// with PlayerPrefs (app-private storage on Android); tests use a dictionary.
    /// </summary>
    public interface IKeyValueStore
    {
        string? Get(string key);

        void Set(string key, string value);

        void Remove(string key);
    }
}
