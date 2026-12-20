using System;
using Flummeri.Core.Servers;

namespace Flummeri.UI.Screens
{
    /// <summary>What the Servers screen can ask the app to do. <see cref="Back"/> is null when there's no library to go back to.</summary>
    public sealed class ServerActions
    {
        public ServerActions(
            Action<SavedServer> open, Action<SavedServer> signOut, Action<SavedServer> remove, Action<Uri> connect, Action addByAddress, Action? back)
        {
            Open = open;
            SignOut = signOut;
            Remove = remove;
            Connect = connect;
            AddByAddress = addByAddress;
            Back = back;
        }

        /// <summary>Open a saved server (switching to it), or sign in to it.</summary>
        public Action<SavedServer> Open { get; }

        public Action<SavedServer> SignOut { get; }

        public Action<SavedServer> Remove { get; }

        /// <summary>Connect to a server found on the network or built in, to add it.</summary>
        public Action<Uri> Connect { get; }

        public Action AddByAddress { get; }

        public Action? Back { get; }
    }
}
