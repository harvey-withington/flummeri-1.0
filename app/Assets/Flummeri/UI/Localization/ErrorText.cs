using System;
using Flummeri.Core.Jellyfin;

namespace Flummeri.UI.Localization
{
    /// <summary>The message to show the user for an error, in their language.</summary>
    public static class ErrorText
    {
        public static string For(Exception error, Uri server)
        {
            if (!(error is JellyfinException jellyfin))
            {
                return Strings.Get("errors.unexpected", error.Message);
            }

            switch (jellyfin.Kind)
            {
                case JellyfinErrorKind.Network:
                    return Strings.Get("errors.network", server.Host);
                case JellyfinErrorKind.Unauthorized:
                    return Strings.Get("errors.unauthorized");
                case JellyfinErrorKind.InvalidResponse:
                    return Strings.Get("errors.invalidResponse");
                case JellyfinErrorKind.QuickConnectDisabled:
                    return Strings.Get("quickConnect.disabled");
                case JellyfinErrorKind.QuickConnectExpired:
                    return Strings.Get("quickConnect.expired");
                case JellyfinErrorKind.WrongServer:
                    return Strings.Get("errors.wrongServer", server.Authority);
                default:
                    return Strings.Get("errors.server", jellyfin.StatusCode?.ToString() ?? "?");
            }
        }
    }
}
