using Flummeri.Core.Formats;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class StereoFrameTests
    {
        [Test]
        public void Mono_shows_the_whole_frame_to_both_eyes()
        {
            var layout = StereoFrame.For(VideoFormat.Flat2D, 1920, 1080);

            Assert.That(layout.Left, Is.EqualTo(new PixelRect(0, 0, 1920, 1080)));
            Assert.That(layout.IsStereo, Is.False);
            Assert.That(layout.DisplayAspect, Is.EqualTo(16.0 / 9).Within(0.001));
        }

        [Test]
        public void Side_by_side_gives_each_eye_its_half()
        {
            var layout = StereoFrame.For(VideoFormat.Vr180(StereoLayout.SideBySide), 8192, 4096);

            Assert.That(layout.Left, Is.EqualTo(new PixelRect(0, 0, 4096, 4096)));
            Assert.That(layout.Right, Is.EqualTo(new PixelRect(4096, 0, 4096, 4096)));
            Assert.That(layout.IsStereo, Is.True);
        }

        [Test]
        public void Over_under_puts_the_left_eye_on_top()
        {
            var layout = StereoFrame.For(VideoFormat.Vr360(StereoLayout.OverUnder), 4096, 4096);

            Assert.That(layout.Left, Is.EqualTo(new PixelRect(0, 0, 4096, 2048)));
            Assert.That(layout.Right, Is.EqualTo(new PixelRect(0, 2048, 4096, 2048)));
        }

        [TestCase(1920, 1080, 16.0 / 9, TestName = "Half SBS 16:9 stretches back to 16:9")]
        [TestCase(1920, 804, 1920.0 / 804, TestName = "Half SBS scope stretches back to 2.39:1")]
        [TestCase(3840, 1080, 16.0 / 9, TestName = "Full SBS 16:9 keeps each eye's shape")]
        [TestCase(2880, 1080, 4.0 / 3, TestName = "Full SBS 4:3 keeps each eye's shape")]
        public void Flat_side_by_side_picture_shape(int width, int height, double aspect)
        {
            var layout = StereoFrame.For(VideoFormat.Flat3D(StereoLayout.SideBySide), width, height);

            Assert.That(layout.DisplayAspect, Is.EqualTo(aspect).Within(0.001));
        }

        [TestCase(1920, 1080, 16.0 / 9, TestName = "Half OU 16:9 stretches back to 16:9")]
        [TestCase(1920, 2160, 16.0 / 9, TestName = "Full OU 16:9 keeps each eye's shape")]
        public void Flat_over_under_picture_shape(int width, int height, double aspect)
        {
            var layout = StereoFrame.For(VideoFormat.Flat3D(StereoLayout.OverUnder), width, height);

            Assert.That(layout.DisplayAspect, Is.EqualTo(aspect).Within(0.001));
        }
    }
}
