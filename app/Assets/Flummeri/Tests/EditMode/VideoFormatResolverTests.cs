using Flummeri.Core.Formats;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class VideoFormatResolverTests
    {
        private static readonly VideoFormat VrLibraryDefault = VideoFormat.Vr180(StereoLayout.SideBySide);

        [Test]
        public void Plain_file_with_no_hints_is_flat_2D()
        {
            var resolved = VideoFormatResolver.Resolve(null, null, "Film (2010).mkv", null);

            Assert.That(resolved.Format, Is.EqualTo(VideoFormat.Flat2D));
            Assert.That(resolved.Source, Is.EqualTo(FormatSource.Default));
        }

        [Test]
        public void User_override_beats_everything()
        {
            var choice = VideoFormat.Vr360(StereoLayout.OverUnder);

            var resolved = VideoFormatResolver.Resolve(choice, VrLibraryDefault, "clip_180_LR.mp4", "HalfSideBySide");

            Assert.That(resolved.Format, Is.EqualTo(choice));
            Assert.That(resolved.Source, Is.EqualTo(FormatSource.UserOverride));
        }

        [Test]
        public void Library_default_applies_to_untagged_files()
        {
            var resolved = VideoFormatResolver.Resolve(null, VrLibraryDefault, "Untagged clip.mp4", null);

            Assert.That(resolved.Format, Is.EqualTo(VrLibraryDefault));
            Assert.That(resolved.Source, Is.EqualTo(FormatSource.LibraryDefault));
        }

        [Test]
        public void Filename_refines_the_library_default()
        {
            var resolved = VideoFormatResolver.Resolve(null, VrLibraryDefault, "clip_TB.mp4", null);

            Assert.That(resolved.Format, Is.EqualTo(VideoFormat.Vr180(StereoLayout.OverUnder)));
            Assert.That(resolved.Source, Is.EqualTo(FormatSource.Filename));
        }

        [Test]
        public void Filename_can_switch_a_vr_library_item_to_fisheye()
        {
            var resolved = VideoFormatResolver.Resolve(null, VrLibraryDefault, "clip_MKX200.mp4", null);

            Assert.That(resolved.Format, Is.EqualTo(VideoFormat.Fisheye(200, StereoLayout.SideBySide)));
        }

        [Test]
        public void Server_3D_tag_makes_a_flat_3D_film()
        {
            var resolved = VideoFormatResolver.Resolve(null, null, "Film.mkv", "HalfTopAndBottom");

            Assert.That(resolved.Format, Is.EqualTo(VideoFormat.Flat3D(StereoLayout.OverUnder)));
            Assert.That(resolved.Source, Is.EqualTo(FormatSource.Server));
        }

        [Test]
        public void Library_default_outranks_the_server_tag()
        {
            var resolved = VideoFormatResolver.Resolve(null, VrLibraryDefault, "clip.mp4", "FullSideBySide");

            Assert.That(resolved.Source, Is.EqualTo(FormatSource.LibraryDefault));
        }

        [Test]
        public void Mvc_plays_flat()
        {
            var resolved = VideoFormatResolver.Resolve(null, null, "Film.mkv", "MVC");

            Assert.That(resolved.Format, Is.EqualTo(VideoFormat.Flat2D));
        }

        [Test]
        public void Flat_formats_reject_a_coverage_angle()
        {
            Assert.That(
                () => new VideoFormat(Projection.Flat, 180, StereoLayout.Mono),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }
    }
}
