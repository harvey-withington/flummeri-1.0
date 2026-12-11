using System;
using Flummeri.Core.Servers;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class KnownServersTests
    {
        [Test]
        public void Reads_named_servers()
        {
            var servers = KnownServers.Parse(
                "{\"servers\":[{\"name\":\"Home (LAN)\",\"url\":\"http://10.0.0.5:8096\"},{\"url\":\"https://media.example.test\"}]}");

            Assert.That(servers, Is.EqualTo(new[]
            {
                new KnownServer("Home (LAN)", new Uri("http://10.0.0.5:8096")),
                new KnownServer("media.example.test", new Uri("https://media.example.test")),
            }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{}")]
        public void A_missing_or_unreadable_file_gives_no_servers(string? json)
        {
            Assert.That(KnownServers.Parse(json), Is.Empty);
        }

        [Test]
        public void Skips_entries_that_are_not_http_urls()
        {
            var servers = KnownServers.Parse(
                "{\"servers\":[null,{\"name\":\"A\"},{\"name\":\"B\",\"url\":\"ftp://host\"},{\"name\":\"C\",\"url\":\"host:8096\"},{\"name\":\"D\",\"url\":\"http://d.test\"}]}");

            Assert.That(servers, Has.Count.EqualTo(1));
            Assert.That(servers[0].Name, Is.EqualTo("D"));
        }

        [Test]
        public void Cleartext_hosts_are_the_distinct_plain_http_hosts()
        {
            var servers = KnownServers.Parse(
                "{\"servers\":[{\"url\":\"http://10.0.0.5:8096\"},{\"url\":\"http://10.0.0.5:8920\"},{\"url\":\"https://secure.test\"},{\"url\":\"http://box.tailnet.test:8096\"}]}");

            Assert.That(KnownServers.CleartextHosts(servers), Is.EqualTo(new[] { "10.0.0.5", "box.tailnet.test" }));
        }
    }
}
