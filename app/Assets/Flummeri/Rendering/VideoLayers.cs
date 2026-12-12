using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.CompositionLayers;

namespace Flummeri.Rendering
{
    /// <summary>
    /// Registers Flummeri's video layer handlers with the OpenXR layer
    /// provider each time it starts, and owns the surface swapchains behind
    /// video layers: which layer has which, and destroying them once the
    /// compositor can no longer be using them.
    /// </summary>
    public static class VideoLayers
    {
        // Frames to wait after a layer stops being submitted before destroying its swapchain.
        private const int DestroyDelayFrames = 4;

        private static readonly Dictionary<int, Owned> ByLayer = new Dictionary<int, Owned>();
        private static readonly List<(Owned Swapchain, int DueFrame)> Retired = new List<(Owned, int)>();

        private readonly struct Owned
        {
            public Owned(ulong swapchain, IntPtr surface)
            {
                Swapchain = swapchain;
                Surface = surface;
            }

            public ulong Swapchain { get; }

            public IntPtr Surface { get; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            ByLayer.Clear();
            Retired.Clear();
            _canAdjustColour = null;
            OpenXRLayerProvider.Started -= Register;
            OpenXRLayerProvider.Started += Register;
            if (OpenXRLayerProvider.isStarted)
            {
                Register();
            }
        }

        private static void Register()
        {
            OpenXRLayerProvider.RegisterLayerHandler(typeof(VideoSphereLayerData), new VideoSphereHandler());
            OpenXRLayerProvider.RegisterLayerHandler(typeof(VideoScreenLayerData), new VideoScreenHandler());
            OpenXRLayerProvider.RegisterLayerHandler(typeof(VideoCurvedScreenLayerData), new VideoCurvedScreenHandler());
        }

        /// <summary>Whether the runtime can scale and bias a layer's colours (brightness, contrast, warmth).</summary>
        public static bool CanAdjustColour =>
            _canAdjustColour ??= OpenXRRuntime.IsExtensionEnabled("XR_KHR_composition_layer_color_scale_bias");

        // Fixed once the OpenXR instance exists; asked for every frame, so remembered.
        private static bool? _canAdjustColour;

        /// <summary>The android.view.Surface (JNI global reference) for a layer, or zero if it has none yet.</summary>
        public static IntPtr SurfaceFor(int layerId) => ByLayer.TryGetValue(layerId, out var owned) ? owned.Surface : IntPtr.Zero;

        internal static void Adopt(int layerId, ulong swapchain, IntPtr surface)
        {
            Retire(layerId);
            ByLayer[layerId] = new Owned(swapchain, surface);
        }

        internal static void Retire(int layerId)
        {
            if (ByLayer.TryGetValue(layerId, out var owned))
            {
                ByLayer.Remove(layerId);
                Retired.Add((owned, Time.frameCount + DestroyDelayFrames));
            }
        }

        internal static void DestroyRetired()
        {
            for (var i = Retired.Count - 1; i >= 0; i--)
            {
                if (Time.frameCount < Retired[i].DueFrame)
                {
                    continue;
                }

                var owned = Retired[i].Swapchain;
                Retired.RemoveAt(i);
                Debug.Log($"[FLUMMERI] Destroying surface swapchain {owned.Swapchain}");
                SurfaceSwapchainFeature.Destroy(owned.Swapchain, owned.Surface);
            }
        }
    }
}
