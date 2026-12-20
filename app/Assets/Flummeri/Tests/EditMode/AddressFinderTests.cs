using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Servers;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class AddressFinderTests
    {
        private static readonly Uri Home = new Uri("http://10.0.0.5:8096/");
        private static readonly Uri Away = new Uri("http://box.tailnet.test:8096/");
        private static readonly ServerInfo Box = new ServerInfo("server-1", "Box", "10.10.7");

        [Test]
        public async Task Away_from_home_the_tailscale_address_answers_without_waiting_for_the_home_one()
        {
            var answers = new Dictionary<Uri, Func<CancellationToken, Task<ServerInfo>>>
            {
                [Home] = Never,
                [Away] = _ => Task.FromResult(Box),
            };

            var found = await AddressFinder.FindAsync(new[] { Home, Away }, Box.Id, Ask(answers), TimeSpan.FromSeconds(30), CancellationToken.None);

            Assert.That(found.Address, Is.EqualTo(Away));
        }

        [Test]
        public async Task Another_server_at_an_address_is_passed_over()
        {
            var answers = new Dictionary<Uri, Func<CancellationToken, Task<ServerInfo>>>
            {
                [Home] = _ => Task.FromResult(new ServerInfo("someone-else", "Hotel", "10.9.0")),
                [Away] = async cancellation =>
                {
                    await Task.Delay(50, cancellation);
                    return Box;
                },
            };

            var found = await AddressFinder.FindAsync(new[] { Home, Away }, Box.Id, Ask(answers), TimeSpan.FromSeconds(30), CancellationToken.None);

            Assert.That(found.Address, Is.EqualTo(Away));
        }

        [Test]
        public void When_none_answers_the_first_addresss_failure_is_given()
        {
            var answers = new Dictionary<Uri, Func<CancellationToken, Task<ServerInfo>>>
            {
                [Home] = _ => throw new JellyfinException(JellyfinErrorKind.Network, "Couldn't reach 10.0.0.5."),
                [Away] = Never,
            };

            var error = Assert.ThrowsAsync<JellyfinException>(() =>
                AddressFinder.FindAsync(new[] { Home, Away }, Box.Id, Ask(answers), TimeSpan.FromMilliseconds(100), CancellationToken.None));

            Assert.That(error!.Kind, Is.EqualTo(JellyfinErrorKind.Network));
            Assert.That(error.Message, Does.Contain("10.0.0.5"));
        }

        [Test]
        public void Only_another_server_answering_says_so()
        {
            var answers = new Dictionary<Uri, Func<CancellationToken, Task<ServerInfo>>>
            {
                [Home] = _ => Task.FromResult(new ServerInfo("someone-else", "Hotel", "10.9.0")),
            };

            var error = Assert.ThrowsAsync<JellyfinException>(() =>
                AddressFinder.FindAsync(new[] { Home }, Box.Id, Ask(answers), TimeSpan.FromSeconds(30), CancellationToken.None));

            Assert.That(error!.Kind, Is.EqualTo(JellyfinErrorKind.WrongServer));
        }

        [Test]
        public async Task Without_an_expected_server_the_first_to_answer_is_taken()
        {
            var answers = new Dictionary<Uri, Func<CancellationToken, Task<ServerInfo>>>
            {
                [Home] = _ => throw new JellyfinException(JellyfinErrorKind.Network, "No."),
                [Away] = _ => Task.FromResult(Box),
            };

            var found = await AddressFinder.FindAsync(new[] { Home, Away }, null, Ask(answers), TimeSpan.FromSeconds(30), CancellationToken.None);

            Assert.That(found.Info, Is.EqualTo(Box));
        }

        private static Func<Uri, CancellationToken, Task<ServerInfo>> Ask(Dictionary<Uri, Func<CancellationToken, Task<ServerInfo>>> answers) =>
            (address, cancellation) => answers[address](cancellation);

        private static async Task<ServerInfo> Never(CancellationToken cancellation)
        {
            await Task.Delay(Timeout.Infinite, cancellation);
            throw new InvalidOperationException("Unreachable.");
        }
    }
}
