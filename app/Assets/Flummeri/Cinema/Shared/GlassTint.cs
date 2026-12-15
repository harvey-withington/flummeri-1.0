using System.Linq;
using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// Darkens a Flummeri/Glass surface (its _Tint) while the film is watched,
    /// dimming everything seen through it and the light coming in through it
    /// (<see cref="_outsideLights"/>), and clears it when the controls come back.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class GlassTint : MonoBehaviour, IWatchingResponder
    {
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        [Tooltip("Seconds to darken or clear.")]
        [SerializeField] private float _seconds = 1.5f;

        [Tooltip("Lights outside the glass (a sun, a glowing disk): dimmed as the glass darkens.")]
        [SerializeField] private Light[] _outsideLights = new Light[0];

        [Tooltip("How much of the outside lights is left through the darkened glass.")]
        [Range(0f, 1f)]
        [SerializeField] private float _lightThrough = 0.1f;

        private Material _glass = null!;
        private float[] _intensities = new float[0];
        private bool _watching;
        private float _tint;

        public void SetWatching(bool watching) => _watching = watching;

        private void Awake()
        {
            _glass = GetComponent<Renderer>().material;
            _intensities = _outsideLights.Select(l => l.intensity).ToArray();
        }

        private void Update()
        {
            var target = _watching ? 1f : 0f;
            if (Mathf.Approximately(_tint, target))
            {
                return;
            }

            _tint = Mathf.MoveTowards(_tint, target, Time.unscaledDeltaTime / _seconds);
            var tint = Mathf.SmoothStep(0f, 1f, _tint);
            _glass.SetFloat(TintId, tint);
            for (var i = 0; i < _outsideLights.Length; i++)
            {
                _outsideLights[i].intensity = _intensities[i] * Mathf.Lerp(1f, _lightThrough, tint);
            }
        }

        private void OnDestroy() => Destroy(_glass);
    }
}
