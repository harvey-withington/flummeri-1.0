using System;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// The picture dials: brightness, contrast and warmth, each from -1 to 1
    /// around the user's <see cref="PictureTaste"/> (0, the middle, is what films
    /// start with). The compositor applies them for free as a per-channel scale
    /// and bias, in linear light: brightness multiplies the light, and contrast
    /// pivots around linear mid grey so it doesn't wash out the blacks. An HDR
    /// film, tone-mapped to SDR on the GPU, has its own house look (see
    /// <see cref="PictureTaste.HdrHouseBrightness"/>); its dials still read 0 in the middle.
    /// </summary>
    public sealed record PictureAdjustments(float Brightness, float Contrast, float Warmth, bool ForHdr = false)
    {
        // Below this the frames are one flat colour: there's nothing to fit.
        private const float MinimumRange = 0.002f;

        // Keeps the fit sensible when the shadows are lighter than mid grey.
        private const float MinimumLight = 0.01f;

        private const float BrightnessOctaves = PictureTaste.BrightnessOctaves;
        private const float ContrastOctaves = PictureTaste.ContrastOctaves;
        private const float MidGrey = PictureTaste.MidGrey;

        // How far full warmth moves red up and blue down.
        private const float WarmthStrength = 0.12f;

        /// <summary>Every dial in the middle of the house look.</summary>
        public static readonly PictureAdjustments Default = new PictureAdjustments(0f, 0f, 0f);

        /// <summary>The taste the dials sit around.</summary>
        public PictureTaste Taste { get; init; } = PictureTaste.Standard;

        /// <summary>Every dial in the middle of <paramref name="taste"/>, for this kind of film.</summary>
        public static PictureAdjustments DefaultFor(bool hdr, PictureTaste taste) =>
            Default with { ForHdr = hdr, Taste = taste };

        /// <summary>Every dial in the middle.</summary>
        public bool IsDefault => this == Reset();

        /// <summary>The dials back in the middle, for the same kind of film and taste.</summary>
        public PictureAdjustments Reset() => DefaultFor(ForHdr, Taste);

        /// <summary>The share of the decoded light shown (1 is the picture as decoded).</summary>
        public float Light => Taste.Light(ForHdr) * MathF.Pow(2f, Clamped().Brightness * BrightnessOctaves);

        /// <summary>The contrast multiplier around mid grey (1 is the picture as decoded).</summary>
        public float ContrastScale => Taste.ContrastScale(ForHdr) * MathF.Pow(2f, Clamped().Contrast * ContrastOctaves);

        /// <summary>
        /// The dials that put these levels' shadows and highlights where the taste
        /// shows black and white (<see cref="PictureTaste.TunedBlack"/>,
        /// <see cref="PictureTaste.TunedWhite"/>), keeping warmth, then ease
        /// brightness back a little. Where brightness runs out, the shadows win:
        /// they're what must match the room. Null only for frames of a single flat
        /// colour. Levels are measured on SDR frames; an HDR film's house look
        /// stands in for the SDR one on the GPU's darker tone-mapped picture, so it
        /// takes the same dial settings.
        /// </summary>
        public PictureAdjustments? TunedTo(PictureLevels levels)
        {
            var range = levels.White - levels.Black;
            if (range < MinimumRange)
            {
                return null;
            }

            // Shown = scale * decoded + bias, solved for the two targets, then turned
            // back into light and contrast (scale = light * contrast,
            // bias = light * mid grey * (1 - contrast)).
            var middleLight = Taste.Light(false);
            var middleContrast = Taste.ContrastScale(false);
            var black = Taste.TunedBlack(ForHdr);
            var scale = (Taste.TunedWhite - black) / range;
            var bias = black - scale * levels.Black;
            var wanted = Math.Max(MinimumLight, (bias + MidGrey * scale) / MidGrey);
            var reach = MathF.Pow(2f, BrightnessOctaves);
            var light = Math.Clamp(wanted, middleLight / reach, middleLight * reach);
            var contrast = scale / wanted;
            if (light != wanted && levels.Black < MidGrey)
            {
                // Past the end of the brightness dial the white can't be reached, so
                // contrast keeps the shadows on target for the light there is
                // (black shown = light * (contrast * black + mid grey * (1 - contrast))).
                contrast = (black / light - MidGrey) / (levels.Black - MidGrey);
            }

            return (this with
            {
                Brightness = MathF.Log(light / middleLight, 2f) / BrightnessOctaves - PictureTaste.TunedBrightnessEase,
                Contrast = MathF.Log(contrast / middleContrast, 2f) / ContrastOctaves,
            }).Clamped();
        }

        /// <summary>The same dials, each kept between -1 and 1.</summary>
        public PictureAdjustments Clamped() => this with
        {
            Brightness = Math.Clamp(Brightness, -1f, 1f),
            Contrast = Math.Clamp(Contrast, -1f, 1f),
            Warmth = Math.Clamp(Warmth, -1f, 1f),
        };

        public ColourTransform ToTransform()
        {
            var light = Light;
            var contrast = ContrastScale;
            var warmth = Math.Clamp(Taste.Clamped().Warmth + Clamped().Warmth, -1f, 1f);
            var scale = light * contrast;
            var bias = light * MidGrey * (1f - contrast);
            return new ColourTransform(
                scale * (1f + WarmthStrength * warmth),
                scale,
                scale * (1f - WarmthStrength * warmth),
                bias,
                bias,
                bias);
        }
    }
}
