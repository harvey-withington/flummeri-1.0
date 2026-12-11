using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Flummeri.UI.Localization;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// The shared loading / empty / error line. An error always offers Retry
    /// (docs/UI-CONVENTIONS.md: errors say what failed and offer Retry).
    /// </summary>
    public sealed class StatusMessage
    {
        private readonly RectTransform _root;
        private readonly UiKit _kit;
        private readonly TextMeshProUGUI _text;
        private readonly Button _retry;
        private readonly TextMeshProUGUI _retryLabel;
        private Action? _onRetry;

        public StatusMessage(UiKit kit, Transform parent)
        {
            _kit = kit;
            _root = kit.Column("Status", parent, TextAnchor.MiddleCenter);
            ((VerticalLayoutGroup)_root.GetComponent<LayoutGroup>()).childForceExpandWidth = false;
            _text = kit.Text(_root, string.Empty);
            _text.alignment = TextAlignmentOptions.Center;
            _retry = kit.Button(_root, Strings.Get("common.retry"), () => _onRetry?.Invoke());
            _retryLabel = _retry.GetComponentInChildren<TextMeshProUGUI>();
            Hide();
        }

        public RectTransform Root => _root;

        public void ShowLoading(string? message = null) => Show(message ?? Strings.Get("common.loading"), TextStyle.Muted, null, null);

        public void ShowInfo(string message) => Show(message, TextStyle.Muted, null, null);

        /// <summary>An error with a retry button, labelled Retry unless <paramref name="retryLabel"/> says otherwise.</summary>
        public void ShowError(string message, Action onRetry, string? retryLabel = null) =>
            Show(message, TextStyle.Error, onRetry, retryLabel ?? Strings.Get("common.retry"));

        public void Hide() => _root.gameObject.SetActive(false);

        private void Show(string message, TextStyle style, Action? onRetry, string? retryLabel)
        {
            _kit.ApplyStyle(_text, style);
            _text.text = message;
            _onRetry = onRetry;
            _retryLabel.text = retryLabel ?? string.Empty;
            _retry.gameObject.SetActive(onRetry != null);
            _root.gameObject.SetActive(true);
        }
    }
}
