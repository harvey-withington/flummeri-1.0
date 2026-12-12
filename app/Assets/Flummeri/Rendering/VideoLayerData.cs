using System;
using Flummeri.Core.Playback;
using Unity.XR.CompositionLayers.Layers;

namespace Flummeri.Rendering
{
    /// <summary>
    /// A composition layer whose picture comes from an Android Surface the
    /// video decoder writes to, sized to the decoded frame. The eyes' parts of
    /// the frame come from <see cref="EyeLayout"/>. Set everything before the
    /// layer is enabled: the swapchain is made once, at that size.
    /// </summary>
    [Serializable]
    public abstract class VideoLayerData : LayerData
    {
        [NonSerialized]
        private EyeLayout? _eyes;

        public int FrameWidth { get; set; }

        public int FrameHeight { get; set; }

        public EyeLayout Eyes
        {
            get => _eyes ?? throw new InvalidOperationException("The video layer has no eye layout yet.");
            set => _eyes = value;
        }

        /// <summary>
        /// Shows both eyes the left eye's picture, so stereo video looks flat and
        /// infinitely far (a flat screen: on its surface). Can change at any time.
        /// </summary>
        public bool Flattened { get; set; }

        /// <summary>
        /// A colour scale and bias the compositor applies to the picture, or null for none.
        /// Needs XR_KHR_composition_layer_color_scale_bias (<see cref="VideoLayers.CanAdjustColour"/>).
        /// Can change at any time.
        /// </summary>
        public ColourTransform? Colour { get; set; }
    }

    /// <summary>180° or 360° video on the inside of a sphere around the viewer (XR_KHR_composition_layer_equirect2).</summary>
    [Serializable]
    [CompositionLayerData(
        Provider = "Flummeri",
        Name = "Video sphere",
        Description = "180° or 360° video from an Android Surface, on an equirect layer.",
        PreferOverlay = false,
        SupportTransform = true)]
    public sealed class VideoSphereLayerData : VideoLayerData
    {
        /// <summary>Horizontal coverage in radians, centred straight ahead.</summary>
        public float CentralHorizontalAngle { get; set; } = MathF.PI;

        public float UpperVerticalAngle { get; set; } = MathF.PI / 2;

        public float LowerVerticalAngle { get; set; } = -MathF.PI / 2;

        /// <summary>0 means an infinitely large sphere, the right choice for VR video.</summary>
        public float Radius { get; set; }
    }

    /// <summary>A flat video screen (XR_KHR quad layer), its size in metres.</summary>
    [Serializable]
    [CompositionLayerData(
        Provider = "Flummeri",
        Name = "Video screen",
        Description = "Flat 2D or 3D video from an Android Surface, on a quad layer.",
        PreferOverlay = false,
        SupportTransform = true)]
    public sealed class VideoScreenLayerData : VideoLayerData
    {
        public float Width { get; set; } = 3.2f;

        public float Height { get; set; } = 1.8f;
    }

    /// <summary>
    /// A curved video screen (XR_KHR cylinder layer): part of a cylinder centred
    /// on the viewer, so every point of the screen is the same distance away.
    /// </summary>
    [Serializable]
    [CompositionLayerData(
        Provider = "Flummeri",
        Name = "Curved video screen",
        Description = "Flat 2D or 3D video from an Android Surface, on a cylinder layer.",
        PreferOverlay = false,
        SupportTransform = true)]
    public sealed class VideoCurvedScreenLayerData : VideoLayerData
    {
        /// <summary>The cylinder's radius: the screen's distance from the viewer (m).</summary>
        public float Radius { get; set; } = 3.5f;

        /// <summary>How much of the circle the screen spans (radians).</summary>
        public float CentralAngle { get; set; } = 1f;

        /// <summary>Width over height of the screen.</summary>
        public float AspectRatio { get; set; } = 16f / 9f;
    }
}
