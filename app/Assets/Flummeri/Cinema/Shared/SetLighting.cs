using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// A cinema set's scene lighting (ambient light and fog), as set in Unity's
    /// Lighting window. The set's scene is loaded beside the app's own, whose
    /// lighting would otherwise apply, so the set keeps a copy (taken when its
    /// scene is saved) and puts it on while it shows.
    /// </summary>
    [Serializable]
    public struct SetLighting
    {
        public AmbientMode AmbientMode;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        public float AmbientIntensity;
        public SphericalHarmonicsL2 AmbientProbe;
        public bool Fog;
        public FogMode FogMode;
        public Color FogColor;
        public float FogDensity;
        public float FogStart;
        public float FogEnd;

        /// <summary>The lighting of the active scene now.</summary>
        public static SetLighting Current() => new SetLighting
        {
            AmbientMode = RenderSettings.ambientMode,
            AmbientSky = RenderSettings.ambientSkyColor,
            AmbientEquator = RenderSettings.ambientEquatorColor,
            AmbientGround = RenderSettings.ambientGroundColor,
            AmbientIntensity = RenderSettings.ambientIntensity,
            AmbientProbe = RenderSettings.ambientProbe,
            Fog = RenderSettings.fog,
            FogMode = RenderSettings.fogMode,
            FogColor = RenderSettings.fogColor,
            FogDensity = RenderSettings.fogDensity,
            FogStart = RenderSettings.fogStartDistance,
            FogEnd = RenderSettings.fogEndDistance,
        };

        public void Apply()
        {
            RenderSettings.ambientMode = AmbientMode;
            RenderSettings.ambientSkyColor = AmbientSky;
            RenderSettings.ambientEquatorColor = AmbientEquator;
            RenderSettings.ambientGroundColor = AmbientGround;
            RenderSettings.ambientIntensity = AmbientIntensity;
            RenderSettings.ambientProbe = AmbientProbe;
            RenderSettings.fog = Fog;
            RenderSettings.fogMode = FogMode;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = FogDensity;
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;
        }
    }
}
