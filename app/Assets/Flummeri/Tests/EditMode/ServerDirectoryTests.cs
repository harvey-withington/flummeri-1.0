using System;
using System.Linq;
using Flummeri.Core.Library;
using Flummeri.Core.Servers;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class ServerDirectoryTests
    {
        private static readonly Uri Home = new Uri("http://10.0.0.5:8096/");
        private static readonly Uri Away = new Uri("http://box.tailnet.test:8096/");
        private static readonly ServerInfo Box = new ServerInfo("server-1", "Box", "10.10.7");
        private static readonly AuthSession Viewer = new AuthSession("server-1", "user-1", "Viewer", "token-1");

        [Test]
        public void One_server_at_two_addresses_is_one_server_with_the_last_that_worked_first()
        {
            var servers = new ServerDirectory(new MemoryStore());

            servers.Remember(Box, Home);
            servers.Remember(Box, Away);

            var server = servers.Servers.Single();
            Assert.That(server.Addresses, Is.EqualTo(new[] { Away, Home }));
            Assert.That(server.Name, Is.EqualTo("Box"));

            servers.Remember(Box, new Uri("http://10.0.0.5:8096"));
            Assert.That(servers.Servers.Single().Addresses, Is.EqualTo(new[] { Home, Away }), "Same address, no trailing slash.");
        }

        [Test]
        public void An_address_found_answering_joins_the_server_last_and_changes_nothing_when_known()
        {
            var servers = new ServerDirectory(new MemoryStore());
            servers.Remember(Box, Home);
            var changes = 0;
            servers.Changed += () => changes++;

            servers.Remember(Box, Away, preferred: false);
            servers.Remember(Box, Away, preferred: false);
            servers.Remember(Box, Home, preferred: false);

            Assert.That(servers.Servers.Single().Addresses, Is.EqualTo(new[] { Home, Away }));
            Assert.That(changes, Is.EqualTo(1), "Only the new address is a change.");
        }

        [Test]
        public void Signing_in_opens_the_server_and_is_kept_across_restarts()
        {
            var memory = new MemoryStore();
            var servers = new ServerDirectory(memory);
            servers.Remember(Box, Home);

            servers.SignIn(Box.Id, Viewer);

            var reopened = new ServerDirectory(memory);
            Assert.That(reopened.Current?.Session, Is.EqualTo(Viewer));
            Assert.That(reopened.Current?.Addresses, Is.EqualTo(new[] { Home }));
        }

        [Test]
        public void Signing_out_keeps_the_server_and_its_addresses()
        {
            var servers = new ServerDirectory(new MemoryStore());
            servers.Remember(Box, Home);
            servers.SignIn(Box.Id, Viewer);

            servers.SignOut(Box.Id);

            Assert.That(servers.Servers.Single().IsSignedIn, Is.False);
            Assert.That(servers.Current?.Id, Is.EqualTo(Box.Id));
        }

        [Test]
        public void Removing_the_open_server_leaves_none_open()
        {
            var servers = new ServerDirectory(new MemoryStore());
            servers.Remember(Box, Home);
            servers.Remember(new ServerInfo("server-2", "Other", "10.10.7"), Away);
            servers.SignIn(Box.Id, Viewer);

            servers.Remove(Box.Id);

            Assert.That(servers.Servers.Select(s => s.Id), Is.EqualTo(new[] { "server-2" }));
            Assert.That(servers.Current, Is.Null);
        }

        [Test]
        public void Ids_match_with_or_without_dashes()
        {
            var servers = new ServerDirectory(new MemoryStore());
            servers.Remember(new ServerInfo("0123456789abcdef0123456789abcdef", "Box", "10.10.7"), Home);

            Assert.That(servers.Find("01234567-89AB-CDEF-0123-456789ABCDEF"), Is.Not.Null);
            Assert.That(servers.FindByAddress(new Uri("HTTP://10.0.0.5:8096")), Is.Not.Null);
        }

        [Test]
        public void The_one_session_kept_before_becomes_an_open_signed_in_server()
        {
            var memory = new MemoryStore();
            memory.Set(ServerDirectory.LegacySessionKey,
                "{\"ServerUrl\":\"http://10.0.0.5:8096/\",\"ServerId\":\"server-1\",\"UserId\":\"user-1\",\"UserName\":\"Viewer\",\"AccessToken\":\"token-1\"}");

            var servers = new ServerDirectory(memory);

            Assert.That(servers.Current?.Session, Is.EqualTo(Viewer));
            Assert.That(servers.Current?.Addresses, Is.EqualTo(new[] { Home }));
            Assert.That(memory.Get(ServerDirectory.LegacySessionKey), Is.Null);
            Assert.That(new ServerDirectory(memory).Current?.Session, Is.EqualTo(Viewer), "Kept in the new form.");
        }

        [TestCase("not json")]
        [TestCase("{\"Servers\":[{\"Id\":\"server-1\",\"Addresses\":[\"nowhere\"]}]}")]
        [TestCase("{\"Servers\":[{\"Addresses\":[\"http://10.0.0.5:8096/\"]}]}")]
        public void An_unreadable_list_or_server_is_left_out(string json)
        {
            var memory = new MemoryStore();
            memory.Set(ServerDirectory.ServersKey, json);

            Assert.That(new ServerDirectory(memory).Servers, Is.Empty);
        }

        [Test]
        public void A_server_without_a_token_is_signed_out()
        {
            var memory = new MemoryStore();
            memory.Set(ServerDirectory.ServersKey,
                "{\"Current\":\"server-1\",\"Servers\":[{\"Id\":\"server-1\",\"Name\":\"Box\",\"Addresses\":[\"http://10.0.0.5:8096/\"],\"UserId\":\"user-1\"}]}");

            var servers = new ServerDirectory(memory);

            Assert.That(servers.Current?.IsSignedIn, Is.False);
        }
    }
}
