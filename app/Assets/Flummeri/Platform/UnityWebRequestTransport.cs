using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using UnityEngine.Networking;

namespace Flummeri.Platform
{
    /// <summary>
    /// Core's HTTP seam over UnityWebRequest. Call it from the main thread.
    /// Any HTTP status comes back as a response; only a failed connection,
    /// a timeout or cancellation throws.
    /// </summary>
    public sealed class UnityWebRequestTransport : IHttpTransport
    {
        private readonly int _timeoutSeconds;

        public UnityWebRequestTransport(int timeoutSeconds = 20)
        {
            _timeoutSeconds = timeoutSeconds;
        }

        public async Task<HttpResponse> SendAsync(HttpRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var web = new UnityWebRequest(request.Uri, MethodOf(request.Verb))
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = _timeoutSeconds,
            };
            foreach (var header in request.Headers)
            {
                web.SetRequestHeader(header.Key, header.Value);
            }

            if (request.JsonBody != null)
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(request.JsonBody));
                web.SetRequestHeader("Content-Type", "application/json");
            }

            await WebRequests.SendAsync(web, cancellationToken);

            if (web.result == UnityWebRequest.Result.ConnectionError || web.result == UnityWebRequest.Result.DataProcessingError)
            {
                throw new IOException(web.error);
            }

            return new HttpResponse((int)web.responseCode, web.downloadHandler.text ?? string.Empty);
        }

        private static string MethodOf(HttpVerb verb)
        {
            switch (verb)
            {
                case HttpVerb.Post:
                    return UnityWebRequest.kHttpVerbPOST;
                case HttpVerb.Delete:
                    return UnityWebRequest.kHttpVerbDELETE;
                default:
                    return UnityWebRequest.kHttpVerbGET;
            }
        }
    }
}
