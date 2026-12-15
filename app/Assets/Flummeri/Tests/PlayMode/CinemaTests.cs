#nullable enable
using System.Collections;
using Flummeri.Cinema.BlackHole;
using Flummeri.Cinema.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flummeri.PlayMode.Tests
{
    /// <summary>
    /// Builds each cinema environment on its own, checks its shaders were found
    /// (a missing one draws magenta in the headset), and saves views of it to
    /// $FLUMMERI_CAPTURE_DIR (black-hole.png, -wide, -down, -behind, -tinted, -tinted-down),
    /// with grey stand-ins for the film and the player's controls to judge the fit.
    /// </summary>
    public sealed class CinemaTests
    {
        [UnityTest]
        public IEnumerator Black_hole_builds_with_its_shaders_and_tints()
        {
            var eye = new Vector3(0f, 1.4f, 0f);
            var camera = new GameObject("Test eye").AddComponent<Camera>();
            camera.transform.position = eye;
            camera.fieldOfView = 90f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 1000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            var scene = BlackHoleScene.Create(eye, Quaternion.identity);
            var grey = new Material(Resources.Load<Shader>("Flummeri/Solid"));
            grey.SetColor("_Color", new Color(0.35f, 0.35f, 0.38f));

            // The default screen, and the controls panel (1 m ahead, 0.375 m below the eye: MainPanel's playback place).
            StandIn(scene.transform, grey, eye + Vector3.forward * 3.5f, new Vector2(3.2f, 1.8f), 0f);
            StandIn(scene.transform, grey, eye + new Vector3(0f, -0.375f, 1f), new Vector2(0.9f, 0.3f), 0f);
            try
            {
                foreach (var renderer in scene.GetComponentsInChildren<MeshRenderer>())
                {
                    Assert.That(renderer.sharedMaterial.shader.isSupported, Is.True, renderer.name);
                }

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
                scene.Watching = true;
                yield return new WaitForSecondsRealtime(1.7f);
                Captures.Save(camera, "black-hole-tinted.png");
                camera.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
                Captures.Save(camera, "black-hole-tinted-down.png");
            }
            finally
            {
                Object.Destroy(scene.gameObject);
                Object.Destroy(grey);
                Object.Destroy(camera.gameObject);
            }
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

        private static void StandIn(Transform parent, Material material, Vector3 centre, Vector2 size, float tilt)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.transform.SetParent(parent, false);
            quad.transform.SetPositionAndRotation(centre, Quaternion.Euler(tilt, 0f, 0f));
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
