using UnityEngine;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// Holding something at the point a ray hit it: the point stays on the ray, at
    /// the distance it was grabbed at, so the thing moves with the pointer as if
    /// gripped there. It gives a position; turning the thing is up to the caller.
    /// Smoothed against controller jitter.
    /// </summary>
    public sealed class RayGrab
    {
        // Still: very smooth; swung quickly: follows closely.
        private const float MinCutoff = 1.2f;
        private const float Beta = 2.5f;

        private readonly SmoothedVector _position = new SmoothedVector(MinCutoff, Beta);
        private float _distance;
        private Vector3 _offset;

        /// <param name="hit">Where the ray met the thing.</param>
        /// <param name="position">The thing's position now.</param>
        public void Begin(Ray ray, Vector3 hit, Vector3 position)
        {
            _distance = Vector3.Distance(ray.origin, hit);
            _offset = position - hit;
            _position.Reset(position);
        }

        /// <summary>Where the thing goes this frame.</summary>
        public Vector3 Follow(Ray ray, float deltaTime) =>
            _position.Next(ray.origin + ray.direction * _distance + _offset, deltaTime);
    }
}
