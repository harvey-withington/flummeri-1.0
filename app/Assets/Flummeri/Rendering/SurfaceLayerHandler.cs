using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Flummeri.Core.Playback;
using Unity.XR.CompositionLayers.Services;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.CompositionLayers;
using UnityEngine.XR.OpenXR.NativeTypes;

namespace Flummeri.Rendering
{
    /// <summary>
    /// Shared work for video layers fed by an Android Surface: one external
    /// surface swapchain the size of the decoded frame, and one native layer
    /// per eye cut from it (one for both eyes when the video is mono). Unity's
    /// own handlers can't do this: their surface swapchains are mono-only and
    /// equirect has no surface path at all.
    /// </summary>
    /// <typeparam name="TData">The layer data type this handler serves.</typeparam>
    /// <typeparam name="TNative">
    /// The native struct, wrapped in a Flummeri struct of the same layout: the
    /// base class keeps one static instance per struct type, so reusing Unity's
    /// struct type would take over Unity's own handler's callbacks.
    /// </typeparam>
    public abstract class SurfaceLayerHandler<TData, TNative> : OpenXRCustomLayerHandler<TNative>
        where TData : VideoLayerData
        where TNative : struct
    {
        private readonly Dictionary<int, TNative> _rightEyes = new Dictionary<int, TNative>();
        private readonly Dictionary<int, int> _orders = new Dictionary<int, int>();
        private readonly Dictionary<int, IntPtr> _colours = new Dictionary<int, IntPtr>();

        /// <summary>Builds one eye's native layer (or the only one, for mono).</summary>
        protected abstract TNative Describe(TData data, ulong swapchain, uint eyeVisibility, PixelRect rect, XrPosef pose, ulong space);

        /// <summary>Moves a native layer to where its CompositionLayer now is.</summary>
        protected abstract void Place(ref TNative native, TData data, XrPosef pose, ulong space);

        /// <summary>Changes which part of the frame a native layer shows.</summary>
        protected abstract void Crop(ref TNative native, XrRect2Di rect);

        /// <summary>Sets the native layer's next-structure pointer (the colour scale and bias, or null).</summary>
        protected abstract unsafe void Chain(ref TNative native, void* next);

        // Unity's swapchain path isn't used (see SurfaceSwapchainFeature); CreateSwapchainAsync makes our own.
        protected override bool CreateSwapchain(CompositionLayerManager.LayerInfo layerInfo, out SwapchainCreateInfo swapchainCreateInfo)
        {
            swapchainCreateInfo = default;
            return false;
        }

        protected override void CreateSwapchainAsync(CompositionLayerManager.LayerInfo layerInfo)
        {
            if (!(layerInfo.Layer.LayerData is TData data) || data.FrameWidth <= 0 || data.FrameHeight <= 0)
            {
                return;
            }

            if (!SurfaceSwapchainFeature.TryCreate(data.FrameWidth, data.FrameHeight, out var swapchain, out var surface, out var error))
            {
                Debug.LogError("[FLUMMERI] " + error);
                return;
            }

            Debug.Log($"[FLUMMERI] Surface swapchain {swapchain} ({data.FrameWidth}x{data.FrameHeight}) for layer {layerInfo.Id}");
            _orders[layerInfo.Id] = layerInfo.Layer.Order;
            VideoLayers.Adopt(layerInfo.Id, swapchain, surface);
            OnCreatedSwapchain(layerInfo, new SwapchainCreatedOutput { handle = swapchain });
        }

        protected override bool CreateNativeLayer(CompositionLayerManager.LayerInfo layerInfo, SwapchainCreatedOutput swapchainOutput, out TNative nativeLayer)
        {
            if (!(layerInfo.Layer.LayerData is TData data))
            {
                nativeLayer = default;
                return false;
            }

            var pose = PoseOf(layerInfo.Layer.transform);
            var space = OpenXRLayerUtility.GetCurrentAppSpace();
            var eyes = data.Eyes;
            if (eyes.IsStereo)
            {
                nativeLayer = Describe(data, swapchainOutput.handle, XrEyeVisibility.Left, eyes.Left, pose, space);
                _rightEyes[layerInfo.Id] = Describe(data, swapchainOutput.handle, XrEyeVisibility.Right, eyes.Right, pose, space);
            }
            else
            {
                nativeLayer = Describe(data, swapchainOutput.handle, XrEyeVisibility.Both, eyes.Left, pose, space);
                _rightEyes.Remove(layerInfo.Id);
            }

            return true;
        }

        protected override bool ModifyNativeLayer(CompositionLayerManager.LayerInfo layerInfo, ref TNative nativeLayer) =>
            Follow(layerInfo, ref nativeLayer);

        // Surface layers have no texture to copy, so skip the base class's render-texture requests.
        protected override bool ActiveNativeLayer(CompositionLayerManager.LayerInfo layerInfo, ref TNative nativeLayer) =>
            Follow(layerInfo, ref nativeLayer);

        public override void SetActiveLayer(CompositionLayerManager.LayerInfo layerInfo)
        {
            base.SetActiveLayer(layerInfo);
            if (_rightEyes.TryGetValue(layerInfo.Id, out var right))
            {
                AppendActiveNativeLayer(right, layerInfo.Layer.Order);
            }
        }

        public override void RemoveLayer(int removedLayerId)
        {
            // The provider tells every handler about every removed layer; only act on ours.
            if (_orders.TryGetValue(removedLayerId, out var order))
            {
                _orders.Remove(removedLayerId);
                _rightEyes.Remove(removedLayerId);
                FreeColour(removedLayerId);
                OpenXRLayerUtility.RemoveActiveLayer(order);
                VideoLayers.Retire(removedLayerId);
            }

            base.RemoveLayer(removedLayerId);
        }

        public override void OnUpdate()
        {
            VideoLayers.DestroyRetired();
            base.OnUpdate();
        }

        private unsafe bool Follow(CompositionLayerManager.LayerInfo layerInfo, ref TNative nativeLayer)
        {
            if (!(layerInfo.Layer.LayerData is TData data))
            {
                return false;
            }

            var pose = PoseOf(layerInfo.Layer.transform);
            var space = OpenXRLayerUtility.GetCurrentAppSpace();
            var next = ColourChain(layerInfo.Id, data.Colour);
            Place(ref nativeLayer, data, pose, space);
            Chain(ref nativeLayer, next);
            if (_rightEyes.TryGetValue(layerInfo.Id, out var right))
            {
                Place(ref right, data, pose, space);
                Crop(ref right, RectOf(data.Flattened ? data.Eyes.Left : data.Eyes.Right));
                Chain(ref right, next);
                _rightEyes[layerInfo.Id] = right;
            }

            return true;
        }

        // The colour struct lives in unmanaged memory, one per layer, read by the runtime at frame end.
        private unsafe void* ColourChain(int layerId, ColourTransform? colour)
        {
            if (!(colour is ColourTransform transform) || !VideoLayers.CanAdjustColour)
            {
                return null;
            }

            if (!_colours.TryGetValue(layerId, out var buffer))
            {
                buffer = Marshal.AllocHGlobal(sizeof(XrColorScaleBias));
                _colours[layerId] = buffer;
            }

            var native = (XrColorScaleBias*)buffer;
            *native = new XrColorScaleBias
            {
                Type = XrColorScaleBias.TypeId,
                Next = null,
                Scale = new Vector4(transform.ScaleRed, transform.ScaleGreen, transform.ScaleBlue, 1f),
                Bias = new Vector4(transform.BiasRed, transform.BiasGreen, transform.BiasBlue, 0f),
            };
            return native;
        }

        private void FreeColour(int layerId)
        {
            if (_colours.TryGetValue(layerId, out var buffer))
            {
                _colours.Remove(layerId);
                Marshal.FreeHGlobal(buffer);
            }
        }
        private static XrPosef PoseOf(Transform transform)
        {
            var pose = OpenXRUtility.ComputePoseToWorldSpace(transform, CompositionLayerManager.mainCameraCache);
            return new XrPosef(pose.position, pose.rotation);
        }

        protected static XrSwapchainSubImage SubImage(ulong swapchain, PixelRect rect) => new XrSwapchainSubImage
        {
            Swapchain = swapchain,
            ImageRect = RectOf(rect),
            ImageArrayIndex = 0,
        };

        private static XrRect2Di RectOf(PixelRect rect) => new XrRect2Di
        {
            Offset = new XrOffset2Di { X = rect.X, Y = rect.Y },
            Extent = new XrExtent2Di { Width = rect.Width, Height = rect.Height },
        };
    }
}
