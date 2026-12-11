using System;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// Shows a Quick Connect code and waits for the user to approve it in
    /// another Jellyfin app. An expired code offers a new one; Cancel goes back.
    /// </summary>
    public sealed class QuickConnectScreen : AppScreen
    {
        private readonly JellyfinClient _client;
        private readonly Action<AuthSession> _onSignedIn;
        private readonly TextMeshProUGUI _code;
        private readonly TextMeshProUGUI _instructions;
        private readonly StatusMessage _status;

        public QuickConnectScreen(
            UiKit kit,
            Transform parent,
            JellyfinClient client,
            string serverName,
            Action<AuthSession> onSignedIn,
            Action onCancel)
            : base(kit, parent, "Quick Connect")
        {
            _client = client;
            _onSignedIn = onSignedIn;

            kit.Text(Root, Strings.Get("quickConnect.title"), TextStyle.Title);
            kit.Text(Root, serverName, TextStyle.Muted);
            _instructions = kit.Text(Root, Strings.Get("quickConnect.instructions"));
            _code = kit.Text(Root, string.Empty, TextStyle.Display);
            _code.alignment = TextAlignmentOptions.Center;
            _status = new StatusMessage(kit, Root);

            var actions = kit.Row("Actions", Root);
            kit.Button(actions, Strings.Get("common.cancel"), onCancel);
            var password = kit.UnavailableAction(actions, Strings.Get("quickConnect.password"), Strings.Get("quickConnect.password.disabled"));
            UiKit.SetPreferredWidth(password, kit.Mm(kit.Theme.PosterWidth) * 3f);

            Start();
        }

        private void Start()
        {
            _code.text = string.Empty;
            _instructions.gameObject.SetActive(true);
            _status.ShowLoading();
            Run(async cancellation =>
            {
                var flow = new QuickConnectFlow(_client);
                var code = await flow.StartAsync(cancellation);
                _code.text = code.Code;
                _status.ShowInfo(Strings.Get("quickConnect.waiting"));
                var session = await flow.WaitForApprovalAsync(code, cancellation);
                _onSignedIn(session);
            }, ShowError);
        }

        private void ShowError(Exception error)
        {
            _code.text = string.Empty;
            var kind = (error as JellyfinException)?.Kind;
            _instructions.gameObject.SetActive(kind != JellyfinErrorKind.QuickConnectDisabled);
            var retryLabel = kind == JellyfinErrorKind.QuickConnectExpired ? Strings.Get("quickConnect.newCode") : null;
            _status.ShowError(ErrorText.For(error, _client.ServerUrl), Start, retryLabel);
        }
    }
}
