using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class QuickConnectFlowTests
    {
        private const string Pending = "{\"Authenticated\":false,\"Secret\":\"sec\",\"Code\":\"123456\"}";
        private const string Approved = "{\"Authenticated\":true,\"Secret\":\"sec\",\"Code\":\"123456\"}";
        private const string SignedIn =
            "{\"User\":{\"Name\":\"Viewer\",\"Id\":\"user-1\"},\"AccessToken\":\"token-1\",\"ServerId\":\"server-1\"}";

        // NUnit reuses one fixture instance for every test, so reset per test.
        private List<TimeSpan> _waits = new List<TimeSpan>();

        [SetUp]
        public void ResetWaits() => _waits = new List<TimeSpan>();

        private QuickConnectFlow FlowWith(FakeTransport transport) =>
            new QuickConnectFlow(
                new JellyfinClient(
                    new Uri("http://jellyfin.test:8096"),
                    new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                    transport),
                delay: (wait, _) =>
                {
                    _waits.Add(wait);
                    return Task.CompletedTask;
                });

        [Test]
        public async Task Start_returns_the_code_to_show()
        {
            var transport = new FakeTransport().Reply(200, "true").Reply(200, Pending);

            var code = await FlowWith(transport).StartAsync(CancellationToken.None);

            Assert.That(code, Is.EqualTo(new QuickConnectCode("123456", "sec")));
            Assert.That(transport.Last.Verb, Is.EqualTo(HttpVerb.Post));
            Assert.That(transport.Last.Uri.AbsolutePath, Is.EqualTo("/QuickConnect/Initiate"));
        }

        [Test]
        public void Start_fails_clearly_when_quick_connect_is_off()
        {
            var transport = new FakeTransport().Reply(200, "false");

            var error = Assert.ThrowsAsync<JellyfinException>(() => FlowWith(transport).StartAsync(CancellationToken.None));

            Assert.That(error!.Kind, Is.EqualTo(JellyfinErrorKind.QuickConnectDisabled));
        }

        [Test]
        public async Task Polls_every_five_seconds_until_approved_then_signs_in()
        {
            var transport = new FakeTransport()
                .Reply(200, Pending)
                .Fail(new System.IO.IOException("wifi blip"))
                .Reply(200, Approved)
                .Reply(200, SignedIn);

            var session = await FlowWith(transport)
                .WaitForApprovalAsync(new QuickConnectCode("123456", "sec"), CancellationToken.None);

            Assert.That(session.AccessToken, Is.EqualTo("token-1"));
            Assert.That(_waits, Is.EqualTo(new[] { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5) }));
            Assert.That(transport.Last.Uri.AbsolutePath, Is.EqualTo("/Users/AuthenticateWithQuickConnect"));
            Assert.That(transport.Last.JsonBody, Is.EqualTo("{\"Secret\":\"sec\"}"));
        }

        [Test]
        public void An_expired_code_says_so()
        {
            var transport = new FakeTransport().Reply(200, Pending).Reply(404, "");

            var error = Assert.ThrowsAsync<JellyfinException>(
                () => FlowWith(transport).WaitForApprovalAsync(new QuickConnectCode("123456", "sec"), CancellationToken.None));

            Assert.That(error!.Kind, Is.EqualTo(JellyfinErrorKind.QuickConnectExpired));
        }

        [Test]
        public void Cancelling_stops_polling()
        {
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();

            Assert.That(
                () => FlowWith(new FakeTransport()).WaitForApprovalAsync(new QuickConnectCode("1", "s"), cancel.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }
    }
}
