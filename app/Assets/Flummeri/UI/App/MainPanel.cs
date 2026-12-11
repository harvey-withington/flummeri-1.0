using System.Collections;
using Flummeri.UI.Theme;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Flummeri.UI.App
{
    /// <summary>
    /// The world-space panel the screens are drawn on: canvas units are
    /// millimetres. It's placed once, in front of where the user is looking
    /// when tracking starts, and then stays put in the room (never head-locked).
    /// </summary>
    public sealed class MainPanel : MonoBehaviour
    {
        private const float TrackingWaitSeconds = 2f;

        private FlummeriTheme _theme = null!;
        private Camera _head = null!;

        /// <summary>Where screens go: the panel's area inside its padding.</summary>
        public RectTransform Content { get; private set; } = null!;

        public static MainPanel Create(FlummeriTheme theme, Camera head)
        {
            var go = new GameObject("Main Panel", typeof(RectTransform));
            var panel = go.AddComponent<MainPanel>();
            panel._theme = theme;
            panel._head = head;
            panel.Build();
            return panel;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _head;
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(_theme.PanelWidth, _theme.PanelHeight) * 1000f;
            rect.localScale = Vector3.one * 0.001f;

            var background = gameObject.AddComponent<Image>();
            background.color = _theme.Surface;

            var padding = _theme.Millimetres(_theme.Spacing) * 2f;
            Content = UiKit.Node("Content", transform);
            UiKit.Stretch(Content);
            Content.offsetMin = new Vector2(padding, padding);
            Content.offsetMax = new Vector2(-padding, -padding);

            PlaceInFront();
        }

        private IEnumerator Start()
        {
            // The head pose arrives a few frames after start; place again once it has.
            var waited = 0f;
            while (_head.transform.localPosition == Vector3.zero && waited < TrackingWaitSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            PlaceInFront();
        }

        /// <summary>Puts the panel ahead of the user's gaze, level, at the theme's distance.</summary>
        public void PlaceInFront()
        {
            var head = _head.transform;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = Vector3.forward;
            }

            forward.Normalize();
            transform.SetPositionAndRotation(
                head.position + forward * _theme.PanelDistance + Vector3.down * _theme.PanelDrop,
                Quaternion.LookRotation(forward, Vector3.up));
        }
    }
}
