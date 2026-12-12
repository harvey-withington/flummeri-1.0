using System;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>
    /// The film's progress, with how far it has buffered, that the user can grab
    /// and drag (or point and click) to seek. While it's held it stops following
    /// playback and reports where it would go; letting go seeks there.
    /// </summary>
    public sealed class SeekBar
    {
        private readonly Slider _slider;
        private readonly RectTransform _buffered;
        private readonly Action<double> _onSeek;

        /// <param name="onSeek">Called on release with the chosen point, 0 to 1 along the film.</param>
        public SeekBar(UiKit kit, Transform parent, Action<double> onSeek)
        {
            _onSeek = onSeek;
            _slider = kit.Slider(parent, 0f, 1f);
            _slider.name = "Seek Bar";

            // How far is loaded, drawn between the track and the played part.
            var fillArea = _slider.fillRect.parent;
            _buffered = kit.Fill(fillArea, "Buffered", kit.Theme.TextMuted).rectTransform;
            _buffered.SetAsFirstSibling();
            _buffered.anchorMin = Vector2.zero;
            _buffered.anchorMax = new Vector2(0f, 1f);
            _buffered.offsetMin = _buffered.offsetMax = Vector2.zero;

            PointerEvents.On(_slider.gameObject, EventTriggerType.PointerDown, () => IsScrubbing = true);
            PointerEvents.On(_slider.gameObject, EventTriggerType.PointerUp, Release);
        }

        /// <summary>Whether the user is holding the bar.</summary>
        public bool IsScrubbing { get; private set; }

        /// <summary>Where the held bar points, 0 to 1 along the film.</summary>
        public double ScrubFraction => _slider.value;

        public bool Interactable
        {
            set => _slider.interactable = value;
        }

        /// <summary>Follows playback (positions as fractions of the film); ignored while the bar is held.</summary>
        public void Render(double played, double buffered)
        {
            _buffered.anchorMax = new Vector2(Mathf.Clamp01((float)buffered), 1f);
            if (!IsScrubbing)
            {
                _slider.SetValueWithoutNotify(Mathf.Clamp01((float)played));
            }
        }

        private void Release()
        {
            if (!IsScrubbing)
            {
                return;
            }

            IsScrubbing = false;
            _onSeek(_slider.value);
        }
    }
}
