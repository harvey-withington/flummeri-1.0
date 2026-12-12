using System.Collections.Generic;
using System.Linq;
using Flummeri.Core.Playback;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Player
{
    /// <summary>The film's audio tracks; rebuilt when the player's list changes.</summary>
    internal sealed class AudioPage : IPlayerPage
    {
        private const int TracksPerRow = 3;

        private readonly UiKit _kit;
        private readonly PlaybackSession _session;
        private string _shown = string.Empty;

        public AudioPage(UiKit kit, Transform parent, PlaybackSession session)
        {
            _kit = kit;
            _session = session;
            Root = kit.Column("Audio", parent);
        }

        public RectTransform Root { get; }

        public void Refresh()
        {
            var tracks = _session.Snapshot.AudioTracks;
            var shown = string.Join("|", tracks.Select(t => t.Id + (t.Selected ? "*" : string.Empty)));
            if (shown == _shown && Root.childCount > 0)
            {
                return;
            }

            _shown = shown;
            // Out of the layout at once: Destroy only happens at the end of the frame.
            for (var i = Root.childCount - 1; i >= 0; i--)
            {
                var child = Root.GetChild(i);
                child.SetParent(null, false);
                Object.Destroy(child.gameObject);
            }

            Build(tracks);
        }

        private void Build(IReadOnlyList<AudioTrack> tracks)
        {
            if (tracks.Count == 0)
            {
                _kit.Text(Root, Strings.Get("player.audio.none"), TextStyle.Caption);
                return;
            }

            // A few to a row, each row filled evenly, so a film with many tracks stays inside the panel.
            Transform? row = null;
            for (var i = 0; i < tracks.Count; i++)
            {
                if (i % TracksPerRow == 0)
                {
                    row = _kit.Row("Tracks", Root);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
                }

                var track = tracks[i];
                var label = string.IsNullOrEmpty(track.Label) ? track.Id : track.Label;
                var id = track.Id;
                var button = _kit.Button(row!, label, () => _session.SelectAudio(id));
                button.interactable = !track.Selected;
                UiKit.SetPreferredWidth(button, 0f);
                button.GetComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }
    }
}
