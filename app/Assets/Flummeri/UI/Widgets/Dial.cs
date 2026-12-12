using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// A labelled dial from -1 to 1 with its value as a percentage from the
    /// middle ("0%", "+40%", "-100%"): the picture dials in the player and in
    /// Settings.
    /// </summary>
    public sealed class Dial
    {
        private readonly Slider _slider;
        private readonly TextMeshProUGUI _value;

        public Dial(UiKit kit, Transform parent, string label, Action<float> onChanged)
        {
            var row = kit.Row(label, parent);
            var caption = kit.Text(row, label, TextStyle.Muted);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.SetPreferredWidth(caption, kit.Mm(kit.Theme.TargetMin) * 3f);
            _slider = kit.Slider(row, -1f, 1f);
            _value = kit.Text(row, string.Empty, TextStyle.Muted);
            _value.textWrappingMode = TextWrappingModes.NoWrap;
            _value.alignment = TextAlignmentOptions.Right;
            UiKit.SetPreferredWidth(_value, kit.Mm(kit.Theme.TargetMin) * 1.6f);
            _slider.onValueChanged.AddListener(changed => onChanged(changed));
        }

        public bool Interactable
        {
            set => _slider.interactable = value;
        }

        /// <summary>Shows a value without reporting it as a change.</summary>
        public void Show(float value)
        {
            _slider.SetValueWithoutNotify(value);
            _value.text = Percent(value);
        }

        /// <summary>A dial value as shown: "0%", "+40%", "-100%".</summary>
        public static string Percent(float dial)
        {
            var percent = Mathf.RoundToInt(dial * 100f);
            return (percent == 0 ? "0" : percent.ToString("+0;-0", CultureInfo.InvariantCulture)) + "%";
        }
    }
}
