using Flummeri.Core.Formats;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class FormatStoreTests
    {
        private static readonly FilmKey Film = new FilmKey("server", "user", "film");
        private static readonly MediaLibrary VrLibrary = new MediaLibrary("lib", "VR Clips", LibraryKind.HomeVideos);

        [Test]
        public void Keeps_a_format_per_film_and_a_default_per_library_till_cleared()
        {
            var memory = new MemoryStore();
            var store = new FormatStore(memory);
            store.SaveFilm(Film, VideoFormat.Flat3D(StereoLayout.OverUnder));
            store.SaveLibrary("server", "user", "lib", VideoFormat.Vr180(StereoLayout.SideBySide));

            var again = new FormatStore(memory);
            Assert.That(again.LoadFilm(Film), Is.EqualTo(VideoFormat.Flat3D(StereoLayout.OverUnder)));
            Assert.That(again.LoadFilm(Film with { ItemId = "other" }), Is.Null);
            Assert.That(again.LoadLibrary("server", "user", "lib"), Is.EqualTo(VideoFormat.Vr180(StereoLayout.SideBySide)));
            Assert.That(again.LoadLibrary("server", "someone else", "lib"), Is.Null);

            again.SaveFilm(Film, null);
            again.SaveLibrary("server", "user", "lib", null);
            Assert.That(memory.Values, Is.Empty);
        }

        [TestCase("Flat:0")]
        [TestCase("Sphere:180:Mono")]
        [TestCase("Equirectangular:12:Mono")]
        [TestCase("Equirectangular:180:Sideways")]
        public void A_kept_format_that_cant_be_read_counts_as_none(string saved)
        {
            var memory = new MemoryStore();
            memory.Set("flummeri.format.film.server.user.film", saved);

            Assert.That(new FormatStore(memory).LoadFilm(Film), Is.Null);
        }

        [Test]
        public void The_films_own_format_wins_and_the_library_default_comes_under_the_file_name()
        {
            var choice = new FormatChoice(null, VrLibrary, VideoFormat.Vr180(StereoLayout.SideBySide), "clip_360_TB.mp4", null);
            Assert.That(choice.Resolved, Is.EqualTo(new ResolvedFormat(VideoFormat.Vr360(StereoLayout.OverUnder), FormatSource.Filename)));

            choice.ForFilm = VideoFormat.Flat2D;
            Assert.That(choice.Resolved, Is.EqualTo(new ResolvedFormat(VideoFormat.Flat2D, FormatSource.UserOverride)));

            choice.ForFilm = null;
            choice.ForLibrary = null;
            Assert.That(choice.Resolved.Source, Is.EqualTo(FormatSource.Filename));
        }

        [Test]
        public void A_film_in_no_known_library_has_no_library_default()
        {
            var choice = new FormatChoice(null, null, VideoFormat.Vr180(StereoLayout.SideBySide), "clip.mp4", null);

            Assert.That(choice.ForLibrary, Is.Null);
            Assert.That(choice.Resolved, Is.EqualTo(new ResolvedFormat(VideoFormat.Flat2D, FormatSource.Default)));
        }
    }
}
