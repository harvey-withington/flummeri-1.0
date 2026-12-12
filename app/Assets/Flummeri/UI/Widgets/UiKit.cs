using System;
using Flummeri.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Widgets
{
    public enum TextStyle
    {
        Caption,
        Body,
        Muted,
        Title,
        Display,
        Error,
    }

    /// <summary>
    /// Builds the shared uGUI pieces from theme tokens, so every screen's text,
    /// buttons and stacks look and size alike. Canvas units are millimetres.
    /// </summary>
    public sealed class UiKit
    {
        public UiKit(FlummeriTheme theme)
        {
            Theme = theme ? theme : throw new ArgumentNullException(nameof(theme));
        }

        public FlummeriTheme Theme { get; }

        public float Mm(float degrees) => Theme.Millimetres(degrees);

        private TMP_FontAsset? _iconFont;

        /// <summary>The icon glyphs as a TextMesh Pro font, made from the theme's font the first time it's needed.</summary>
        public TMP_FontAsset IconFont
        {
            get
            {
                if (_iconFont == null)
                {
                    // Not ??: a missing reference is Unity's fake null.
                    var font = Theme.IconFont;
                    if (font == null)
                    {
                        throw new InvalidOperationException("The theme has no icon font.");
                    }

                    _iconFont = TMP_FontAsset.CreateFontAsset(font);
                }

                return _iconFont;
            }
        }

        /// <summary>A square icon button; its name is the tooltip (see <see cref="Widgets.IconButton"/>).</summary>
        public IconButton IconButton(Transform parent, Icon icon, string name, Action onClick, bool primary = false) =>
            new IconButton(this, parent, icon, name, onClick, primary);

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>A vertical stack that sizes to its children.</summary>
        public RectTransform Column(string name, Transform parent, TextAnchor alignment = TextAnchor.UpperLeft, float? gap = null)
        {
            var rect = Node(name, parent);
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = gap ?? Mm(Theme.Spacing);
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rect;
        }

        /// <summary>A horizontal row that sizes to its children.</summary>
        public RectTransform Row(string name, Transform parent, float? gap = null)
        {
            var rect = Node(name, parent);
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = gap ?? Mm(Theme.Spacing);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return rect;
        }

        public TextMeshProUGUI Text(Transform parent, string text, TextStyle style = TextStyle.Body)
        {
            var label = Node("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            ApplyStyle(label, style);
            return label;
        }

        public void ApplyStyle(TextMeshProUGUI label, TextStyle style)
        {
            switch (style)
            {
                case TextStyle.Caption:
                    label.fontSize = Mm(Theme.TextCaption);
                    label.color = Theme.TextMuted;
                    break;
                case TextStyle.Muted:
                    label.fontSize = Mm(Theme.TextBody);
                    label.color = Theme.TextMuted;
                    break;
                case TextStyle.Title:
                    label.fontSize = Mm(Theme.TextTitle);
                    label.fontStyle = FontStyles.Bold;
                    label.color = Theme.Text;
                    break;
                case TextStyle.Display:
                    label.fontSize = Mm(Theme.TextDisplay);
                    label.fontStyle = FontStyles.Bold;
                    label.characterSpacing = 12f;
                    label.color = Theme.Accent;
                    break;
                case TextStyle.Error:
                    label.fontSize = Mm(Theme.TextBody);
                    label.color = Theme.Danger;
                    break;
                default:
                    label.fontSize = Mm(Theme.TextBody);
                    label.color = Theme.Text;
                    break;
            }
        }

        public Image Fill(Transform parent, string name, Color colour)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A button with a text label. Primary buttons use the accent colour.</summary>
        public Button Button(Transform parent, string label, Action onClick, bool primary = false)
        {
            var rect = Node("Button", parent);
            var background = rect.gameObject.AddComponent<Image>();
            background.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            var baseColour = primary ? Theme.Accent : Theme.SurfaceRaised;
            button.colors = new ColorBlock
            {
                normalColor = baseColour,
                highlightedColor = Color.Lerp(baseColour, Color.white, 0.18f),
                pressedColor = Color.Lerp(baseColour, Color.black, 0.2f),
                selectedColor = baseColour,
                disabledColor = new Color(baseColour.r, baseColour.g, baseColour.b, 0.35f),
                colorMultiplier = 1f,
                fadeDuration = Theme.Transition * 0.5f,
            };
            button.onClick.AddListener(() => onClick());

            var padding = Mm(Theme.Spacing);
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset((int)(padding * 1.5f), (int)(padding * 1.5f), (int)(padding * 0.6f), (int)(padding * 0.6f));
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            // Force-expand would make the button report itself flexible, and stacks would stretch it.
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            rect.gameObject.AddComponent<LayoutElement>().minHeight = Mm(Theme.TargetMin);

            var text = Text(rect, label);
            text.alignment = TextAlignmentOptions.Center;
            text.color = primary ? Theme.AccentText : Theme.Text;
            return button;
        }

        /// <summary>
        /// A horizontal slider that fills its row: a track, an accent fill up to the
        /// value and a handle, tall enough to point at. Set values from code with
        /// SetValueWithoutNotify so only the user's moves raise onValueChanged.
        /// </summary>
        public Slider Slider(Transform parent, float min, float max)
        {
            var target = Mm(Theme.TargetMin);
            var rect = Node("Slider", parent);
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = target * 0.7f;
            layout.flexibleWidth = 1f;
            // An invisible hit area the full height of the control, not just the thin track.
            rect.gameObject.AddComponent<Image>().color = Color.clear;

            var trackHeight = target * 0.18f;
            var track = Fill(rect, "Track", Theme.SurfaceRaised);
            CentreBand(track.rectTransform, trackHeight);

            var fillArea = Node("Fill Area", rect);
            CentreBand(fillArea, trackHeight);
            var fill = Fill(fillArea, "Fill", Theme.Accent);
            UiKit.Stretch(fill.rectTransform);

            var handleArea = Node("Handle Area", rect);
            UiKit.Stretch(handleArea);
            var handle = Fill(handleArea, "Handle", Theme.Text);
            handle.rectTransform.sizeDelta = new Vector2(target * 0.3f, target * 0.55f);

            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.transition = Selectable.Transition.ColorTint;
            slider.colors = new ColorBlock
            {
                normalColor = Theme.Text,
                highlightedColor = Theme.AccentText,
                pressedColor = Theme.Accent,
                selectedColor = Theme.Text,
                disabledColor = new Color(Theme.Text.r, Theme.Text.g, Theme.Text.b, 0.35f),
                colorMultiplier = 1f,
                fadeDuration = Theme.Transition * 0.5f,
            };
            return slider;
        }

        // A full-width band of the given height across the middle of its parent.
        private static void CentreBand(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.offsetMin = new Vector2(0f, -height * 0.5f);
            rect.offsetMax = new Vector2(0f, height * 0.5f);
        }

        /// <summary>
        /// A control that can't act yet: shown disabled with a line saying why,
        /// never hidden (docs/UI-CONVENTIONS.md, "Inactive features stay visible").
        /// </summary>
        public RectTransform UnavailableAction(Transform parent, string label, string reason)
        {
            var column = Column("Unavailable", parent, gap: Mm(Theme.Spacing) * 0.4f);
            Button(column, label, () => { }).interactable = false;
            Text(column, reason, TextStyle.Caption);
            return column;
        }

        /// <summary>A fixed height: the layout gives it exactly this, whatever its content.</summary>
        public static void SetPreferredHeight(Component component, float height)
        {
            if (!component.TryGetComponent<LayoutElement>(out var element))
            {
                element = component.gameObject.AddComponent<LayoutElement>();
            }

            element.minHeight = element.preferredHeight = height;
            element.flexibleHeight = 0f;
        }

        public static void SetPreferredWidth(Component component, float width)
        {
            // Not ??: a missing component is Unity's fake null in the Editor.
            if (!component.TryGetComponent<LayoutElement>(out var element))
            {
                element = component.gameObject.AddComponent<LayoutElement>();
            }

            element.preferredWidth = width;
            element.flexibleWidth = 0f;
        }
    }
}
