using System;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// Signing in with a user name and password, typed on the headset
    /// keyboard. The users the server lists are buttons that fill in the name.
    /// A rejected sign-in says so here; Quick Connect is a button away.
    /// </summary>
    public sealed class PasswordSignInScreen : AppScreen
    {
        private readonly JellyfinClient _client;
        private readonly Action<AuthSession> _onSignedIn;
        private readonly TMP_InputField _name;
        private readonly TMP_InputField _password;
        private readonly RectTransform _users;
        private readonly StatusMessage _status;

        public PasswordSignInScreen(
            UiKit kit, Transform parent, JellyfinClient client, string serverName, Action<AuthSession> onSignedIn, Action onQuickConnect, Action onCancel)
            : base(kit, parent, "Password Sign-in")
        {
            _client = client;
            _onSignedIn = onSignedIn;
            Root.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            var width = kit.Mm(kit.Theme.PosterWidth) * 7f;

            kit.Text(Root, Strings.Get("password.title"), TextStyle.Title);
            kit.Text(Root, serverName, TextStyle.Muted);
            _users = kit.Row("Users", Root);

            _name = kit.InputField(Root, Strings.Get("password.name"));
            UiKit.SetPreferredWidth(_name, width);
            _name.contentType = TMP_InputField.ContentType.Standard;
            _password = kit.InputField(Root, Strings.Get("password.password"));
            UiKit.SetPreferredWidth(_password, width);
            _password.contentType = TMP_InputField.ContentType.Password;
            _password.onSubmit.AddListener(_ => SignIn());
            _status = new StatusMessage(kit, Root);

            var actions = kit.Row("Actions", Root);
            kit.Button(actions, Strings.Get("common.cancel"), onCancel);
            kit.Button(actions, Strings.Get("password.quickConnect"), onQuickConnect);
            kit.Button(actions, Strings.Get("password.signIn"), SignIn, primary: true);

            ListUsers(serverName);
        }

        // Users the server shows on its own sign-in screen; none shown if it hides them (or can't say).
        private void ListUsers(string serverName)
        {
            Run(async cancellation =>
            {
                var users = await _client.GetPublicUsersAsync(cancellation);
                if (users.Count == 0)
                {
                    return;
                }

                Kit.Text(_users, Strings.Get("password.users", serverName), TextStyle.Caption);
                foreach (var user in users)
                {
                    Kit.Button(_users, user.Name, () =>
                    {
                        _name.text = user.Name;
                        _password.text = string.Empty;
                        _password.Select();
                    });
                }
            }, error => Debug.LogWarning($"[FLUMMERI] The server's users weren't listed: {error.Message}"));
        }

        private void SignIn()
        {
            if (string.IsNullOrWhiteSpace(_name.text))
            {
                _status.ShowInfo(Strings.Get("password.nameMissing"));
                return;
            }

            _status.ShowLoading();
            Run(async cancellation => _onSignedIn(await _client.AuthenticateByNameAsync(_name.text, _password.text, cancellation)), error =>
            {
                var rejected = (error as JellyfinException)?.Kind == JellyfinErrorKind.Unauthorized;
                _status.ShowError(rejected ? Strings.Get("password.rejected") : ErrorText.For(error, _client.ServerUrl), SignIn);
            });
        }
    }
}
