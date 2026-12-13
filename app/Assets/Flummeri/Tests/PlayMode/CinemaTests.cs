#nullable enable
using System.Collections;
using Flummeri.Cinema.BlackHole;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flummeri.PlayMode.Tests
{
    /// <summary>
    /// Builds each cinema environment on its own, checks its shaders were found
    /// (a missing one draws magenta in the headset), and saves views of it to
    /// $FLUMMERI_CAPTURE_DIR (black-hole.png, black-hole-wide.png, black-hole-tinted.png).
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
            var scene = BlackHoleScene.Create();
            scene.Place(eye, Quaternion.identity);

            // A stand-in for the film, the default screen's size and distance, to judge the framing.
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.transform.SetParent(scene.transform, false);
            screen.transform.SetPositionAndRotation(eye + Vector3.forward * 3.5f, Quaternion.identity);
            screen.transform.localScale = new Vector3(3.2f, 1.8f, 1f);
            var grey = new Material(Resources.Load<Shader>("Flummeri/Solid"));
            grey.SetColor("_Color", new Color(0.35f, 0.35f, 0.38f));
            screen.GetComponent<MeshRenderer>().sharedMaterial = grey;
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

                camera.transform.rotation = Quaternion.identity;
                scene.Tinted = true;
                yield return new WaitForSecondsRealtime(1.7f);
                Captures.Save(camera, "black-hole-tinted.png");
            }
            finally
            {
                Object.Destroy(scene.gameObject);
                Object.Destroy(grey);
                Object.Destroy(camera.gameObject);
            }
        }
    }
}
