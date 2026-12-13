using System;
using Flummeri.Rendering;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// Subtitle lines drawn on the picture: near the bottom of a screen, at its
    /// depth, so they sit on the film rather than float in front of it; on a
    /// 180°/360° picture, a little below the middle of where it faces. Letters
    /// have a dark outline so they read on any picture.
    /// </summary>
    public sealed class SubtitleView : IDisposable
    {
        // Of the screen's half height: how far down its middle the lines sit.
        private const float ScreenDrop = 0.8f;
        private const float ScreenWidthUsed = 0.9f;

        // On a sphere: how far away (m), how far below where the picture faces, and how wide.
        // Nearer than most stereo VR looks, so the lines never sit behind the picture's depth.
        private const float SphereDistance = 1.5f;
        private const float SphereDrop = 18f;
        private const float SphereWidth = 1.4f;

        private readonly UiKit _kit;
        private readonly GameObject _root;
        private readonly RectTransform _box;
        private const float OutlineWidth = 0.25f;

        private readonly TextMeshProUGUI _text;
        private string? _shown;

        public SubtitleView(UiKit kit)
        {
            _kit = kit;
            _root = new GameObject("Subtitles", typeof(RectTransform));
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            _root.AddComponent<UnityEngine.UI.CanvasScaler>().dynamicPixelsPerUnit = 2f;
            _box = (RectTransform)_root.transform;
            _box.localScale = Vector3.one * 0.001f; // canvas units are millimetres
            _box.pivot = new Vector2(0.5f, 0f);

            _text = kit.Text(_box, string.Empty);
            UiKit.Stretch(_text.rectTransform);
            _text.alignment = TextAlignmentOptions.Bottom;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.raycastTarget = false;
            _text.outlineWidth = OutlineWidth;
            _text.outlineColor = kit.Theme.SubtitleOutline;
            _root.SetActive(false);
        }

        /// <summary>Shows <paramref name="text"/> on <paramref name="surface"/> as seen from <paramref name="eye"/>, or nothing for null.</summary>
        public void Show(string? text, VideoSurface? surface, Vector3 eye)
        {
            if (text == null || surface == null)
            {
                _root.SetActive(false);
                return;
            }

            float distance, width;
            Vector3 position;
            if (surface.Immersive)
            {
                var facing = surface.Facing * Quaternion.Euler(SphereDrop, 0f, 0f);
                position = eye + facing * Vector3.forward * SphereDistance;
                distance = SphereDistance;
                width = SphereWidth;
            }
            else
            {
                var size = surface.ScreenSize;
                position = surface.ScreenCentre - surface.Facing * Vector3.up * (size.y * 0.5f * ScreenDrop);
                distance = Vector3.Distance(eye, position);
                width = size.x * ScreenWidthUsed;
            }

            var toward = position - eye;
            if (toward.sqrMagnitude > 0.0001f)
            {
                _box.SetPositionAndRotation(position, Quaternion.LookRotation(toward, Vector3.up));
            }

            // The same angular size wherever the picture is.
            var fontSize = 2f * distance * Mathf.Tan(_kit.Theme.TextSubtitle * 0.5f * Mathf.Deg2Rad) * 1000f;
            _box.sizeDelta = new Vector2(width * 1000f, fontSize * 4f);
            _text.fontSize = fontSize;
            if (text != _shown)
            {
                _shown = text;
                _text.text = text;
            }

            _root.SetActive(true);
        }

        public void Dispose() => UnityEngine.Object.Destroy(_root);
    }
}
