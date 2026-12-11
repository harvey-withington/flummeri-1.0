using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;

namespace Flummeri.Core.Tests
{
    /// <summary>Answers requests from a script and records what was sent.</summary>
    internal sealed class FakeTransport : IHttpTransport
    {
        private readonly Queue<Func<HttpRequest, HttpResponse>> _answers = new Queue<Func<HttpRequest, HttpResponse>>();

        public List<HttpRequest> Sent { get; } = new List<HttpRequest>();

        public HttpRequest Last => Sent.Last();

        public FakeTransport Reply(int status, string body)
        {
            _answers.Enqueue(_ => new HttpResponse(status, body));
            return this;
        }

        public FakeTransport Fail(Exception error)
        {
            _answers.Enqueue(_ => throw error);
            return this;
        }

        public Task<HttpResponse> SendAsync(HttpRequest request, CancellationToken cancellationToken)
        {
            Sent.Add(request);
            if (_answers.Count == 0)
            {
                throw new InvalidOperationException($"No scripted answer for {request.Uri}.");
            }

            return Task.FromResult(_answers.Dequeue()(request));
        }

        /// <summary>The query string as a dictionary, decoded.</summary>
        public static IReadOnlyDictionary<string, string> QueryOf(HttpRequest request) =>
            request.Uri.Query.TrimStart('?')
                .Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Split(new[] { '=' }, 2))
                .ToDictionary(p => Uri.UnescapeDataString(p[0]), p => Uri.UnescapeDataString(p[1]));
    }
}
