#nullable enable
using System;
using System.IO;
using UnityEngine;

namespace Flummeri.PlayMode.Tests
{
    /// <summary>Saves what a camera sees to $FLUMMERI_CAPTURE_DIR, when it's set, for a visual check.</summary>
    internal static class Captures
    {
        public static void Save(Camera? camera, string name)
        {
            var folder = Environment.GetEnvironmentVariable("FLUMMERI_CAPTURE_DIR");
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
            File.WriteAllBytes(Path.Combine(folder!, name), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
            target.Release();
        }
    }
}
