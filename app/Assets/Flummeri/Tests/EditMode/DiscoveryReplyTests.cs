using System;
using Flummeri.Core.Servers;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class DiscoveryReplyTests
    {
        [Test]
        public void A_servers_answer_gives_its_address_id_and_name()
        {
            var answer = DiscoveryReply.Parse("{\"Address\":\"http://10.0.0.5:8096\",\"Id\":\"server-1\",\"Name\":\"Box\",\"EndpointAddress\":null}");

            Assert.That(answer?.Address, Is.EqualTo(new Uri("http://10.0.0.5:8096")));
            Assert.That(answer?.Info.Id, Is.EqualTo("server-1"));
            Assert.That(answer?.Info.Name, Is.EqualTo("Box"));
        }

        [TestCase(null)]
        [TestCase("who is JellyfinServer?")]
        [TestCase("{\"Address\":\"http://10.0.0.5:8096\"}")]
        [TestCase("{\"Address\":\"10.0.0.5\",\"Id\":\"server-1\"}")]
        public void Anything_else_is_ignored(string? packet)
        {
            Assert.That(DiscoveryReply.Parse(packet), Is.Null);
        }
    }
}
