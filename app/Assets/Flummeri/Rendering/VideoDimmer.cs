using UnityEngine;

namespace Flummeri.Rendering
{
    /// <summary>
    /// A see-through dark shell round the viewer, drawn in the eye buffer, so it
    /// darkens the video layer underneath it. It sits between the controls (1 m)
    /// and anything further, and fades in and out when <see cref="Dimmed"/> changes.
    /// </summary>
    public sealed class VideoDimmer : MonoBehaviour
    {
        private const float Radius = 2f;
        private const float FadeSeconds = 0.2f;
        // Before the world-space canvas (Transparent, 3000): the shell's centre is the head,
        // so distance sorting would otherwise draw it over the controls.
        private const int RenderQueue = 2900;

        private Transform _head = null!;
        private Material _material = null!;
        private Color _colour;
        private float _amount;

        /// <summary>Whether the video should be darkened (it fades to and from it).</summary>
        public bool Dimmed { get; set; }

        public static VideoDimmer Create(Transform head, Color colour)
        {
            var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "Video dimmer";
            Destroy(shell.GetComponent<Collider>());
            shell.transform.localScale = Vector3.one * (Radius * 2f);

            var dimmer = shell.AddComponent<VideoDimmer>();
            dimmer._head = head;
            dimmer._colour = colour;
            // UI/Default is always in the build (every canvas uses it), draws both faces and blends by alpha.
            dimmer._material = new Material(Shader.Find("UI/Default")) { renderQueue = RenderQueue };
            var renderer = shell.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = dimmer._material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dimmer.Apply();
            return dimmer;
        }

        private void LateUpdate()
        {
            transform.position = _head.position;
            var target = Dimmed ? 1f : 0f;
            if (!Mathf.Approximately(_amount, target))
            {
                _amount = Mathf.MoveTowards(_amount, target, Time.unscaledDeltaTime / FadeSeconds);
                Apply();
            }
        }

        private void Apply()
        {
            _material.color = new Color(_colour.r, _colour.g, _colour.b, _colour.a * _amount);
            GetComponent<MeshRenderer>().enabled = _amount > 0f;
        }

        private void OnDestroy() => Destroy(_material);
    }
}
