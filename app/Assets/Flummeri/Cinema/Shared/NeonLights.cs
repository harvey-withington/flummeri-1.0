using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// Flickers every glowing material (one with Emission on) and every light
    /// under this object down to a dim glow while the film is watched, and back
    /// up when the controls come back (<see cref="NeonFlicker"/>). To make
    /// something new glow and dim with the rest, put it under this object and
    /// turn on its material's Emission.
    /// </summary>
    public sealed class NeonLights : MonoBehaviour, IWatchingResponder
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private readonly List<Material> _copies = new List<Material>();
        private readonly List<(Material Material, Color Emission)> _glowing = new List<(Material, Color)>();
        private readonly List<(Light Light, float Intensity)> _lights = new List<(Light, float)>();
        private bool _watching;
        private float _sinceChange = float.MaxValue;

        public void SetWatching(bool watching)
        {
            if (watching != _watching)
            {
                _watching = watching;
                _sinceChange = 0f;
            }
        }

        private void Awake()
        {
            // A glowing renderer gets its own copies of its materials, so dimming never changes the material assets.
            foreach (var renderer in GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterials.Any(Glows)))
            {
                var copies = renderer.materials;
                _copies.AddRange(copies);
                _glowing.AddRange(copies.Where(Glows).Select(m => (m, m.GetColor(EmissionId))));
            }

            _lights.AddRange(GetComponentsInChildren<Light>(true).Select(l => (l, l.intensity)));
        }

        private void Update()
        {
            if (NeonFlicker.Settled(_watching, _sinceChange))
            {
                return;
            }

            _sinceChange += Time.unscaledDeltaTime;
            var level = NeonFlicker.Level(_watching, _sinceChange);
            foreach (var (material, emission) in _glowing)
            {
                material.SetColor(EmissionId, emission * level);
            }

            foreach (var (light, intensity) in _lights)
            {
                light.intensity = intensity * level;
            }
        }

        private static bool Glows(Material? material) =>
            material != null && material.HasProperty(EmissionId) && material.IsKeywordEnabled("_EMISSION");

        private void OnDestroy()
        {
            foreach (var copy in _copies)
            {
                Destroy(copy);
            }
        }
    }
}
