#nullable enable
using System;
using System.Collections;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flummeri.PlayMode.Tests
{
    /// <summary>
    /// The poster loader keeps what's in use, and only as many unused images as
    /// its budget holds, freeing the least recently used first. Images are small
    /// PNGs written to a temporary folder and read through file:// URLs.
    /// </summary>
    public sealed class PosterImageLoaderTests
    {
        private const int Size = 64;

        // One 64 × 64 image with its mips is about 21.8 kB: the budget holds one unused image, not two.
        private const long Budget = 30_000;

        private string _folder = string.Empty;

        [SetUp]
        public void WriteImages()
        {
            _folder = Path.Combine(Path.GetTempPath(), "flummeri-poster-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            foreach (var name in new[] { "a", "b", "c" })
            {
                var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                File.WriteAllBytes(Path.Combine(_folder, name + ".png"), texture.EncodeToPNG());
                UnityEngine.Object.Destroy(texture);
            }
        }

        [TearDown]
        public void DeleteImages() => Directory.Delete(_folder, recursive: true);

        [UnityTest]
        public IEnumerator Unused_images_beyond_the_budget_are_freed_oldest_first()
        {
            using var loader = new PosterImageLoader(idleBudgetBytes: Budget);
            var a = Acquire(loader, "a");
            yield return Wait(a);
            loader.Release(Url("a"));
            Assert.That(a.Result != null, "One unused image fits the budget.");

            var b = Acquire(loader, "b");
            yield return Wait(b);
            loader.Release(Url("b"));
            yield return null; // Destroy takes effect at the end of the frame.
            Assert.That(a.Result == null, "The older unused image is freed once two don't fit.");
            Assert.That(b.Result != null, "The newer one is kept.");

            var again = Acquire(loader, "b");
            yield return Wait(again);
            Assert.That(again.Result, Is.SameAs(b.Result), "A kept image is reused, not downloaded again.");
        }

        [UnityTest]
        public IEnumerator Images_in_use_are_never_freed()
        {
            using var loader = new PosterImageLoader(idleBudgetBytes: 0);
            var a = Acquire(loader, "a");
            var b = Acquire(loader, "b");
            yield return Wait(a);
            yield return Wait(b);
            loader.Release(Url("b"));
            yield return null;

            Assert.That(a.Result != null, "Held: kept, whatever the budget.");
            Assert.That(b.Result == null, "Released with no budget: freed.");
        }

        private Task<Texture2D> Acquire(PosterImageLoader loader, string name) => loader.AcquireAsync(Url(name), CancellationToken.None);

        private Uri Url(string name) => new Uri(Path.Combine(_folder, name + ".png"));

        private static IEnumerator Wait(Task task)
        {
            while (!task.IsCompleted)
            {
                yield return null;
            }

            Assert.That(task.Exception, Is.Null);
        }
    }
}
