using Flummeri.Core.Formats;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    /// <summary>
    /// Synthetic names built from the tokens found on the home server's
    /// libraries in December 2026 (VR, LR, 180, VR180, 3DH, 180x180, MKX200,
    /// OU, FISHEYE190), plus the usual 3D release tags. No real titles.
    /// </summary>
    public sealed class FilenameFormatDetectorTests
    {
        [TestCase("Beach_Day_180_LR.mp4", Projection.Equirectangular, 180, StereoLayout.SideBySide)]
        [TestCase("beach_day_180_lr.mp4", Projection.Equirectangular, 180, StereoLayout.SideBySide)]
        [TestCase("Concert_360_TB.mp4", Projection.Equirectangular, 360, StereoLayout.OverUnder)]
        [TestCase("Trip VR180.mp4", Projection.Equirectangular, 180, StereoLayout.SideBySide)]
        [TestCase("clip_VR.mp4", Projection.Equirectangular, 180, StereoLayout.SideBySide)]
        [TestCase("Scene_3dh_180x180.mp4", Projection.Equirectangular, 180, StereoLayout.SideBySide)]
        [TestCase("Walk-360VR.mkv", Projection.Equirectangular, 360, null)]
        [TestCase("Tour_SBS180.mp4", Projection.Equirectangular, 180, StereoLayout.SideBySide)]
        [TestCase("clip_MKX200.mp4", Projection.Fisheye, 200, null)]
        [TestCase("clip-fisheye190.mkv", Projection.Fisheye, 190, null)]
        [TestCase("clip_RF52.mp4", Projection.Fisheye, 190, StereoLayout.SideBySide)]
        public void Detects_immersive_formats(string fileName, Projection projection, int coverage, StereoLayout? stereo)
        {
            var hint = FilenameFormatDetector.Detect(fileName);

            Assert.That(hint.Projection, Is.EqualTo(projection));
            Assert.That(hint.CoverageDegrees, Is.EqualTo(coverage));
            Assert.That(hint.Stereo, Is.EqualTo(stereo));
        }

        [TestCase("Film (2010).3D.HSBS.1080p.mkv", StereoLayout.SideBySide)]
        [TestCase("Film.2012.3D.HOU.mkv", StereoLayout.OverUnder)]
        [TestCase("Film.2012.3D.Half-OU.mkv", StereoLayout.OverUnder)]
        [TestCase("Film_LR.mkv", StereoLayout.SideBySide)]
        [TestCase("Film.OU.mkv", StereoLayout.OverUnder)]
        public void Detects_stereo_layout_without_a_projection(string fileName, StereoLayout stereo)
        {
            var hint = FilenameFormatDetector.Detect(fileName);

            Assert.That(hint.Projection, Is.Null);
            Assert.That(hint.Stereo, Is.EqualTo(stereo));
        }

        [TestCase("180 Days.mkv")]
        [TestCase("Apollo 13 (1995).mkv")]
        [TestCase("Tout ou rien.mkv")]
        [TestCase("Lr and the tb.mp4")]
        [TestCase("Film.3D.mkv")]
        [TestCase("Home movie 2019-07-14.mp4")]
        [TestCase("")]
        public void Leaves_ordinary_titles_alone(string fileName)
        {
            Assert.That(FilenameFormatDetector.Detect(fileName).IsEmpty, Is.True);
        }
    }
}
