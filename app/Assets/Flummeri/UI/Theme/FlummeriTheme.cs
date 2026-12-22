using UnityEngine;

namespace Flummeri.UI.Theme
{
    /// <summary>
    /// The design tokens (docs/UI-CONVENTIONS.md). Sizes of text and targets
    /// are degrees of visual angle; <see cref="Millimetres"/> turns them into
    /// canvas units at the panel's distance, so they read the same at any
    /// distance. Tune values in the headset.
    /// </summary>
    [CreateAssetMenu(menuName = "FLUMMERI/Theme", fileName = "FlummeriTheme")]
    public sealed class FlummeriTheme : ScriptableObject
    {
        [Header("Colours")]
        [SerializeField] private Color _backdrop = new Color(0.06f, 0.05f, 0.08f);
        [SerializeField] private Color _floor = new Color(0.12f, 0.1f, 0.14f);
        [SerializeField] private Color _surface = new Color(0.11f, 0.1f, 0.14f, 0.96f);
        [SerializeField] private Color _surfaceRaised = new Color(0.19f, 0.17f, 0.24f);
        [SerializeField] private Color _text = new Color(0.96f, 0.94f, 0.92f);
        [SerializeField] private Color _textMuted = new Color(0.66f, 0.63f, 0.7f);
        [SerializeField] private Color _accent = new Color(0.9f, 0.27f, 0.45f);
        [SerializeField] private Color _accentText = Color.white;
        [SerializeField] private Color _danger = new Color(0.95f, 0.42f, 0.35f);
        [SerializeField] private Color _watched = new Color(0.36f, 0.75f, 0.45f);
        [SerializeField] private Color _progress = new Color(0.98f, 0.8f, 0.3f);
        [Tooltip("Laid over a playing video while its controls show; alpha is how much it darkens.")]
        [SerializeField] private Color _videoDim = new Color(0f, 0f, 0f, 0.6f);
        [Tooltip("Round subtitle letters, so they read on any picture.")]
        [SerializeField] private Color _subtitleOutline = new Color(0f, 0f, 0f, 0.9f);

        [Header("Placement (metres)")]
        [SerializeField] private float _panelDistance = 2f;
        [SerializeField] private float _panelWidth = 2.2f;
        [SerializeField] private float _panelHeight = 1.35f;
        [SerializeField] private float _panelDrop = 0.15f;
        [Tooltip("While a video plays the panel fits the controls and drops this far below eye level.")]
        [SerializeField] private float _playbackPanelDrop = 0.75f;
        [Tooltip("While a video plays the controls come this close (m), in front of the picture's apparent depth: " +
            "stereo VR video often looks about an arm's length away, and controls behind it can't be focused on.")]
        [SerializeField] private float _playbackPanelDistance = 1f;
        [Tooltip("The room's floor, relative to the real floor: well below it, so a panel can be put low and the floor " +
            "still shows which way is down. Regenerate the main scene after changing it.")]
        [SerializeField] private float _floorHeight = -1f;
        [Tooltip("A panel's lowest edge never goes nearer the floor than this, however it's moved or sized.")]
        [SerializeField] private float _floorClearance = 0.05f;

        [Header("Sizes (degrees of visual angle)")]
        [SerializeField] private float _textCaption = 0.75f;
        [SerializeField] private float _textBody = 1f;
        [SerializeField] private float _textTitle = 1.7f;
        [SerializeField] private float _textDisplay = 4.5f;
        [SerializeField] private float _targetMin = 2f;
        [SerializeField] private float _spacing = 0.7f;
        [SerializeField] private float _posterWidth = 6.5f;
        [Tooltip("Subtitle text, at whatever distance the picture is.")]
        [SerializeField] private float _textSubtitle = 1.6f;
        [Tooltip("How far one thumbstick scroll step moves a list.")]
        [SerializeField] private float _scrollStep = 0.8f;

        [Tooltip("Icon button glyphs.")]
        [SerializeField] private float _iconSize = 1.5f;

        [Header("Icons")]
        [Tooltip("Material Icons Round (Apache-2.0); glyphs by codepoint, see Widgets/Icon.cs.")]
        [SerializeField] private Font? _iconFont;

        [Header("Motion (seconds)")]
        [SerializeField] private float _transition = 0.2f;
        [Tooltip("While a film plays, the controls hide after this long without input.")]
        [SerializeField] private float _controlsHideDelay = 5f;

        public Color Backdrop => _backdrop;
        public Color Floor => _floor;
        public Color Surface => _surface;
        public Color SurfaceRaised => _surfaceRaised;
        public Color Text => _text;
        public Color TextMuted => _textMuted;
        public Color Accent => _accent;
        public Color AccentText => _accentText;
        public Color Danger => _danger;
        public Color Watched => _watched;
        public Color Progress => _progress;
        public Color VideoDim => _videoDim;
        public Color SubtitleOutline => _subtitleOutline;

        public float PanelDistance => _panelDistance;
        public float PanelWidth => _panelWidth;
        public float PanelHeight => _panelHeight;

        /// <summary>How far below eye level the panel's centre sits (m).</summary>
        public float PanelDrop => _panelDrop;

        /// <summary>How far below eye level the panel's centre sits while a video plays (m).</summary>
        public float PlaybackPanelDrop => _playbackPanelDrop;

        public float PlaybackPanelDistance => _playbackPanelDistance;

        /// <summary>The room's floor, relative to the real floor (m).</summary>
        public float FloorHeight => _floorHeight;

        /// <summary>The nearest a panel's lowest edge comes to the floor (m).</summary>
        public float FloorClearance => _floorClearance;

        public float TextCaption => _textCaption;
        public float TextBody => _textBody;
        public float TextTitle => _textTitle;
        public float TextDisplay => _textDisplay;
        public float TargetMin => _targetMin;
        public float Spacing => _spacing;
        public float PosterWidth => _posterWidth;
        public float TextSubtitle => _textSubtitle;
        public float ScrollStep => _scrollStep;
        public float IconSize => _iconSize;
        public Font? IconFont => _iconFont;
        public float Transition => _transition;
        public float ControlsHideDelay => _controlsHideDelay;

        /// <summary>Canvas units (mm) for a size in degrees, seen at the panel's distance.</summary>
        public float Millimetres(float degrees) =>
            2f * _panelDistance * Mathf.Tan(degrees * 0.5f * Mathf.Deg2Rad) * 1000f;
    }
}
