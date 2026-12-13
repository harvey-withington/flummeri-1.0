using Flummeri.Core.Playback;
using Flummeri.Core.Preferences;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class PreferencesTests
    {
        [Test]
        public void A_new_user_starts_with_the_house_look_and_auto_tune_on()
        {
            var preferences = new PreferencesStore(new MemoryStore()).Load("server-1", "user-1");

            Assert.That(preferences, Is.EqualTo(UserPreferences.Default));
            Assert.That(preferences.Taste, Is.EqualTo(PictureTaste.Standard));
            Assert.That(preferences.AutoTune, Is.True);
        }

        [Test]
        public void Moving_a_dial_makes_the_taste_custom_from_where_it_was()
        {
            var punchy = UserPreferences.Default with { Style = PictureStyle.Punchy };

            var moved = punchy.WithTaste(punchy.Taste with { Warmth = 0.3f });

            Assert.That(moved.Style, Is.EqualTo(PictureStyle.Custom));
            Assert.That(moved.Taste, Is.EqualTo(PictureTaste.Punchy with { Warmth = 0.3f }));
            Assert.That((moved with { Style = PictureStyle.Soft }).Taste, Is.EqualTo(PictureTaste.Soft));
        }

        [Test]
        public void Preferences_are_kept_per_user_with_the_custom_taste_behind_a_preset()
        {
            var memory = new MemoryStore();
            var preferences = new UserPreferences(PictureStyle.Soft, new PictureTaste(0.2f, -0.3f, 0.1f), AutoTune: false)
            {
                Screen = new ScreenSettings(ScreenShape.Curved, 1.6f, 0.8f),
                Environment = CinemaEnvironment.None,
            };

            new PreferencesStore(memory).Save("server-1", "user-1", preferences);
            var store = new PreferencesStore(memory);

            Assert.That(store.Load("server-1", "user-1"), Is.EqualTo(preferences));
            Assert.That(store.Load("server-1", "user-2"), Is.EqualTo(UserPreferences.Default));
        }

        [Test]
        public void A_screen_keeps_a_flat_size_and_an_immersive_size_apart()
        {
            var screen = ScreenSettings.Default.WithSize(immersive: true, 1.5f).WithSize(immersive: false, 9f);

            Assert.That(screen.SizeFor(immersive: true), Is.EqualTo(1.5f));
            Assert.That(screen.SizeFor(immersive: false), Is.EqualTo(ViewSettings.MaxSize));
        }

        [Test]
        public void Unreadable_preferences_count_as_the_default_and_the_old_auto_tune_switch_carries_over()
        {
            var memory = new MemoryStore();
            memory.Values["flummeri.prefs.server-1.user-1"] = "{not json";
            memory.Values[PreferencesStore.LegacyAutoTuneKey] = "0";

            var preferences = new PreferencesStore(memory).Load("server-1", "user-1");

            Assert.That(preferences, Is.EqualTo(UserPreferences.Default with { AutoTune = false }));
        }

        [Test]
        public void Changes_are_saved_and_announced_once()
        {
            var memory = new MemoryStore();
            var settings = new UserSettings(new PreferencesStore(memory), "server-1", "user-1");
            var announced = 0;
            settings.Changed += () => announced++;

            settings.Change(p => p with { Style = PictureStyle.Punchy });
            settings.Change(p => p with { Style = PictureStyle.Punchy });

            Assert.That(announced, Is.EqualTo(1));
            Assert.That(new PreferencesStore(memory).Load("server-1", "user-1").Style, Is.EqualTo(PictureStyle.Punchy));
        }
    }
}
