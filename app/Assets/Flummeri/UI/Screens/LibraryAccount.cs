using System;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// The library's ways out to the app: the Servers screen, signing out of
    /// this server, reading the library afresh, and reconnecting (finding
    /// where the server answers again) after it stopped answering.
    /// </summary>
    public sealed class LibraryAccount
    {
        public LibraryAccount(string serverName, Action openServers, Action signOut, Action refresh, Action reconnect)
        {
            ServerName = serverName;
            OpenServers = openServers;
            SignOut = signOut;
            Refresh = refresh;
            Reconnect = reconnect;
        }

        public string ServerName { get; }

        public Action OpenServers { get; }

        public Action SignOut { get; }

        public Action Refresh { get; }

        public Action Reconnect { get; }
    }
}
