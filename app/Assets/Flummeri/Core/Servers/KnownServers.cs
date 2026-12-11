using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Flummeri.Core.Servers
{
    /// <summary>
    /// Reads the server list bundled into a build:
    /// <c>{ "servers": [ { "name": "Home", "url": "http://host:8096" } ] }</c>.
    /// The file comes from the private <c>plan/</c> repo at build time, so
    /// server addresses never enter this public one. Entries that aren't an
    /// absolute http(s) URL are skipped; a missing or unreadable file gives an
    /// empty list.
    /// </summary>
    public static class KnownServers
    {
        public const string FileName = "flummeri-servers.json";

        public static IReadOnlyList<KnownServer> Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return Array.Empty<KnownServer>();
            }

            FileDto? file;
            try
            {
                file = JsonConvert.DeserializeObject<FileDto>(json!);
            }
            catch (JsonException)
            {
                return Array.Empty<KnownServer>();
            }

            return (file?.Servers ?? new List<EntryDto?>())
                .Select(ToServer)
                .Where(s => s != null)
                .Select(s => s!)
                .ToArray();
        }

        /// <summary>The distinct host names, for the Android cleartext allow-list.</summary>
        public static IReadOnlyList<string> CleartextHosts(IEnumerable<KnownServer> servers) =>
            servers.Where(s => s.Url.Scheme == Uri.UriSchemeHttp)
                .Select(s => s.Url.Host)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        private static KnownServer? ToServer(EntryDto? entry)
        {
            if (entry == null
                || !Uri.TryCreate(entry.Url, UriKind.Absolute, out var url)
                || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            var name = string.IsNullOrWhiteSpace(entry.Name) ? url.Host : entry.Name!.Trim();
            return new KnownServer(name, url);
        }

        private sealed class FileDto
        {
            public List<EntryDto?>? Servers { get; set; }
        }

        private sealed class EntryDto
        {
            public string? Name { get; set; }

            public string? Url { get; set; }
        }
    }
}
