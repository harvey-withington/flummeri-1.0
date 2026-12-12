using System;

namespace Flummeri.Core.Preferences
{
    /// <summary>
    /// The signed-in user's preferences while the app runs: read once, saved on
    /// every change, and announced so a film already playing can follow them.
    /// </summary>
    public sealed class UserSettings
    {
        private readonly PreferencesStore _store;
        private readonly string _serverId;
        private readonly string _userId;

        public UserSettings(PreferencesStore store, string serverId, string userId)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _serverId = serverId;
            _userId = userId;
            Value = store.Load(serverId, userId);
        }

        public UserPreferences Value { get; private set; }

        /// <summary>Raised after a change has been saved.</summary>
        public event Action? Changed;

        public void Change(Func<UserPreferences, UserPreferences> change)
        {
            var changed = change(Value);
            if (changed == Value)
            {
                return;
            }

            Value = changed;
            _store.Save(_serverId, _userId, changed);
            Changed?.Invoke();
        }
    }
}
