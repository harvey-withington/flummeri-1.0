using Flummeri.Core.Storage;
using UnityEngine;

namespace Flummeri.Platform
{
    /// <summary>Core's settings store over PlayerPrefs (app-private storage on Android).</summary>
    public sealed class PlayerPrefsStore : IKeyValueStore
    {
        public string? Get(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        public void Set(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }

        public void Remove(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
