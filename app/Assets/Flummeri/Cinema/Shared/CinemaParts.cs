using System.Collections.Generic;
using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// Makes an environment's parts (a mesh and material on a new child) and
    /// keeps the meshes and materials it made, so <see cref="DestroyAll"/> frees
    /// them when the environment goes. Unity's built-in meshes are shared, not owned.
    /// </summary>
    public sealed class CinemaParts
    {
        private static readonly Dictionary<PrimitiveType, Mesh> Primitives = new Dictionary<PrimitiveType, Mesh>();

        private readonly List<Object> _owned = new List<Object>();

        /// <summary>A new material on the shader at Resources/<paramref name="shader"/>.</summary>
        public Material Material(string shader) => Own(new Material(Resources.Load<Shader>(shader)));

        public Mesh Own(Mesh mesh) => Own<Mesh>(mesh);

        /// <summary>Unity's own sphere, cube and so on.</summary>
        public static Mesh Primitive(PrimitiveType type)
        {
            if (Primitives.TryGetValue(type, out var mesh) && mesh != null)
            {
                return mesh;
            }

            var source = GameObject.CreatePrimitive(type);
            mesh = source.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(source);
            Primitives[type] = mesh;
            return mesh;
        }

        /// <summary>A child of <paramref name="parent"/> drawing <paramref name="mesh"/> unlit, casting no shadows.</summary>
        public static Transform Part(string name, Transform parent, Mesh mesh, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        public void DestroyAll()
        {
            foreach (var thing in _owned)
            {
                Object.Destroy(thing);
            }

            _owned.Clear();
        }

        private T Own<T>(T thing) where T : Object
        {
            _owned.Add(thing);
            return thing;
        }
    }
}
