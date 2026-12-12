using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Flummeri.UI.Localization;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// The shared loading / empty / error line. An error always offers Retry
    /// (docs/UI-CONVENTIONS.md: errors say what failed and offer Retry); an
    /// empty state may offer its way out (Clear filters).
    /// </summary>
    public sealed class StatusMessage
    {
        private readonly RectTransform _root;
        private readonly UiKit _kit;
        private readonly TextMeshProUGUI _text;
        private readonly Button _action;
        private readonly TextMeshProUGUI _actionLabel;
        private Action? _onAction;

        public StatusMessage(UiKit kit, Transform parent)
        {
            _kit = kit;
            _root = kit.Column("Status", parent, TextAnchor.MiddleCenter);
            ((VerticalLayoutGroup)_root.GetComponent<LayoutGroup>()).childForceExpandWidth = false;
            _text = kit.Text(_root, string.Empty);
            _text.alignment = TextAlignmentOptions.Center;
            _action = kit.Button(_root, Strings.Get("common.retry"), () => _onAction?.Invoke());
            _actionLabel = _action.GetComponentInChildren<TextMeshProUGUI>();
            Hide();
        }

        public RectTransform Root => _root;

        public void ShowLoading(string? message = null) => Show(message ?? Strings.Get("common.loading"), TextStyle.Muted, null, null);

        /// <summary>A plain message, with a button for what to do about it if <paramref name="action"/> is given.</summary>
        public void ShowInfo(string message, Action? action = null, string? actionLabel = null) =>
            Show(message, TextStyle.Muted, action, actionLabel);

        /// <summary>An error with a retry button, labelled Retry unless <paramref name="retryLabel"/> says otherwise.</summary>
        public void ShowError(string message, Action onRetry, string? retryLabel = null) =>
            Show(message, TextStyle.Error, onRetry, retryLabel ?? Strings.Get("common.retry"));

        public void Hide() => _root.gameObject.SetActive(false);

        private void Show(string message, TextStyle style, Action? onAction, string? actionLabel)
        {
            _kit.ApplyStyle(_text, style);
            _text.text = message;
            _onAction = onAction;
            _actionLabel.text = actionLabel ?? string.Empty;
            _action.gameObject.SetActive(onAction != null);
            _root.gameObject.SetActive(true);
        }
    }
}
