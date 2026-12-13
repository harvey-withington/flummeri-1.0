using System;
using Flummeri.Core.Playback;
using Flummeri.Core.Storage;
using Newtonsoft.Json;

namespace Flummeri.Core.Preferences
{
    /// <summary>
    /// Each user's <see cref="UserPreferences"/>, kept on the headset per server and
    /// user rather than on the server: the picture suits this headset's panel as
    /// much as the user. Anything missing or unreadable counts as the default.
    /// </summary>
    public sealed class PreferencesStore
    {
        // Before preferences were per user, auto-tune was one switch for the headset.
        internal const string LegacyAutoTuneKey = "flummeri.autoTune";
        private const string Prefix = "flummeri.prefs.";

        private readonly IKeyValueStore _store;

        public PreferencesStore(IKeyValueStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public UserPreferences Load(string serverId, string userId)
        {
            var json = _store.Get(KeyOf(serverId, userId));
            var fallback = UserPreferences.Default with { AutoTune = _store.Get(LegacyAutoTuneKey) != "0" };
            if (string.IsNullOrEmpty(json))
            {
                return fallback;
            }

            try
            {
                var dto = JsonConvert.DeserializeObject<PreferencesDto>(json!);
                if (dto == null || !Enum.IsDefined(typeof(PictureStyle), dto.Style))
                {
                    return fallback;
                }

                var custom = new PictureTaste(dto.Brightness, dto.Contrast, dto.Warmth).Clamped();
                var screen = new ScreenSettings(dto.ScreenShape, dto.ScreenSize, dto.ImmersiveSize).Clamped();
                var environment = Enum.IsDefined(typeof(CinemaEnvironment), dto.Environment)
                    ? dto.Environment
                    : UserPreferences.Default.Environment;
                return new UserPreferences(dto.Style, custom, dto.AutoTune) { Screen = screen, Environment = environment };
            }
            catch (JsonException)
            {
                return fallback;
            }
        }

        public void Save(string serverId, string userId, UserPreferences preferences)
        {
            var dto = new PreferencesDto
            {
                Style = preferences.Style,
                Brightness = preferences.Custom.Brightness,
                Contrast = preferences.Custom.Contrast,
                Warmth = preferences.Custom.Warmth,
                AutoTune = preferences.AutoTune,
                ScreenShape = preferences.Screen.Shape,
                ScreenSize = preferences.Screen.Size,
                ImmersiveSize = preferences.Screen.ImmersiveSize,
                Environment = preferences.Environment,
            };
            _store.Set(KeyOf(serverId, userId), JsonConvert.SerializeObject(dto));
        }

        private static string KeyOf(string serverId, string userId) => $"{Prefix}{serverId}.{userId}";

        private sealed class PreferencesDto
        {
            public PictureStyle Style { get; set; }

            public float Brightness { get; set; }

            public float Contrast { get; set; }

            public float Warmth { get; set; }

            public bool AutoTune { get; set; } = true;

            public ScreenShape ScreenShape { get; set; }

            public float ScreenSize { get; set; } = 1f;

            public float ImmersiveSize { get; set; } = 1f;

            public CinemaEnvironment Environment { get; set; } = UserPreferences.Default.Environment;
        }
    }
}
