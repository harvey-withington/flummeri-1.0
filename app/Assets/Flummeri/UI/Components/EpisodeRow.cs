using System;
using System.Threading;
using Flummeri.Core.Library;
using Flummeri.Platform;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Components
{
    /// <summary>
    /// One episode in a season's list: its still (with the Watched badge or
    /// resume bar), number and name, running time and plot. The whole row
    /// plays it.
    /// </summary>
    public sealed class EpisodeRow
    {
        public const float StillAspect = 16f / 9f;

        private readonly ItemImage _still;

        public EpisodeRow(UiKit kit, Transform parent, MediaItem episode, Action<MediaItem> onPlay)
        {
            var theme = kit.Theme;
            var gap = kit.Mm(theme.Spacing);
            Root = kit.Row("Episode " + episode.Id, parent, gap * 1.5f);
            var layout = Root.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.padding = new RectOffset((int)gap, (int)gap, (int)gap, (int)gap);

            var stillWidth = kit.Mm(theme.PosterWidth) * 1.6f;
            var stillHolder = UiKit.Node("Still", Root);
            UiKit.SetPreferredWidth(stillHolder, stillWidth);
            var stillColumn = stillHolder.gameObject.AddComponent<VerticalLayoutGroup>();
            stillColumn.childControlWidth = stillColumn.childControlHeight = true;
            stillColumn.childForceExpandWidth = true;
            stillColumn.childForceExpandHeight = false;
            _still = new ItemImage(kit, stillHolder, episode, StillAspect, stillWidth / StillAspect);

            var text = kit.Column("Text", Root, gap: gap * 0.4f);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            kit.Text(text, Title(episode), TextStyle.Title).maxVisibleLines = 2;
            var details = Details(episode);
            if (details.Length > 0)
            {
                kit.Text(text, details, TextStyle.Caption);
            }

            if (episode.Overview != null)
            {
                kit.Text(text, episode.Overview, TextStyle.Muted).maxVisibleLines = 3;
            }

            // The whole row is the target, lit under the ray; a drag scrolls the list.
            var background = Root.gameObject.AddComponent<Image>();
            background.color = Color.white;
            var button = Root.gameObject.AddComponent<Button>();
            button.colors = kit.ButtonColours(theme.Surface);
            button.onClick.AddListener(() => onPlay(episode));
        }

        public RectTransform Root { get; }

        /// <summary>Loads and shows the episode's still, held till the row goes (a season is short).</summary>
        public void ShowStill(PosterImageLoader loader, Uri url, CancellationToken lifetime) =>
            _still.Show(loader, url, lifetime);

        private static string Title(MediaItem episode) =>
            episode.IndexNumber is int number ? Strings.Get("episode.title", number, episode.Name) : episode.Name;

        // Running time, and where the user is in it.
        private static string Details(MediaItem episode)
        {
            var minutes = episode.RunTime is TimeSpan run ? Strings.Get("episode.minutes", Math.Max(1, (int)Math.Round(run.TotalMinutes))) : null;
            var state = episode.WatchState.Played ? Strings.Get("poster.watched")
                : episode.WatchState.IsResumable ? Strings.Get("episode.inProgress")
                : null;
            return minutes != null && state != null ? Strings.Get("episode.details", minutes, state) : minutes ?? state ?? string.Empty;
        }
    }
}
