using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class ViewSettingsTests
    {
        private const float MidGrey = 0.18f;

        [Test]
        public void Films_start_with_the_dials_in_the_middle_at_the_house_look()
        {
            Assert.That(ViewSettings.Default.Picture, Is.EqualTo(PictureAdjustments.Default));
            var transform = PictureAdjustments.Default.ToTransform();

            var scale = PictureTaste.HouseBrightness * PictureTaste.HouseContrast;
            Assert.That(new[] { transform.ScaleRed, transform.ScaleGreen, transform.ScaleBlue }, Is.All.EqualTo(scale).Within(1e-6));
        }

        [Test]
        public void Hdr_films_start_with_their_own_house_look_and_reset_to_it()
        {
            var hdr = PictureAdjustments.DefaultFor(true, PictureTaste.Standard);

            Assert.That(hdr.IsDefault, Is.True);
            Assert.That(hdr.Light, Is.EqualTo(PictureTaste.HdrHouseBrightness).Within(1e-6));
            Assert.That(hdr.ContrastScale, Is.EqualTo(PictureTaste.HdrHouseContrast).Within(1e-6));
            Assert.That(hdr.Light, Is.GreaterThan(PictureAdjustments.Default.Light));

            var nudged = hdr with { Contrast = -0.5f };
            Assert.That(nudged.IsDefault, Is.False);
            Assert.That(nudged.Reset(), Is.EqualTo(hdr));
            Assert.That(nudged.Clamped().ForHdr, Is.True);
        }

        [Test]
        public void Brightness_dial_halves_or_doubles_the_light_at_its_ends()
        {
            Assert.That(new PictureAdjustments(-1f, 0f, 0f).Light, Is.EqualTo(PictureTaste.HouseBrightness / 2f).Within(1e-6));
            Assert.That(new PictureAdjustments(1f, 0f, 0f).Light, Is.EqualTo(PictureTaste.HouseBrightness * 2f).Within(1e-6));
        }

        [Test]
        public void Contrast_pivots_around_linear_mid_grey()
        {
            var adjustments = new PictureAdjustments(0f, 1f, 0f);
            var transform = adjustments.ToTransform();

            Assert.That(MidGrey * transform.ScaleGreen + transform.BiasGreen, Is.EqualTo(MidGrey * adjustments.Light).Within(1e-6));
            Assert.That(adjustments.ContrastScale, Is.GreaterThan(PictureTaste.HouseContrast));
        }

        [Test]
        public void Warmth_raises_red_and_lowers_blue()
        {
            var transform = new PictureAdjustments(0f, 0f, 1f).ToTransform();

            Assert.That(transform.ScaleRed, Is.GreaterThan(transform.ScaleGreen));
            Assert.That(transform.ScaleBlue, Is.LessThan(transform.ScaleGreen));
        }

        [Test]
        public void Dials_are_kept_in_range()
        {
            Assert.That(new PictureAdjustments(5f, -9f, 4f).Clamped(), Is.EqualTo(new PictureAdjustments(1f, -1f, 1f)));
        }

        [Test]
        public void Size_is_kept_in_range()
        {
            Assert.That(ViewSettings.Default.WithSize(100f).Size, Is.EqualTo(ViewSettings.MaxSize));
            Assert.That(ViewSettings.Default.WithSize(0f).Size, Is.EqualTo(ViewSettings.MinSize));
        }

        [TestCase(AspectChoice.Auto, 1.5)]
        [TestCase(AspectChoice.Ratio4x3, 4.0 / 3.0)]
        [TestCase(AspectChoice.Ratio239x1, 2.39)]
        public void Aspect_is_the_films_own_unless_forced(AspectChoice choice, double expected)
        {
            Assert.That(ViewSettings.AspectOf(choice, 1.5), Is.EqualTo(expected).Within(1e-9));
        }
    }
}
