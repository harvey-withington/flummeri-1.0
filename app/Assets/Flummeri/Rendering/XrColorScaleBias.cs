using System.Runtime.InteropServices;
using UnityEngine;

namespace Flummeri.Rendering
{
    /// <summary>XrCompositionLayerColorScaleBiasKHR: chained to a layer, the compositor shows colour × Scale + Bias.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct XrColorScaleBias
    {
        public const uint TypeId = 1000034000; // XR_TYPE_COMPOSITION_LAYER_COLOR_SCALE_BIAS_KHR

        public uint Type;
        public void* Next;
        public Vector4 Scale;
        public Vector4 Bias;
    }
}
