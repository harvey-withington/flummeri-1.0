using System.Linq;
using Flummeri.Core.Servers;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class ServerAddressTests
    {
        [TestCase("10.0.0.5", "http://10.0.0.5:8096/", "https://10.0.0.5/")]
        [TestCase(" box.tailnet.test ", "http://box.tailnet.test:8096/", "https://box.tailnet.test/")]
        [TestCase("box/jellyfin", "http://box:8096/jellyfin/", "https://box/jellyfin/")]
        public void A_bare_host_is_tried_on_jellyfins_port_then_over_https(string typed, string first, string second)
        {
            Assert.That(ServerAddress.Candidates(typed).Select(u => u.AbsoluteUri), Is.EqualTo(new[] { first, second }));
        }

        [TestCase("10.0.0.5:8096", "http://10.0.0.5:8096/")]
        [TestCase("box:80", "http://box/")]
        [TestCase("https://media.example.test", "https://media.example.test/")]
        [TestCase("http://10.0.0.5:8096/web/#/home.html", "http://10.0.0.5:8096/")]
        [TestCase("https://media.example.test/jellyfin/web/index.html", "https://media.example.test/jellyfin/")]
        [TestCase("http://box:8096/website/", "http://box:8096/website/")]
        public void A_port_or_scheme_is_taken_as_typed(string typed, string expected)
        {
            Assert.That(ServerAddress.Candidates(typed).Select(u => u.AbsoluteUri), Is.EqualTo(new[] { expected }));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("two words")]
        [TestCase("ftp://box")]
        [TestCase("http://")]
        public void Something_that_cant_be_an_address_gives_none(string typed)
        {
            Assert.That(ServerAddress.Candidates(typed), Is.Empty);
        }
    }
}
