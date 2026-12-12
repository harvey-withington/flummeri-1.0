using System;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// The user's screen, the same for every film: a flat film's screen shape and
    /// size, and how much of the view a 180°/360° picture fills (a different
    /// kind of size, so kept apart). Part of the environment, not of the film.
    /// </summary>
    public sealed record ScreenSettings(ScreenShape Shape, float Size, float ImmersiveSize)
    {
        public static readonly ScreenSettings Default = new ScreenSettings(ScreenShape.Flat, 1f, 1f);

        /// <summary>The size for a flat or an immersive picture.</summary>
        public float SizeFor(bool immersive) => immersive ? ImmersiveSize : Size;

        /// <summary>The same screen with <paramref name="size"/> for a flat or an immersive picture.</summary>
        public ScreenSettings WithSize(bool immersive, float size)
        {
            var clamped = Math.Clamp(size, ViewSettings.MinSize, ViewSettings.MaxSize);
            return immersive ? this with { ImmersiveSize = clamped } : this with { Size = clamped };
        }

        /// <summary>Sizes kept in range, and a shape that exists.</summary>
        public ScreenSettings Clamped() => new ScreenSettings(
            Enum.IsDefined(typeof(ScreenShape), Shape) ? Shape : ScreenShape.Flat,
            Math.Clamp(Size, ViewSettings.MinSize, ViewSettings.MaxSize),
            Math.Clamp(ImmersiveSize, ViewSettings.MinSize, ViewSettings.MaxSize));
    }
}
