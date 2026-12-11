using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.NativeTypes;
#if UNITY_EDITOR
using UnityEditor.XR.OpenXR.Features;
#endif

namespace Flummeri.Rendering
{
    /// <summary>
    /// Creates and destroys Android Surface swapchains for video layers
    /// directly through OpenXR (XR_KHR_android_surface_swapchain). Unity's own
    /// surface path files swapchains by composition layer id, and those ids
    /// are recycled: a new layer could inherit a stale surface, so the
    /// decoder drew into a swapchain of the wrong size. Owning the swapchain
    /// makes its size and lifetime ours.
    /// </summary>
#if UNITY_EDITOR
    [OpenXRFeature(
        UiName = "FLUMMERI video surfaces",
        BuildTargetGroups = new[] { UnityEditor.BuildTargetGroup.Android },
        Company = "Good Egg Software",
        Desc = "Android Surface swapchains for FLUMMERI's video layers.",
        OpenxrExtensionStrings = "XR_KHR_android_surface_swapchain",
        Version = "0.1.0",
        FeatureId = FeatureId)]
#endif
    public sealed class SurfaceSwapchainFeature : OpenXRFeature
    {
        public const string FeatureId = "com.goodeggsoftware.flummeri.surfaceswapchain";

        private const int XrSuccess = 0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetInstanceProcAddrFn(ulong instance, IntPtr name, out IntPtr function);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private unsafe delegate int CreateSurfaceSwapchainFn(ulong session, XrSwapchainCreateInfo* info, out ulong swapchain, out IntPtr surface);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DestroySwapchainFn(ulong swapchain);

        private static SurfaceSwapchainFeature? _active;
        private ulong _instance;
        private ulong _session;
        private CreateSurfaceSwapchainFn? _create;
        private DestroySwapchainFn? _destroy;

        protected override bool OnInstanceCreate(ulong xrInstance)
        {
            _instance = xrInstance;
            _active = this;
            return true;
        }

        protected override void OnSessionCreate(ulong xrSession)
        {
            _session = xrSession;
            var getProc = Marshal.GetDelegateForFunctionPointer<GetInstanceProcAddrFn>(xrGetInstanceProcAddr);
            _create = Resolve<CreateSurfaceSwapchainFn>(getProc, "xrCreateSwapchainAndroidSurfaceKHR");
            _destroy = Resolve<DestroySwapchainFn>(getProc, "xrDestroySwapchain");
        }

        protected override void OnSessionDestroy(ulong xrSession)
        {
            _session = 0;
            _create = null;
            _destroy = null;
        }

        protected override void OnInstanceDestroy(ulong xrInstance)
        {
            _instance = 0;
            if (_active == this)
            {
                _active = null;
            }
        }

        /// <summary>
        /// Makes a surface swapchain of the given size. The surface is returned
        /// as a JNI global reference, which <see cref="Destroy"/> deletes.
        /// </summary>
        public static bool TryCreate(int width, int height, out ulong swapchain, out IntPtr surface, out string error)
        {
            swapchain = 0;
            surface = IntPtr.Zero;
            var feature = _active;
            if (feature?._create == null || feature._session == 0)
            {
                error = "The OpenXR session or the surface swapchain extension isn't available.";
                return false;
            }

            unsafe
            {
                // Format, samples, faces, array and mips are 0: the producer (the decoder) decides them.
                var info = new XrSwapchainCreateInfo
                {
                    Type = (uint)XrStructureType.XR_TYPE_SWAPCHAIN_CREATE_INFO,
                    Next = null,
                    CreateFlags = 0,
                    UsageFlags = (ulong)(XrSwapchainUsageFlags.XR_SWAPCHAIN_USAGE_SAMPLED_BIT | XrSwapchainUsageFlags.XR_SWAPCHAIN_USAGE_COLOR_ATTACHMENT_BIT),
                    Format = 0,
                    SampleCount = 0,
                    Width = (uint)width,
                    Height = (uint)height,
                    FaceCount = 0,
                    ArraySize = 0,
                    MipCount = 0,
                };
                var result = feature._create(feature._session, &info, out swapchain, out var localSurface);
                if (result != XrSuccess || localSurface == IntPtr.Zero)
                {
                    error = $"xrCreateSwapchainAndroidSurfaceKHR failed ({result}).";
                    return false;
                }

                surface = AndroidJNI.NewGlobalRef(localSurface);
            }

            error = string.Empty;
            return true;
        }

        public static void Destroy(ulong swapchain, IntPtr surface)
        {
            if (surface != IntPtr.Zero)
            {
                AndroidJNI.DeleteGlobalRef(surface);
            }

            var destroy = _active?._destroy;
            if (swapchain != 0 && destroy != null)
            {
                destroy(swapchain);
            }
        }

        private T? Resolve<T>(GetInstanceProcAddrFn getProc, string name) where T : Delegate
        {
            var namePtr = Marshal.StringToHGlobalAnsi(name);
            try
            {
                if (getProc(_instance, namePtr, out var function) != XrSuccess || function == IntPtr.Zero)
                {
                    Debug.LogError($"[FLUMMERI] OpenXR function {name} isn't available.");
                    return null;
                }

                return Marshal.GetDelegateForFunctionPointer<T>(function);
            }
            finally
            {
                Marshal.FreeHGlobal(namePtr);
            }
        }
    }
}
