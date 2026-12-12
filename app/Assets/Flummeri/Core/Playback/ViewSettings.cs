using System;
using System.Collections.Generic;

namespace Flummeri.Core.Playback
{
    /// <summary>The shape of a flat film's screen.</summary>
    public enum ScreenShape
    {
        Flat,
        Curved,
    }

    /// <summary>The picture's aspect ratio: the film's own, or one the user forces (for a wrongly flagged 2D film).</summary>
    public enum AspectChoice
    {
        Auto,
        Ratio4x3,
        Ratio16x9,
        Ratio185x1,
        Ratio239x1,
    }

    /// <summary>
    /// How the user has chosen to see a film: screen size (a flat screen's
    /// width, or how much of the view a 180°/360° picture fills), shape, aspect,
    /// speed and picture adjustments. Kept per film once that's remembered.
    /// </summary>
    public sealed record ViewSettings(float Size, ScreenShape Shape, AspectChoice Aspect, float Speed, PictureAdjustments Picture)
    {
        public const float MinSize = 0.4f;
        public const float MaxSize = 2.5f;

        public static readonly ViewSettings Default =
            new ViewSettings(1f, ScreenShape.Flat, AspectChoice.Auto, 1f, PictureAdjustments.Default);

        public static readonly IReadOnlyList<float> Speeds = new[] { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f };

        /// <summary>Screen sizes offered as presets, as multiples of the default width.</summary>
        public static readonly IReadOnlyList<float> SizePresets = new[] { 0.7f, 1f, 1.6f, 2.4f };

        public ViewSettings WithSize(float size) => this with { Size = Math.Clamp(size, MinSize, MaxSize) };

        /// <summary>Width over height for <paramref name="choice"/>, or <paramref name="own"/> for Auto.</summary>
        public static double AspectOf(AspectChoice choice, double own) => choice switch
        {
            AspectChoice.Ratio4x3 => 4.0 / 3.0,
            AspectChoice.Ratio16x9 => 16.0 / 9.0,
            AspectChoice.Ratio185x1 => 1.85,
            AspectChoice.Ratio239x1 => 2.39,
            _ => own,
        };
    }

    /// <summary>A per-channel colour scale and bias: out = in × scale + bias.</summary>
    public readonly struct ColourTransform
    {
        public ColourTransform(float scaleRed, float scaleGreen, float scaleBlue, float biasRed, float biasGreen, float biasBlue)
        {
            ScaleRed = scaleRed;
            ScaleGreen = scaleGreen;
            ScaleBlue = scaleBlue;
            BiasRed = biasRed;
            BiasGreen = biasGreen;
            BiasBlue = biasBlue;
        }

        public float ScaleRed { get; }
        public float ScaleGreen { get; }
        public float ScaleBlue { get; }
        public float BiasRed { get; }
        public float BiasGreen { get; }
        public float BiasBlue { get; }
    }
}
