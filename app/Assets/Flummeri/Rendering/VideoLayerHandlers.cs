using Flummeri.Core.Playback;
using UnityEngine.XR.OpenXR.NativeTypes;

namespace Flummeri.Rendering
{
    /// <summary>XrCompositionLayerEquirect2KHR under a Flummeri type (see <see cref="SurfaceLayerHandler{TData,TNative}"/>).</summary>
    public struct VideoSphereNative
    {
        public XrCompositionLayerEquirect2KHR Layer;
    }

    /// <summary>XrCompositionLayerQuad under a Flummeri type (see <see cref="SurfaceLayerHandler{TData,TNative}"/>).</summary>
    public struct VideoScreenNative
    {
        public XrCompositionLayerQuad Layer;
    }

    /// <summary>XrCompositionLayerCylinderKHR under a Flummeri type (see <see cref="SurfaceLayerHandler{TData,TNative}"/>).</summary>
    public struct VideoCurvedScreenNative
    {
        public XrCompositionLayerCylinderKHR Layer;
    }

    internal sealed class VideoSphereHandler : SurfaceLayerHandler<VideoSphereLayerData, VideoSphereNative>
    {
        protected override unsafe VideoSphereNative Describe(VideoSphereLayerData data, ulong swapchain, uint eyeVisibility, PixelRect rect, XrPosef pose, ulong space) =>
            new VideoSphereNative
            {
                Layer = new XrCompositionLayerEquirect2KHR
                {
                    Type = (uint)XrStructureType.XR_TYPE_COMPOSITION_LAYER_EQUIRECT2_KHR,
                    Next = null,
                    LayerFlags = 0,
                    Space = space,
                    EyeVisibility = eyeVisibility,
                    SubImage = SubImage(swapchain, rect),
                    Pose = pose,
                    Radius = data.Radius,
                    CentralHorizontalAngle = data.CentralHorizontalAngle,
                    UpperVerticalAngle = data.UpperVerticalAngle,
                    LowerVerticalAngle = data.LowerVerticalAngle,
                },
            };

        protected override void Place(ref VideoSphereNative native, VideoSphereLayerData data, XrPosef pose, ulong space)
        {
            native.Layer.Pose = pose;
            native.Layer.Space = space;
            native.Layer.Radius = data.Radius;
            native.Layer.CentralHorizontalAngle = data.CentralHorizontalAngle;
            native.Layer.UpperVerticalAngle = data.UpperVerticalAngle;
            native.Layer.LowerVerticalAngle = data.LowerVerticalAngle;
        }

        protected override void Crop(ref VideoSphereNative native, XrRect2Di rect) => native.Layer.SubImage.ImageRect = rect;

        protected override unsafe void Chain(ref VideoSphereNative native, void* next) => native.Layer.Next = next;
    }

    internal sealed class VideoScreenHandler : SurfaceLayerHandler<VideoScreenLayerData, VideoScreenNative>
    {
        protected override unsafe VideoScreenNative Describe(VideoScreenLayerData data, ulong swapchain, uint eyeVisibility, PixelRect rect, XrPosef pose, ulong space) =>
            new VideoScreenNative
            {
                Layer = new XrCompositionLayerQuad
                {
                    Type = (uint)XrStructureType.XR_TYPE_COMPOSITION_LAYER_QUAD,
                    Next = null,
                    LayerFlags = 0,
                    Space = space,
                    EyeVisibility = eyeVisibility,
                    SubImage = SubImage(swapchain, rect),
                    Pose = pose,
                    Size = new XrExtent2Df { Width = data.Width, Height = data.Height },
                },
            };

        protected override void Place(ref VideoScreenNative native, VideoScreenLayerData data, XrPosef pose, ulong space)
        {
            native.Layer.Pose = pose;
            native.Layer.Space = space;
            native.Layer.Size = new XrExtent2Df { Width = data.Width, Height = data.Height };
        }

        protected override void Crop(ref VideoScreenNative native, XrRect2Di rect) => native.Layer.SubImage.ImageRect = rect;

        protected override unsafe void Chain(ref VideoScreenNative native, void* next) => native.Layer.Next = next;
    }

    internal sealed class VideoCurvedScreenHandler : SurfaceLayerHandler<VideoCurvedScreenLayerData, VideoCurvedScreenNative>
    {
        protected override unsafe VideoCurvedScreenNative Describe(VideoCurvedScreenLayerData data, ulong swapchain, uint eyeVisibility, PixelRect rect, XrPosef pose, ulong space) =>
            new VideoCurvedScreenNative
            {
                Layer = new XrCompositionLayerCylinderKHR
                {
                    Type = (uint)XrStructureType.XR_TYPE_COMPOSITION_LAYER_CYLINDER_KHR,
                    Next = null,
                    LayerFlags = 0,
                    Space = space,
                    EyeVisibility = eyeVisibility,
                    SubImage = SubImage(swapchain, rect),
                    Pose = pose,
                    Radius = data.Radius,
                    CentralAngle = data.CentralAngle,
                    AspectRatio = data.AspectRatio,
                },
            };

        protected override void Place(ref VideoCurvedScreenNative native, VideoCurvedScreenLayerData data, XrPosef pose, ulong space)
        {
            native.Layer.Pose = pose;
            native.Layer.Space = space;
            native.Layer.Radius = data.Radius;
            native.Layer.CentralAngle = data.CentralAngle;
            native.Layer.AspectRatio = data.AspectRatio;
        }

        protected override void Crop(ref VideoCurvedScreenNative native, XrRect2Di rect) => native.Layer.SubImage.ImageRect = rect;

        protected override unsafe void Chain(ref VideoCurvedScreenNative native, void* next) => native.Layer.Next = next;
    }
}
