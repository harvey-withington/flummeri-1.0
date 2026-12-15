#nullable enable
using System.Collections;
using System.Linq;
using Flummeri.Cinema.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flummeri.PlayMode.Tests
{
    /// <summary>
    /// Loads each cinema set's scene as the app does, checks its shaders were
    /// found (a missing one draws magenta in the headset) and that it keeps to
    /// the Quest budget in docs/ENVIRONMENTS.md, and saves views of it to
    /// $FLUMMERI_CAPTURE_DIR (black-hole.png, -wide, -down, -behind, -tinted,
    /// -tinted-down), with grey stand-ins for the film and the player's controls.
    /// </summary>
    public sealed class CinemaTests
    {
        // The Quest budget for a set (docs/ENVIRONMENTS.md): the film's layer and the panels need the rest.
        private const int MaxTriangles = 150_000;
        private const int MaxRealtimeLights = 4;
        private const int MaxTextureSize = 2048;

        // The screen's window (ScreenWindow.shader, Transparent-200) is cut after the set is drawn;
        // anything the set draws later would cover the film.
        private const int WindowQueue = 2800;

        [UnityTest]
        public IEnumerator Black_hole_loads_within_budget_and_dims_while_watching()
        {
            var eye = new Vector3(0f, 1.4f, 0f);
            yield return SceneManager.LoadSceneAsync("BlackHole", LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName("BlackHole");
            var set = CinemaSet.In(scene);
            Assert.That(set, Is.Not.Null, "The scene's root has a CinemaSet");
            set!.Place(eye, Quaternion.identity);
            Assert.That(Vector3.Distance(set.Viewpoint.position, eye), Is.LessThan(0.001f), "The viewpoint lands on the eye");

            var camera = new GameObject("Test eye").AddComponent<Camera>();
            camera.transform.position = eye;
            camera.fieldOfView = 90f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 1000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            var grey = new Material(Resources.Load<Shader>("Flummeri/Solid"));
            grey.SetColor("_Color", new Color(0.35f, 0.35f, 0.38f));
            var standIns = new GameObject("Stand-ins").transform;

            // The default screen, and the controls panel (1 m ahead, 0.375 m below the eye: MainPanel's playback place).
            StandIn(standIns, grey, eye + Vector3.forward * 3.5f, new Vector2(3.2f, 1.8f));
            StandIn(standIns, grey, eye + new Vector3(0f, -0.375f, 1f), new Vector2(0.9f, 0.3f));
            try
            {
                CheckBudget(set);

                yield return null;
                Captures.Save(camera, "black-hole.png");

                camera.fieldOfView = 110f;
                camera.transform.rotation = Quaternion.Euler(12f, -35f, 0f);
                Captures.Save(camera, "black-hole-wide.png");
                camera.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
                Captures.Save(camera, "black-hole-down.png");
                camera.transform.rotation = Quaternion.Euler(-30f, 150f, 0f);
                Captures.Save(camera, "black-hole-behind.png");

                camera.fieldOfView = 90f;
                camera.transform.rotation = Quaternion.identity;
                set.SetWatching(true);
                yield return new WaitForSecondsRealtime(1.7f);
                Captures.Save(camera, "black-hole-tinted.png");
                camera.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
                Captures.Save(camera, "black-hole-tinted-down.png");
            }
            finally
            {
                Object.Destroy(standIns.gameObject);
                Object.Destroy(grey);
                Object.Destroy(camera.gameObject);
            }

            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [Test]
        public void Neon_flickers_then_settles_dim_or_full()
        {
            Assert.That(NeonFlicker.Settled(true, 0.5f), Is.False);
            Assert.That(NeonFlicker.Level(true, 0.17f), Is.LessThan(NeonFlicker.Dim)); // a stutter off on the way down
            Assert.That(NeonFlicker.Level(true, 5f), Is.EqualTo(NeonFlicker.Dim));
            Assert.That(NeonFlicker.Settled(true, 5f), Is.True);
            Assert.That(NeonFlicker.Level(false, 0.1f), Is.EqualTo(1f));
            Assert.That(NeonFlicker.Level(false, 5f), Is.EqualTo(1f));
        }

        private static void CheckBudget(CinemaSet set)
        {
            var renderers = set.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                Assert.That(renderer.isPartOfStaticBatch, Is.False, $"{renderer.name} is statically batched, so it can't turn with the set");
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.That(material.shader.isSupported, Is.True, $"{renderer.name}'s shader");
                    Assert.That(material.renderQueue, Is.LessThan(WindowQueue), $"{renderer.name}'s {material.name} is drawn after the screen's window, over the film");
                    foreach (var texture in material.GetTexturePropertyNames().Select(material.GetTexture).Where(t => t != null))
                    {
                        Assert.That(Mathf.Max(texture.width, texture.height), Is.LessThanOrEqualTo(MaxTextureSize), $"{renderer.name}'s {texture.name}");
                    }
                }
            }

            var triangles = set.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i)) / 3);
            Assert.That(triangles, Is.LessThanOrEqualTo(MaxTriangles), "Triangles in the set");
            var realtime = set.GetComponentsInChildren<Light>(true).Count(l => l.lightmapBakeType != LightmapBakeType.Baked);
            Assert.That(realtime, Is.LessThanOrEqualTo(MaxRealtimeLights), "Real-time lights in the set");
        }

        private static void StandIn(Transform parent, Material material, Vector3 centre, Vector2 size)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.transform.SetParent(parent, false);
            quad.transform.position = centre;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
