using System;
using System.Collections.Generic;
using Flummeri.Core.Servers;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// Adding a server by its address, typed on the headset keyboard. What's
    /// typed becomes the addresses to try (<see cref="ServerAddress"/>); one
    /// that can't be an address says so here, and connecting is the app's.
    /// </summary>
    public sealed class AddServerScreen : AppScreen
    {
        private readonly TMP_InputField _address;
        private readonly TextMeshProUGUI _error;
        private readonly Action<IReadOnlyList<Uri>> _onConnect;

        public AddServerScreen(
            UiKit kit, Transform parent, Action<IReadOnlyList<Uri>> onConnect, Action onCancel)
            : base(kit, parent, "Add Server")
        {
            _onConnect = onConnect;
            Root.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            kit.Text(Root, Strings.Get("servers.add.title"), TextStyle.Title);
            UiKit.SetPreferredWidth(kit.Text(Root, Strings.Get("servers.add.about"), TextStyle.Muted), kit.Mm(kit.Theme.PosterWidth) * 7f);

            _address = kit.InputField(Root, Strings.Get("servers.add.placeholder"));
            UiKit.SetPreferredWidth(_address, kit.Mm(kit.Theme.PosterWidth) * 7f);
            _address.contentType = TMP_InputField.ContentType.Standard;
            _address.keyboardType = TouchScreenKeyboardType.URL;
            _address.onSubmit.AddListener(_ => Connect());
            _error = kit.Text(Root, string.Empty, TextStyle.Error);
            _error.gameObject.SetActive(false);

            var actions = kit.Row("Actions", Root);
            kit.Button(actions, Strings.Get("common.cancel"), onCancel);
            kit.Button(actions, Strings.Get("servers.add.connect"), Connect, primary: true);
        }

        private void Connect()
        {
            var addresses = ServerAddress.Candidates(_address.text);
            if (addresses.Count == 0)
            {
                _error.text = Strings.Get("servers.add.invalid");
                _error.gameObject.SetActive(true);
                return;
            }

            _onConnect(addresses);
        }
    }
}
