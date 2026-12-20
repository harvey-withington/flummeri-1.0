using System;
using Flummeri.Core.Servers;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Components
{
    /// <summary>Whether a saved server answers now, and where.</summary>
    public enum ServerReach
    {
        Checking,
        Answers,
        Unreachable,
    }

    /// <summary>
    /// One of the user's servers on the Servers screen: its name (pressing it
    /// opens the server, or signs in to it), who is signed in, whether it's the
    /// one open, where it answers now, and Sign out and Remove.
    /// </summary>
    public sealed class ServerRow
    {
        private readonly TextMeshProUGUI _reach;

        public ServerRow(
            UiKit kit, Transform parent, SavedServer server, bool isOpen, Action onOpen, Action onSignOut, Action onRemove)
        {
            Root = kit.Row("Server " + server.Id, parent);
            var about = kit.Column("About", Root, gap: kit.Mm(kit.Theme.Spacing) * 0.3f);
            about.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var name = kit.Button(about, server.Name, onOpen, primary: isOpen);
            name.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

            var who = server.Session is { } session ? Strings.Get("servers.signedIn", session.UserName) : Strings.Get("servers.signedOut");
            kit.Text(about, isOpen ? who + " · " + Strings.Get("servers.open") : who, TextStyle.Caption);
            _reach = kit.Text(about, string.Empty, TextStyle.Caption);
            ShowReach(ServerReach.Checking, server.Address);

            var signOut = kit.Button(Root, Strings.Get("servers.signOut"), onSignOut);
            // Signed out already: shown, not hidden, but there's nothing to do.
            signOut.interactable = server.IsSignedIn;
            kit.Button(Root, Strings.Get("servers.remove"), onRemove);
        }

        public RectTransform Root { get; }

        public void ShowReach(ServerReach reach, Uri address)
        {
            switch (reach)
            {
                case ServerReach.Answers:
                    _reach.text = Strings.Get("servers.answersAt", address.Authority);
                    break;
                case ServerReach.Unreachable:
                    _reach.text = Strings.Get("servers.unreachable", address.Authority);
                    break;
                default:
                    _reach.text = Strings.Get("servers.checking");
                    break;
            }
        }
    }
}
