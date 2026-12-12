using System;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// How a film's picture is shown, in three layers applied in turn: its
    /// <see cref="Tuning"/>, which evens it out to the reference film in the house
    /// look; the user's <see cref="Taste"/>, which then does the same to every
    /// film; and the player's dials (brightness, contrast and warmth, each from -1
    /// to 1, 0 in the middle), the user's own touch for this film. The compositor
    /// applies the result for free as a per-channel scale and bias, in linear
    /// light: brightness multiplies the light, and contrast pivots around mid grey
    /// as the house look shows it, so it doesn't wash out the blacks. An HDR film, tone-mapped
    /// to SDR on the GPU, has its own house look (see
    /// <see cref="PictureTaste.HdrHouseBrightness"/>).
    /// </summary>
    public sealed record PictureAdjustments(float Brightness, float Contrast, float Warmth, bool ForHdr = false)
    {
        /// <summary>
        /// How much higher tuning puts an HDR film's shadows than an SDR film's. Its
        /// frames are measured before the GPU tone-maps them, and on a dark HDR frame
        /// Harvey lifted the shadows about this much (brightness full, contrast +20%).
        /// </summary>
        public const float HdrShadowLift = 1.5f;

        // Below this the frames are one flat colour: there's nothing to fit.
        private const float MinimumRange = 0.002f;

        // Keeps the fit sensible when the shadows are lighter than mid grey.
        private const float MinimumLight = 0.01f;

        private const float BrightnessOctaves = PictureTaste.BrightnessOctaves;
        private const float ContrastOctaves = PictureTaste.ContrastOctaves;
        private const float MidGrey = PictureTaste.MidGrey;

        // How far full warmth moves red up and blue down.
        private const float WarmthStrength = 0.12f;

        /// <summary>The house look, untuned, with the dials in the middle.</summary>
        public static readonly PictureAdjustments Default = new PictureAdjustments(0f, 0f, 0f);

        /// <summary>
        /// The reference film tuning evens films out to, in linear light: full black
        /// and white as the house look shows an SDR film. Its black is the level
        /// that looks black against the dark room on the headset. (Pulling shadows
        /// to zero instead pushed contrast far past where Harvey sets it by hand:
        /// most films have black bars, so their black is zero.)
        /// </summary>
        public static float ReferenceWhite => PictureTaste.Standard.White;

        /// <inheritdoc cref="ReferenceWhite"/>
        public static float ReferenceBlack(bool hdr) => PictureTaste.Standard.Black * (hdr ? HdrShadowLift : 1f);

        /// <summary>The user's taste, applied on top of the tuning.</summary>
        public PictureTaste Taste { get; init; } = PictureTaste.Standard;

        /// <summary>What this film needs to look like the reference; none until tuned.</summary>
        public PictureTuning Tuning { get; init; } = PictureTuning.None;

        /// <summary>An untuned film of this kind in <paramref name="taste"/>, dials in the middle.</summary>
        public static PictureAdjustments DefaultFor(bool hdr, PictureTaste taste) =>
            Default with { ForHdr = hdr, Taste = taste };

        /// <summary>Every dial in the middle (the tuning aside).</summary>
        public bool IsDefault => this == Reset();

        /// <summary>The dials back in the middle, keeping the film's tuning and the taste.</summary>
        public PictureAdjustments Reset() => this with { Brightness = 0f, Contrast = 0f, Warmth = 0f };

        /// <summary>The share of the decoded light shown at mid grey (1 is the picture as decoded).</summary>
        public float Light
        {
            get
            {
                var (scale, bias) = ScaleAndBias();
                return (scale * MidGrey + bias) / MidGrey;
            }
        }

        /// <summary>The contrast multiplier around decoded mid grey (1 is the picture as decoded).</summary>
        public float ContrastScale => ScaleAndBias().Scale / Light;

        /// <summary>
        /// This film tuned from these levels: the tuning that shows them like the
        /// reference film in the house look, shadows at <see cref="ReferenceBlack"/>
        /// and highlights at <see cref="ReferenceWhite"/>, as near as the tuning
        /// reaches. Where brightness runs out, the shadows win: they're what must
        /// look black. Taste plays no part, and the brightness and contrast dials go
        /// back to the middle (warmth stays). Null only for frames of a single flat
        /// colour. Levels are measured on SDR frames; an HDR film's house look
        /// stands in for the SDR one on the GPU's darker tone-mapped picture.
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
            // bias = light * mid grey * (1 - contrast)), relative to the house look.
            var houseLight = PictureTaste.Standard.Light(false);
            var houseContrast = PictureTaste.Standard.ContrastScale(false);
            var black = ReferenceBlack(ForHdr);
            var scale = (ReferenceWhite - black) / range;
            var bias = black - scale * levels.Black;
            var wanted = Math.Max(MinimumLight, (bias + MidGrey * scale) / MidGrey);
            var reach = MathF.Pow(2f, BrightnessOctaves);
            var light = Math.Clamp(wanted, houseLight / reach, houseLight * reach);
            var contrast = scale / wanted;
            if (light != wanted && levels.Black < MidGrey)
            {
                // Past the end of the brightness range the white can't be reached, so
                // contrast keeps the shadows on target for the light there is
                // (black shown = light * (contrast * black + mid grey * (1 - contrast))).
                contrast = (black / light - MidGrey) / (levels.Black - MidGrey);
            }

            var tuning = new PictureTuning(
                MathF.Log(light / houseLight, 2f) / BrightnessOctaves,
                MathF.Log(contrast / houseContrast, 2f) / ContrastOctaves);
            return this with { Tuning = tuning.Clamped(), Brightness = 0f, Contrast = 0f };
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
            var (scale, bias) = ScaleAndBias();
            var warmth = Math.Clamp(Taste.Clamped().Warmth + Clamped().Warmth, -1f, 1f);
            return new ColourTransform(
                scale * (1f + WarmthStrength * warmth),
                scale,
                scale * (1f - WarmthStrength * warmth),
                bias,
                bias,
                bias);
        }

        // Shown = scale * decoded + bias: the tuned house look, then the taste and
        // the dials, each turning about the house look's mid grey, so a taste does
        // the same to every tuned film (and to an untuned one, exactly what the
        // dials always did).
        private (float Scale, float Bias) ScaleAndBias()
        {
            var tuning = Tuning.Clamped();
            var houseLight = ForHdr ? PictureTaste.HdrHouseBrightness : PictureTaste.HouseBrightness;
            var houseContrast = ForHdr ? PictureTaste.HdrHouseContrast : PictureTaste.HouseContrast;
            var light = houseLight * MathF.Pow(2f, tuning.Brightness * BrightnessOctaves);
            var contrast = houseContrast * MathF.Pow(2f, tuning.Contrast * ContrastOctaves);
            var shown = (Scale: light * contrast, Bias: light * MidGrey * (1f - contrast));

            var pivot = houseLight * MidGrey;
            var taste = Taste.Clamped();
            var dials = Clamped();
            shown = Turn(shown, taste.Brightness, taste.Contrast, pivot);
            return Turn(shown, dials.Brightness, dials.Contrast, pivot);
        }

        // Brightness multiplies the light; contrast stretches it about the pivot.
        private static (float Scale, float Bias) Turn((float Scale, float Bias) shown, float brightness, float contrast, float pivot)
        {
            var light = MathF.Pow(2f, brightness * BrightnessOctaves);
            var stretch = MathF.Pow(2f, contrast * ContrastOctaves);
            return (light * stretch * shown.Scale, light * (stretch * shown.Bias + pivot * (1f - stretch)));
        }
    }
}
