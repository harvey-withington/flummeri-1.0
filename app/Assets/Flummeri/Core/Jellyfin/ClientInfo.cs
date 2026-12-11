using System;
using System.Text;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>
    /// Identifies this app and device to Jellyfin. Jellyfin keeps one token per
    /// device id, so the id must be stable per install (and per user, if more
    /// than one user signs in on the same headset).
    /// </summary>
    public sealed record ClientInfo(string ClientName, string DeviceName, string DeviceId, string Version)
    {
        public const string FlummeriClientName = "FLUMMERI";
    }

    /// <summary>
    /// Builds the <c>Authorization: MediaBrowser Client="…", Device="…",
    /// DeviceId="…", Version="…", Token="…"</c> header. Values are
    /// percent-encoded, as the official Jellyfin SDKs do, so a device name with
    /// a comma or quote can't break the header.
    /// </summary>
    public static class AuthorizationHeader
    {
        public const string Name = "Authorization";

        public static string Build(ClientInfo client, string? accessToken)
        {
            var header = new StringBuilder("MediaBrowser ");
            Append(header, "Client", client.ClientName);
            Append(header, "Device", client.DeviceName);
            Append(header, "DeviceId", client.DeviceId);
            Append(header, "Version", client.Version);
            if (!string.IsNullOrEmpty(accessToken))
            {
                Append(header, "Token", accessToken!);
            }

            return header.ToString();
        }

        private static void Append(StringBuilder header, string key, string value)
        {
            if (header[header.Length - 1] != ' ')
            {
                header.Append(", ");
            }

            header.Append(key).Append("=\"").Append(Uri.EscapeDataString(value)).Append('"');
        }
    }
}
