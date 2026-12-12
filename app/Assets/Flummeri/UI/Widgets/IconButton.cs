using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// A square button showing an icon, with a name that's announced while the
    /// pointer is on it (see <see cref="Hovered"/>): icons are the label, the
    /// name is the tooltip. <see cref="Selected"/> marks a toggled-on button.
    /// Build it with <see cref="UiKit.IconButton"/>.
    /// </summary>
    public sealed class IconButton
    {
        private readonly UiKit _kit;
        private readonly Image _background;
        private readonly TextMeshProUGUI _glyph;
        private readonly bool _primary;
        private bool _selected;

        internal IconButton(UiKit kit, Transform parent, Icon icon, string name, Action onClick, bool primary)
        {
            _kit = kit;
            _primary = primary;
            Name = name;
            var size = kit.Mm(kit.Theme.TargetMin) * (primary ? 1.3f : 1f);
            var rect = UiKit.Node(name, parent);
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;

            _background = rect.gameObject.AddComponent<Image>();
            Button = rect.gameObject.AddComponent<Button>();
            Button.onClick.AddListener(() => onClick());
            ApplyColours();

            _glyph = kit.Text(rect, string.Empty);
            UiKit.Stretch(_glyph.rectTransform);
            _glyph.font = kit.IconFont;
            _glyph.fontSize = kit.Mm(kit.Theme.IconSize) * (primary ? 1.3f : 1f);
            _glyph.alignment = TextAlignmentOptions.Center;
            _glyph.textWrappingMode = TextWrappingModes.NoWrap;
            _glyph.overflowMode = TextOverflowModes.Overflow;
            _glyph.color = primary ? kit.Theme.AccentText : kit.Theme.Text;
            SetIcon(icon);

            PointerEvents.On(rect.gameObject, EventTriggerType.PointerEnter, () => Hovered?.Invoke(Name));
            PointerEvents.On(rect.gameObject, EventTriggerType.PointerExit, () => Hovered?.Invoke(null));
        }

        public Button Button { get; }

        /// <summary>What the button does, in words: its tooltip.</summary>
        public string Name { get; set; }

        /// <summary>Raised with <see cref="Name"/> when the pointer arrives, and with null when it leaves.</summary>
        public event Action<string?>? Hovered;

        public bool Interactable
        {
            get => Button.interactable;
            set => Button.interactable = value;
        }

        /// <summary>Shows the button as switched on (an open page, a chosen option).</summary>
        public bool Selected
        {
            get => _selected;
            set
            {
                _selected = value;
                ApplyColours();
            }
        }

        public void SetIcon(Icon icon) => _glyph.text = char.ConvertFromUtf32((int)icon);

        private void ApplyColours()
        {
            var theme = _kit.Theme;
            var baseColour = _primary || _selected ? theme.Accent : theme.SurfaceRaised;
            _background.color = Color.white;
            Button.colors = new ColorBlock
            {
                normalColor = baseColour,
                highlightedColor = Color.Lerp(baseColour, Color.white, 0.18f),
                pressedColor = Color.Lerp(baseColour, Color.black, 0.2f),
                selectedColor = baseColour,
                disabledColor = new Color(baseColour.r, baseColour.g, baseColour.b, 0.35f),
                colorMultiplier = 1f,
                fadeDuration = theme.Transition * 0.5f,
            };
        }
    }
}
