using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class PrivateLibrariesTests
    {
        [Test]
        public async Task Private_libraries_are_those_kept_out_of_latest_media()
        {
            var transport = new FakeTransport().Reply(
                200, "{\"Id\":\"user-1\",\"Configuration\":{\"LatestItemsExcludes\":[\"0a7fd817-5719-d8f7-ebfb-93874e55a2d5\"]}}");
            var client = new JellyfinClient(
                new Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));

            var ids = await client.GetPrivateLibraryIdsAsync(CancellationToken.None);

            Assert.That(transport.Sent[0].Uri.AbsolutePath, Is.EqualTo("/Users/user-1"));
            Assert.That(JellyfinIds.Same(ids[0], "0A7FD8175719D8F7EBFB93874E55A2D5"), "The same id with or without dashes, in either case.");
            Assert.That(JellyfinIds.Same(ids[0], "0a7fd8175719d8f7ebfb93874e55a2d6"), Is.False);
        }

        [Test]
        public async Task No_setting_means_no_private_libraries()
        {
            var transport = new FakeTransport().Reply(200, "{\"Id\":\"user-1\",\"Configuration\":{}}");
            var client = new JellyfinClient(
                new Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));

            Assert.That(await client.GetPrivateLibraryIdsAsync(CancellationToken.None), Is.Empty);
        }
    }
}
