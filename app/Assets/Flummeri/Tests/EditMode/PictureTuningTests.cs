using System;
using System.Collections.Generic;
using System.Linq;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class PictureTuningTests
    {
        private static int Grey(int level) => unchecked((int)0xFF000000) | (level << 16) | (level << 8) | level;

        private static IEnumerable<int> Frame(params (int Level, int Count)[] parts) =>
            parts.SelectMany(part => Enumerable.Repeat(Grey(part.Level), part.Count));

        private static float Shown(ColourTransform transform, float linear) => transform.ScaleGreen * linear + transform.BiasGreen;

        // The fit itself, before tuning eases brightness back.
        private static PictureAdjustments Fitted(PictureAdjustments tuned) =>
            tuned with { Brightness = tuned.Brightness + PictureTaste.TunedBrightnessEase };

        [Test]
        public void Levels_ignore_a_few_stray_pixels_at_each_end()
        {
            var levels = PictureLevels.Measure(Frame((0, 2), (20, 500), (128, 400), (230, 96), (255, 2)))!.Value;

            Assert.That(levels.Black, Is.EqualTo(MathF.Pow(20 / 255f, 2.4f)).Within(0.002));
            Assert.That(levels.White, Is.EqualTo(MathF.Pow(230 / 255f, 2.4f)).Within(0.002));
        }

        [Test]
        public void No_pixels_means_no_levels()
        {
            Assert.That(PictureLevels.Measure(Array.Empty<int>()), Is.Null);
        }

        [Test]
        public void Tuning_puts_shadows_and_highlights_at_the_house_black_and_white()
        {
            var levels = new PictureLevels(0.004f, 0.8f);

            var transform = Fitted(PictureAdjustments.Default.TunedTo(levels)!).ToTransform();

            Assert.That(Shown(transform, levels.Black), Is.EqualTo(PictureTaste.Standard.TunedBlack(false)).Within(1e-4));
            Assert.That(Shown(transform, levels.White), Is.EqualTo(PictureTaste.Standard.TunedWhite).Within(1e-4));
        }

        [Test]
        public void A_frame_with_full_black_and_white_keeps_the_house_look()
        {
            // Black bars put most films' black at zero; that alone mustn't add contrast.
            var tuned = PictureAdjustments.Default.TunedTo(new PictureLevels(0f, 1f))!;

            Assert.That(tuned.Brightness, Is.EqualTo(-PictureTaste.TunedBrightnessEase).Within(1e-4));
            Assert.That(tuned.Contrast, Is.EqualTo(0f).Within(1e-4));
        }

        [Test]
        public void An_hdr_film_stays_hdr_and_its_shadows_sit_a_little_higher()
        {
            var levels = new PictureLevels(0.004f, 0.8f);

            var hdr = PictureAdjustments.DefaultFor(true, PictureTaste.Standard).TunedTo(levels)!;
            var dials = (Fitted(hdr) with { ForHdr = false }).ToTransform();

            Assert.That(hdr.ForHdr, Is.True);
            Assert.That(Shown(dials, levels.Black), Is.EqualTo(PictureTaste.Standard.TunedBlack(true)).Within(1e-4));
            Assert.That(Shown(dials, levels.White), Is.EqualTo(PictureTaste.Standard.TunedWhite).Within(1e-4));
        }

        [Test]
        public void Past_full_brightness_contrast_keeps_the_shadows_on_target()
        {
            // A dark HDR frame from dogfooding: Harvey set brightness full and contrast +20%.
            var tuned = PictureAdjustments.DefaultFor(true, PictureTaste.Standard).TunedTo(new PictureLevels(0f, 0.21f))!;

            Assert.That(tuned.Brightness, Is.EqualTo(1f - PictureTaste.TunedBrightnessEase).Within(1e-4));
            Assert.That(tuned.Contrast, Is.EqualTo(0.2f).Within(0.02));
        }

        [Test]
        public void Tuning_keeps_warmth_and_stays_on_the_dials()
        {
            var tuned = (PictureAdjustments.Default with { Warmth = 0.4f }).TunedTo(new PictureLevels(0f, 0.06f))!;

            Assert.That(tuned.Warmth, Is.EqualTo(0.4f));
            Assert.That(tuned, Is.EqualTo(tuned.Clamped()));
        }

        [Test]
        public void A_washed_out_frame_is_tuned_from_and_only_one_flat_colour_isnt()
        {
            // Lifted shadows and dull highlights are exactly what tuning is for.
            Assert.That(PictureAdjustments.Default.TunedTo(new PictureLevels(0.1f, 0.3f)), Is.Not.Null);
            Assert.That(PictureAdjustments.Default.TunedTo(new PictureLevels(0.5f, 0.9f)), Is.Not.Null);
            Assert.That(PictureAdjustments.Default.TunedTo(new PictureLevels(0.2f, 0.2f)), Is.Null);
        }

        [Test]
        public void Frames_are_spread_through_the_middle_of_the_film()
        {
            var runtime = TimeSpan.FromMinutes(100);

            var times = TuningFrames.Pick(runtime, new Random(7));

            Assert.That(times, Has.Count.EqualTo(TuningFrames.Count));
            Assert.That(times, Is.Ordered);
            Assert.That(times, Is.All.InRange(TimeSpan.FromMinutes(20), TimeSpan.FromMinutes(80)));
            Assert.That(times[0], Is.LessThan(TimeSpan.FromMinutes(25)));
            Assert.That(times[times.Count - 1], Is.GreaterThan(TimeSpan.FromMinutes(75)));
            Assert.That(TuningFrames.Pick(TimeSpan.Zero, new Random(7)), Is.Empty);
        }

        [Test]
        public void A_films_settings_come_back_for_the_same_user_only()
        {
            var store = new FilmSettingsStore(new MemoryStore());
            var film = new FilmKey("server-1", "user-1", "item-1");
            var view = ViewSettings.Default.WithSize(1.6f) with
            {
                Shape = ScreenShape.Curved,
                Speed = 2f,
                Picture = new PictureAdjustments(-0.6f, -0.74f, 0.1f),
            };

            store.Save(film, view);

            Assert.That(store.Load(film, false, PictureTaste.Standard), Is.EqualTo(view with { Speed = 1f }));
            Assert.That(store.Load(film, true, PictureTaste.Standard)!.Picture.ForHdr, Is.True);
            Assert.That(store.Load(film, false, PictureTaste.Soft)!.Picture.Taste, Is.EqualTo(PictureTaste.Soft));
            Assert.That(store.Load(film with { UserId = "user-2" }, false, PictureTaste.Standard), Is.Null);
        }

        [Test]
        public void An_unreadable_film_entry_counts_as_none()
        {
            var memory = new MemoryStore();
            var store = new FilmSettingsStore(memory);
            var film = new FilmKey("server-1", "user-1", "item-1");
            memory.Values["flummeri.film.server-1.user-1.item-1"] = "{not json";

            Assert.That(store.Load(film, false, PictureTaste.Standard), Is.Null);
        }

        [Test]
        public void Tuning_aims_for_the_tastes_own_black_and_white()
        {
            var levels = new PictureLevels(0.004f, 0.8f);

            foreach (var taste in new[] { PictureTaste.Soft, PictureTaste.Punchy, new PictureTaste(-0.4f, 0.3f, 0.2f) })
            {
                var transform = Fitted(PictureAdjustments.DefaultFor(false, taste).TunedTo(levels)!).ToTransform();

                Assert.That(Shown(transform, levels.Black), Is.EqualTo(taste.TunedBlack(false)).Within(1e-4), taste.ToString());
                Assert.That(Shown(transform, levels.White), Is.EqualTo(taste.TunedWhite).Within(1e-4), taste.ToString());
            }

            Assert.That(PictureTaste.Punchy.TunedBlack(false), Is.LessThan(PictureTaste.Standard.TunedBlack(false)));
            Assert.That(PictureTaste.Soft.TunedBlack(false), Is.GreaterThan(PictureTaste.Standard.TunedBlack(false)));
        }
    }
}
