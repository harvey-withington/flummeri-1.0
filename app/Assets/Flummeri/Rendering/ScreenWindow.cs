using Flummeri.Core.Playback;
using UnityEngine;

namespace Flummeri.Rendering
{
    /// <summary>
    /// A see-through cut in the eye buffer the shape of a <see cref="VideoSurface"/>'s
    /// screen (flat or curved), following it as it moves and resizes. The video
    /// layer sits under the eye buffer, so without this anything drawn around the
    /// film (a cinema environment) would cover it.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ScreenWindow : MonoBehaviour
    {
        // A little larger than the picture, so the surroundings' edge never bleeds onto it.
        private const float Margin = 0.01f;
        private const int CurveSegments = 48;

        private VideoSurface _surface = null!;
        private Mesh _mesh = null!;
        private Material _material = null!;
        private (Vector2 Size, ScreenShape Shape)? _built;

        /// <summary>Gives <paramref name="surface"/>'s screen a window; a 180°/360° sphere needs none.</summary>
        public static void Attach(VideoSurface surface)
        {
            if (surface.Immersive)
            {
                return;
            }

            var host = new GameObject("Screen window");
            host.transform.SetParent(surface.transform, false);
            var window = host.AddComponent<ScreenWindow>();
            window._surface = surface;
            window._mesh = new Mesh { name = "Screen window" };
            window._mesh.MarkDynamic();
            window._material = new Material(Resources.Load<Shader>("Flummeri/ScreenWindow"));
            host.GetComponent<MeshFilter>().sharedMesh = window._mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = window._material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            window.Rebuild();
        }

        private void LateUpdate() => Rebuild();

        // Only when the screen's size or shape changed since the last build.
        private void Rebuild()
        {
            var current = (_surface.ScreenSize, _surface.Shape);
            if (_built == current)
            {
                return;
            }

            _built = current;
            var width = current.ScreenSize.x + Margin * 2f;
            var height = current.ScreenSize.y + Margin * 2f;
            if (current.Shape == ScreenShape.Curved)
            {
                BuildArc(width, height);
            }
            else
            {
                BuildQuad(width, height);
            }

            _mesh.RecalculateBounds();
        }

        private void BuildQuad(float width, float height)
        {
            var x = width / 2f;
            var y = height / 2f;
            _mesh.Clear();
            _mesh.vertices = new[] { new Vector3(-x, -y, 0f), new Vector3(-x, y, 0f), new Vector3(x, y, 0f), new Vector3(x, -y, 0f) };
            _mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        }

        // The cylinder's axis is the layer's up through its position, as the curved layer's is.
        private void BuildArc(float width, float height)
        {
            var radius = VideoSurface.ScreenDistance;
            var angle = width / radius;
            var vertices = new Vector3[(CurveSegments + 1) * 2];
            var triangles = new int[CurveSegments * 6];
            for (var i = 0; i <= CurveSegments; i++)
            {
                var a = -angle / 2f + angle * i / CurveSegments;
                var x = Mathf.Sin(a) * radius;
                var z = Mathf.Cos(a) * radius;
                vertices[i * 2] = new Vector3(x, -height / 2f, z);
                vertices[i * 2 + 1] = new Vector3(x, height / 2f, z);
                if (i < CurveSegments)
                {
                    var t = i * 6;
                    var v = i * 2;
                    triangles[t] = v;
                    triangles[t + 1] = v + 1;
                    triangles[t + 2] = v + 3;
                    triangles[t + 3] = v;
                    triangles[t + 4] = v + 3;
                    triangles[t + 5] = v + 2;
                }
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.triangles = triangles;
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_material);
        }
    }
}
