using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Flummeri.Core.Formats
{
    /// <summary>
    /// Reads 3D and VR format tokens from a filename, e.g. <c>_180_LR</c>,
    /// <c>.3D.HSBS.</c>, <c>VR180</c>, <c>MKX200</c>. Tokens are the parts
    /// between separators, compared case-insensitively, with two guards against
    /// titles: a bare <c>180</c> or <c>360</c> only counts next to another
    /// format token ("180 Days" stays flat), and the two-letter layouts
    /// <c>LR</c>, <c>TB</c> and <c>OU</c> only count in capitals or next to
    /// another format token ("Tout ou rien" stays flat).
    /// </summary>
    public static class FilenameFormatDetector
    {
        private static readonly char[] Separators = { '.', '_', '-', ' ', '[', ']', '(', ')', '{', '}', '+', ',' };

        private static readonly HashSet<string> SideBySideTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SBS", "HSBS", "FSBS", "LR", "3DH", "SIDEBYSIDE",
        };

        private static readonly HashSet<string> OverUnderTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "OU", "HOU", "FOU", "TB", "TAB", "HTAB", "FTAB", "3DV", "OVERUNDER", "TOPBOTTOM",
        };

        private static readonly HashSet<string> ShortLayoutTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "LR", "TB", "OU",
        };

        private static readonly HashSet<string> Vr180Tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VR180", "180VR", "180X180", "VR",
        };

        private static readonly HashSet<string> Vr360Tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VR360", "360VR", "360X180", "360X360",
        };

        // FISHEYE, FISHEYE190, MKX200, MKX220, VRCA220: lens angle in the token.
        private static readonly Regex FisheyeToken = new Regex(
            "^(?:FISHEYE|MKX|VRCA)(\\d{3})?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Joined forms such as 180SBS, SBS180, 360TB.
        private static readonly Regex JoinedToken = new Regex(
            "^(?:(180|360)(SBS|LR|TB|OU)|(SBS|LR|TB|OU)(180|360))$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private const int DefaultFisheyeDegrees = 180;

        /// <summary>Canon's RF 5.2mm dual fisheye lens covers about 190°.</summary>
        private const int CanonDualFisheyeDegrees = 190;

        public static FormatHint Detect(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return FormatHint.None;
            }

            Projection? projection = null;
            int? coverage = null;
            StereoLayout? stereo = null;
            int? bareAngle = null;
            StereoLayout? weakStereo = null;
            var impliesStereo = false;

            foreach (var token in fileName.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                if (ShortLayoutTokens.Contains(token) && !IsUpperCase(token))
                {
                    weakStereo = SideBySideTokens.Contains(token) ? StereoLayout.SideBySide : StereoLayout.OverUnder;
                }
                else if (SideBySideTokens.Contains(token))
                {
                    stereo = StereoLayout.SideBySide;
                }
                else if (OverUnderTokens.Contains(token))
                {
                    stereo = StereoLayout.OverUnder;
                }
                else if (Vr180Tokens.Contains(token))
                {
                    projection = Projection.Equirectangular;
                    coverage = 180;
                    impliesStereo = true;
                }
                else if (Vr360Tokens.Contains(token))
                {
                    projection = Projection.Equirectangular;
                    coverage = 360;
                }
                else if (string.Equals(token, "RF52", StringComparison.OrdinalIgnoreCase))
                {
                    projection = Projection.Fisheye;
                    coverage = CanonDualFisheyeDegrees;
                    impliesStereo = true;
                }
                else if (TryReadFisheye(token, out var fisheyeDegrees))
                {
                    projection = Projection.Fisheye;
                    coverage = fisheyeDegrees;
                }
                else if (TryReadJoined(token, out var joinedAngle, out var joinedStereo))
                {
                    projection = Projection.Equirectangular;
                    coverage = joinedAngle;
                    stereo = joinedStereo;
                }
                else if (token == "180" || token == "360")
                {
                    bareAngle = token == "180" ? 180 : 360;
                }
            }

            // Weak signals only count when a strong one backs them up.
            var sawStrongToken = projection != null || stereo != null;
            if (projection == null && bareAngle != null && (sawStrongToken || weakStereo != null))
            {
                projection = Projection.Equirectangular;
                coverage = bareAngle;
            }

            if (stereo == null && weakStereo != null && projection != null)
            {
                stereo = weakStereo;
            }

            if (stereo == null && impliesStereo)
            {
                stereo = StereoLayout.SideBySide;
            }

            return new FormatHint(projection, coverage, stereo);
        }

        private static bool IsUpperCase(string token)
        {
            foreach (var c in token)
            {
                if (char.IsLetter(c) && !char.IsUpper(c))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryReadFisheye(string token, out int degrees)
        {
            var match = FisheyeToken.Match(token);
            if (!match.Success)
            {
                degrees = 0;
                return false;
            }

            degrees = match.Groups[1].Success ? int.Parse(match.Groups[1].Value) : DefaultFisheyeDegrees;
            return degrees >= 90 && degrees <= 360;
        }

        private static bool TryReadJoined(string token, out int angle, out StereoLayout stereo)
        {
            var match = JoinedToken.Match(token);
            angle = 0;
            stereo = StereoLayout.Mono;
            if (!match.Success)
            {
                return false;
            }

            var angleText = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[4].Value;
            var layoutText = match.Groups[2].Success ? match.Groups[2].Value : match.Groups[3].Value;
            angle = angleText == "180" ? 180 : 360;
            stereo = SideBySideTokens.Contains(layoutText) ? StereoLayout.SideBySide : StereoLayout.OverUnder;
            return true;
        }
    }
}
