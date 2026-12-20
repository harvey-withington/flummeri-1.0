using System;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>What went wrong, so the UI can show a localised message for it.</summary>
    public enum JellyfinErrorKind
    {
        /// <summary>The server couldn't be reached.</summary>
        Network,

        /// <summary>Wrong credentials, or the saved token is no longer valid.</summary>
        Unauthorized,

        NotFound,

        /// <summary>The server answered with an error.</summary>
        Server,

        /// <summary>The server's answer couldn't be read.</summary>
        InvalidResponse,

        /// <summary>Quick Connect is turned off on the server.</summary>
        QuickConnectDisabled,

        /// <summary>The Quick Connect code expired before it was approved.</summary>
        QuickConnectExpired,

        /// <summary>A different Jellyfin server answered at the address (another network's machine, a reinstall).</summary>
        WrongServer,
    }

    public sealed class JellyfinException : Exception
    {
        public JellyfinException(JellyfinErrorKind kind, string message, int? statusCode = null, Exception? inner = null)
            : base(message, inner)
        {
            Kind = kind;
            StatusCode = statusCode;
        }

        public JellyfinErrorKind Kind { get; }

        public int? StatusCode { get; }
    }
}
