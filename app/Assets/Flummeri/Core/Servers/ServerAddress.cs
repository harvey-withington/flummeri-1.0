using System;
using System.Collections.Generic;
using System.Linq;

namespace Flummeri.Core.Servers
{
    /// <summary>
    /// Turns what the user typed for a server into the addresses to try, in
    /// order. A bare host or IP is tried on Jellyfin's port (8096) over http,
    /// then over https without a port, for one behind a proxy. An address
    /// copied from Jellyfin's web app loses its <c>/web/…</c> part.
    /// </summary>
    public static class ServerAddress
    {
        public const int JellyfinPort = 8096;

        /// <summary>The addresses to try for <paramref name="typed"/>; none when it can't be an address.</summary>
        public static IReadOnlyList<Uri> Candidates(string? typed)
        {
            var text = (typed ?? string.Empty).Trim();
            if (text.Length == 0 || text.Any(char.IsWhiteSpace))
            {
                return Array.Empty<Uri>();
            }

            var hasScheme = text.Contains("://");
            if (!Uri.TryCreate(hasScheme ? text : "http://" + text, UriKind.Absolute, out var parsed)
                || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
                || parsed.Host.Length == 0)
            {
                return Array.Empty<Uri>();
            }

            var path = BasePath(parsed.AbsolutePath);
            if (hasScheme || HasPort(text, parsed))
            {
                return new[] { Build(parsed.Scheme, parsed.Host, parsed.IsDefaultPort ? (int?)null : parsed.Port, path) };
            }

            return new[]
            {
                Build(Uri.UriSchemeHttp, parsed.Host, JellyfinPort, path),
                Build(Uri.UriSchemeHttps, parsed.Host, null, path),
            };
        }

        // Typed "host:80" has a port even though it's http's default, which Uri hides.
        private static bool HasPort(string text, Uri parsed) =>
            !parsed.IsDefaultPort || text.Split('/')[0].LastIndexOf(':') > text.Split('/')[0].LastIndexOf(']');

        // The server's base path: a reverse proxy's "/jellyfin" stays, the web app's "/web/…" goes.
        private static string BasePath(string path)
        {
            var web = path.IndexOf("/web", StringComparison.OrdinalIgnoreCase);
            if (web >= 0 && (web + 4 == path.Length || path[web + 4] == '/'))
            {
                path = path.Substring(0, web);
            }

            return path.TrimEnd('/');
        }

        private static Uri Build(string scheme, string host, int? port, string path) =>
            new UriBuilder(scheme, host, port ?? -1, path.Length == 0 ? "/" : path + "/").Uri;
    }
}
