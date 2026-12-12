using System;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// The user's picture taste: where the middle of the player's dials sits, so
    /// what films start with and what tuning aims for. Brightness, contrast and
    /// warmth from -1 to 1 around the house look (<see cref="Standard"/>), on the
    /// same scales as the player's dials. Taste and the headset's panel both
    /// shape it, so it's kept on the headset, per user.
    /// </summary>
    public sealed record PictureTaste(float Brightness, float Contrast, float Warmth)
    {
        /// <summary>
        /// The house look, tried on the headset in December 2026 (The Godfather,
        /// Se7en and others): half the light and 22% less contrast than decoded.
        /// The screen floats in a dark void, where the picture as decoded looks harsh.
        /// </summary>
        public const float HouseBrightness = 0.5f;
        public const float HouseContrast = 0.78f;

        /// <summary>
        /// The house look for HDR10 tone-mapped on the GPU, tried on the headset
        /// with Monsters, Inc. (December 2026): Media3's tone mapping comes out
        /// much darker than an SDR film, so the light is doubled, with a little
        /// less contrast. (Where Harvey set the dials, twice.) A taste moves it
        /// as much as it moves the SDR look.
        /// </summary>
        public const float HdrHouseBrightness = 2f;
        public const float HdrHouseContrast = 0.95f;

        /// <summary>
        /// How much higher tuning puts an HDR film's shadows. Its frames are
        /// measured before the GPU tone-maps them, and on a dark HDR frame Harvey
        /// lifted the shadows about this much (brightness full, contrast +20%).
        /// </summary>
        public const float HdrShadowLift = 1.5f;

        /// <summary>
        /// How far tuning settles below the fit on the brightness dial: Harvey backed
        /// brightness off about 10% after most tunes in dogfooding.
        /// </summary>
        public const float TunedBrightnessEase = 0.1f;

        // At the ends of their dials, brightness halves or doubles; contrast changes by √2.
        internal const float BrightnessOctaves = 1f;
        internal const float ContrastOctaves = 0.5f;

        // Linear light of 18% grey: contrast turns around it, so mid-tones keep their level.
        internal const float MidGrey = 0.18f;

        /// <summary>The house look: what FLUMMERI was tuned to on a Quest 3 in a dark room.</summary>
        public static readonly PictureTaste Standard = new PictureTaste(0f, 0f, 0f);

        /// <summary>Gentler: less contrast, lifted shadows.</summary>
        public static readonly PictureTaste Soft = new PictureTaste(0f, -0.5f, 0f);

        /// <summary>Punchier: a little brighter, with contrast near the picture as decoded.</summary>
        public static readonly PictureTaste Punchy = new PictureTaste(0.15f, 0.6f, 0f);

        /// <summary>The share of the decoded light shown with every dial in the middle.</summary>
        public float Light(bool hdr) =>
            (hdr ? HdrHouseBrightness : HouseBrightness) * MathF.Pow(2f, Clamped().Brightness * BrightnessOctaves);

        /// <summary>The contrast multiplier around mid grey with every dial in the middle.</summary>
        public float ContrastScale(bool hdr) =>
            (hdr ? HdrHouseContrast : HouseContrast) * MathF.Pow(2f, Clamped().Contrast * ContrastOctaves);

        /// <summary>
        /// Where tuning puts a film's highlights, in linear light: white as this
        /// taste shows it. With <see cref="TunedBlack"/>, a frame with full black and
        /// white keeps the taste's look. (Pulling shadows to zero instead pushed
        /// contrast far past where Harvey sets it by hand: most films have black
        /// bars, so their black is zero.)
        /// </summary>
        public float TunedWhite => Light(false) * (ContrastScale(false) + MidGrey * (1f - ContrastScale(false)));

        /// <summary>Where tuning puts a film's shadows: black as this taste shows it, a little higher for HDR.</summary>
        public float TunedBlack(bool hdr) => Light(false) * MidGrey * (1f - ContrastScale(false)) * (hdr ? HdrShadowLift : 1f);

        /// <summary>The same taste, each dial kept between -1 and 1.</summary>
        public PictureTaste Clamped() => new PictureTaste(
            Math.Clamp(Brightness, -1f, 1f),
            Math.Clamp(Contrast, -1f, 1f),
            Math.Clamp(Warmth, -1f, 1f));
    }
}
