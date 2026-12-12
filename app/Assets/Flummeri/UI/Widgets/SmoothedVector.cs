using UnityEngine;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// A 1€ filter (Casiez, Roussel and Vogel, CHI 2012) over a Vector3: heavy
    /// smoothing while the value hardly moves, so controller jitter doesn't make
    /// a held screen tremble, and little lag once it moves quickly. Each axis is
    /// filtered on its own.
    /// </summary>
    public sealed class SmoothedVector
    {
        private readonly float _minCutoff;
        private readonly float _beta;
        private const float DerivativeCutoff = 1f;
        private Vector3 _value;
        private Vector3 _speed;
        private bool _started;

        /// <param name="minCutoff">Hz: lower is smoother when still.</param>
        /// <param name="beta">How fast the smoothing lets go as the value speeds up.</param>
        public SmoothedVector(float minCutoff, float beta)
        {
            _minCutoff = minCutoff;
            _beta = beta;
        }

        /// <summary>Starts again from <paramref name="value"/>, with no history.</summary>
        public void Reset(Vector3 value)
        {
            _value = value;
            _speed = Vector3.zero;
            _started = true;
        }

        public Vector3 Next(Vector3 raw, float deltaTime)
        {
            if (!_started || deltaTime <= 0f)
            {
                Reset(raw);
                return raw;
            }

            var speed = (raw - _value) / deltaTime;
            _speed = Vector3.Lerp(_speed, speed, Alpha(DerivativeCutoff, deltaTime));
            for (var axis = 0; axis < 3; axis++)
            {
                var cutoff = _minCutoff + _beta * Mathf.Abs(_speed[axis]);
                _value[axis] = Mathf.Lerp(_value[axis], raw[axis], Alpha(cutoff, deltaTime));
            }

            return _value;
        }

        private static float Alpha(float cutoff, float deltaTime)
        {
            var tau = 1f / (2f * Mathf.PI * cutoff);
            return 1f / (1f + tau / deltaTime);
        }
    }
}
