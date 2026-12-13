using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// A film's subtitles as SubRip (SRT), which Jellyfin makes from any text
    /// subtitles (SRT, ASS, WebVTT, embedded or beside the file), read into cues
    /// in time order. Styling beyond italic, bold and underline is dropped (ASS
    /// overrides such as {\an8}, font tags), and so are cues that can't be read.
    /// </summary>
    public sealed class SubtitleTrack
    {
        private static readonly Regex Timing = new Regex(
            @"^\s*(\d+):(\d{1,2}):(\d{1,2})[,.](\d{1,3})\s*-->\s*(\d+):(\d{1,2}):(\d{1,2})[,.](\d{1,3})",
            RegexOptions.CultureInvariant);

        private static readonly Regex AssOverride = new Regex(@"\{\\[^}]*\}", RegexOptions.CultureInvariant);
        private static readonly Regex Tag = new Regex(@"</?([a-zA-Z]+)[^>]*>", RegexOptions.CultureInvariant);

        private readonly SubtitleCue[] _cues;
        private readonly TimeSpan[] _longestEndSoFar; // for finding cues that overlap

        private SubtitleTrack(SubtitleCue[] cues)
        {
            _cues = cues;
            _longestEndSoFar = new TimeSpan[cues.Length];
            var end = TimeSpan.Zero;
            for (var i = 0; i < cues.Length; i++)
            {
                end = cues[i].End > end ? cues[i].End : end;
                _longestEndSoFar[i] = end;
            }
        }

        public static readonly SubtitleTrack Empty = new SubtitleTrack(Array.Empty<SubtitleCue>());

        public IReadOnlyList<SubtitleCue> Cues => _cues;

        public static SubtitleTrack ParseSrt(string srt)
        {
            var cues = new List<SubtitleCue>();
            var lines = srt.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var timing = Timing.Match(lines[i]);
                if (!timing.Success)
                {
                    continue;
                }

                var text = new List<string>();
                while (i + 1 < lines.Length && lines[i + 1].Trim().Length > 0)
                {
                    text.Add(Clean(lines[++i]));
                }

                var start = TimeOf(timing, 1);
                var end = TimeOf(timing, 5);
                var joined = string.Join("\n", text.Where(t => t.Length > 0));
                if (end > start && joined.Length > 0)
                {
                    cues.Add(new SubtitleCue(start, end, joined));
                }
            }

            return new SubtitleTrack(cues.OrderBy(c => c.Start).ToArray());
        }

        /// <summary>What shows at <paramref name="position"/>: every cue on then, in order, or null for none.</summary>
        public string? TextAt(TimeSpan position)
        {
            // The last cue starting at or before the position, then back while earlier ones may still be showing.
            int low = 0, high = _cues.Length - 1, last = -1;
            while (low <= high)
            {
                var middle = (low + high) / 2;
                if (_cues[middle].Start <= position)
                {
                    last = middle;
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            List<string>? showing = null;
            for (var i = last; i >= 0 && _longestEndSoFar[i] > position; i--)
            {
                if (_cues[i].End > position)
                {
                    (showing ??= new List<string>()).Insert(0, _cues[i].Text);
                }
            }

            return showing == null ? null : string.Join("\n", showing);
        }

        private static TimeSpan TimeOf(Match match, int group)
        {
            int Part(int offset) => int.Parse(match.Groups[group + offset].Value, CultureInfo.InvariantCulture);
            var fraction = match.Groups[group + 3].Value.PadRight(3, '0');
            return new TimeSpan(0, Part(0), Part(1), Part(2), int.Parse(fraction, CultureInfo.InvariantCulture));
        }

        // Keeps <i>, <b> and <u> (TextMesh Pro draws them); drops other tags and ASS overrides.
        private static string Clean(string line)
        {
            var text = AssOverride.Replace(line, string.Empty).Replace("\\N", "\n").Replace("\\n", "\n");
            text = Tag.Replace(text, tag =>
            {
                var name = tag.Groups[1].Value.ToLowerInvariant();
                return name == "i" || name == "b" || name == "u" ? (tag.Value.StartsWith("</") ? $"</{name}>" : $"<{name}>") : string.Empty;
            });
            return text.Trim();
        }
    }
}
