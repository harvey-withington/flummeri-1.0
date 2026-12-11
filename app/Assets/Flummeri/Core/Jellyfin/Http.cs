using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Flummeri.Core.Jellyfin
{
    public enum HttpVerb
    {
        Get,
        Post,
        Delete,
    }

    public sealed record HttpRequest(HttpVerb Verb, Uri Uri, IReadOnlyDictionary<string, string> Headers, string? JsonBody);

    public sealed record HttpResponse(int StatusCode, string Body)
    {
        public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;
    }

    /// <summary>
    /// Sends one HTTP request. The Unity app implements it with
    /// UnityWebRequest; tests use a fake. It returns every HTTP response,
    /// whatever its status, and throws only when no response arrived.
    /// </summary>
    public interface IHttpTransport
    {
        Task<HttpResponse> SendAsync(HttpRequest request, CancellationToken cancellationToken);
    }
}
