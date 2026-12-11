using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flummeri.PlayMode.Tests
{
    /// <summary>
    /// Loads the app's scene signed out, checks the first screen says what the
    /// user needs, and saves what the head camera sees to
    /// $FLUMMERI_CAPTURE_DIR/main-scene.png (when set) for a visual check.
    /// </summary>
    public sealed class MainSceneSmokeTests
    {
        private const string SessionKey = "flummeri.session";

        [UnityTest]
        public IEnumerator Signed_out_start_shows_the_server_list()
        {
            var savedSession = PlayerPrefs.GetString(SessionKey, string.Empty);
            PlayerPrefs.DeleteKey(SessionKey);
            try
            {
                SceneManager.LoadScene("Main");
                var deadline = Time.realtimeSinceStartup + 10f;
                while (Time.realtimeSinceStartup < deadline && !Texts().Any(t => t == "Choose a server"))
                {
                    yield return null;
                }

                yield return new WaitForSeconds(0.5f);
                Capture();
                Assert.That(Texts(), Does.Contain("Choose a server"));
                Assert.That(Texts(), Does.Contain("Add a server"), "The unavailable action stays visible.");
            }
            finally
            {
                if (savedSession.Length > 0)
                {
                    PlayerPrefs.SetString(SessionKey, savedSession);
                }
            }
        }

        private static string[] Texts() =>
            UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).Select(t => t.text).ToArray();

        private static void Capture()
        {
            var folder = Environment.GetEnvironmentVariable("FLUMMERI_CAPTURE_DIR");
            var camera = Camera.main;
            if (string.IsNullOrEmpty(folder) || camera == null)
            {
                return;
            }

            var target = new RenderTexture(1600, 1000, 24);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            camera.targetTexture = previous;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, "main-scene.png"), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
            target.Release();
        }
    }
}
