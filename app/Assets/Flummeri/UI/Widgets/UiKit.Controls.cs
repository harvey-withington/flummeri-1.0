using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Widgets
{
    // UiKit's input controls: the text field and the slider.
    public sealed partial class UiKit
    {
        /// <summary>
        /// A one-line text field as tall as a button, with a muted placeholder.
        /// On Quest, selecting it brings up the system keyboard.
        /// </summary>
        public TMP_InputField InputField(Transform parent, string placeholder)
        {
            var rect = Node("Input", parent);
            // Built inactive, so the field never runs without its text parts.
            rect.gameObject.SetActive(false);
            var background = rect.gameObject.AddComponent<Image>();
            background.color = Color.white;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = Mm(Theme.TargetMin);

            var padding = Mm(Theme.Spacing) * 1.5f;
            var area = Node("Text Area", rect);
            Stretch(area);
            area.offsetMin = new Vector2(padding, 0f);
            area.offsetMax = new Vector2(-padding, 0f);
            area.gameObject.AddComponent<RectMask2D>();

            var hint = FieldText(area, placeholder, TextStyle.Muted);
            var text = FieldText(area, string.Empty, TextStyle.Body);

            var input = rect.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = hint;
            input.targetGraphic = background;
            input.colors = ButtonColours(Theme.SurfaceRaised);
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.richText = false;
            input.caretColor = Theme.Accent;
            input.customCaretColor = true;
            input.selectionColor = new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.4f);
            rect.gameObject.SetActive(true);
            return input;
        }

        private TextMeshProUGUI FieldText(RectTransform area, string text, TextStyle style)
        {
            var label = Text(area, text, style);
            Stretch(label.rectTransform);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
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

        /// <summary>
        /// A vertical scrolling list that takes the height its parent gives it:
        /// build into <paramref name="content"/>, a stack that grows with its
        /// children. The whole area takes the ray, so a drag anywhere scrolls.
        /// </summary>
        public ScrollRect VerticalScroll(string name, Transform parent, out RectTransform content, float? gap = null)
        {
            var rect = Node(name, parent);
            rect.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var scroll = rect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = Mm(Theme.ScrollStep);

            var viewport = Node("Viewport", rect);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            scroll.viewport = viewport;

            content = Column("Content", viewport, gap: gap);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            return scroll;
        }

        /// <summary>
        /// A horizontal scrolling strip of the given height: build into
        /// <paramref name="content"/>, a row that grows with its children. A
        /// sideways drag anywhere on it scrolls.
        /// </summary>
        public ScrollRect HorizontalScroll(string name, Transform parent, float height, out RectTransform content, float? gap = null)
        {
            var rect = Node(name, parent);
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var scroll = rect.gameObject.AddComponent<ScrollRect>();
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = Mm(Theme.ScrollStep);

            var viewport = Node("Viewport", rect);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            scroll.viewport = viewport;

            content = Row("Content", viewport, gap: gap);
            content.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            return scroll;
        }

        /// <summary>Removes a container's children; they leave the layout at once, not at the frame's end.</summary>
        public static void ClearChildren(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
        }

        // A full-width band of the given height across the middle of its parent.
        private static void CentreBand(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.offsetMin = new Vector2(0f, -height * 0.5f);
            rect.offsetMax = new Vector2(0f, height * 0.5f);
        }
    }
}
