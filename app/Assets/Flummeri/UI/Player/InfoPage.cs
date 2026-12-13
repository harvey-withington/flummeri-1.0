using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using Flummeri.UI.Localization;
using Flummeri.UI.Widgets;
using TMPro;
using UnityEngine;

namespace Flummeri.UI.Player
{
    /// <summary>What's playing and how: the file, its frame, what it's shown as, the decoders and how they're keeping up.</summary>
    internal sealed class InfoPage : IPlayerPage
    {
        private const float RefreshSeconds = 1f;

        // Longer file names lose their middle, so the page keeps one line per fact.
        private const int MaxFileNameLength = 64;

        private readonly PlaybackSession _session;
        private readonly PlaybackReporter _reporter;
        private readonly TextMeshProUGUI _text;
        private float _nextRefresh;

        public InfoPage(UiKit kit, Transform parent, PlaybackSession session, PlaybackReporter reporter)
        {
            _session = session;
            _reporter = reporter;
            Root = kit.Column("Info", parent);
            _text = kit.Text(Root, string.Empty, TextStyle.Muted);
        }

        public RectTransform Root { get; }

        public void Refresh()
        {
            // Reading the decoders crosses into Java: not every frame.
            if (Time.unscaledTime < _nextRefresh)
            {
                return;
            }

            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            var item = _session.Item;
            var decoders = _session.ReadDecoderInfo();
            var snapshot = _session.Snapshot;
            var unknown = Strings.Get("player.info.unknown");
            var ahead = snapshot.Buffered - snapshot.Position;

            var lines = new StringBuilder();
            Line(lines, "player.info.file", item.FileName is string file ? Shorten(file) : unknown);
            Line(lines, "player.info.frame", item.FrameWidth is int w && item.FrameHeight is int h ? $"{w} × {h}" : unknown);
            Line(lines, "player.info.shownAs", FormatText.Label(_session.Format.Format));
            Line(lines, "player.info.video", decoders.VideoFormat ?? unknown);
            if (_session.Stream.Conversion == Conversion.Video)
            {
                Line(lines, "player.info.converted", item.VideoCodec ?? unknown);
            }

            if (decoders.Hdr != HdrHandling.None)
            {
                Line(lines, "player.info.hdr", Strings.Get(decoders.Hdr == HdrHandling.ToneMapped
                    ? "player.info.hdr.toneMapped"
                    : "player.info.hdr.unconverted"));
            }

            Line(lines, "player.info.videoDecoder", decoders.VideoDecoder ?? unknown);
            Line(lines, "player.info.audio", decoders.AudioFormat ?? unknown);
            Line(lines, "player.info.audioDecoder", decoders.AudioDecoder ?? unknown);
            if (_session.Stream.Conversion == Conversion.Audio)
            {
                Line(lines, "player.info.audioConverted", AudioCodecList(item) ?? unknown);
            }

            Line(lines, "player.info.dropped", decoders.DroppedFrames.ToString(CultureInfo.CurrentCulture));
            Line(lines, "player.info.buffered", ahead.TotalSeconds > 0 ? ahead.TotalSeconds.ToString("0", CultureInfo.CurrentCulture) : "0");
            if (_reporter.LastError is Exception error)
            {
                Line(lines, "player.info.reportFailed", ErrorText.For(error, _session.ServerUrl));
            }

            _text.text = lines.ToString().TrimEnd();
        }

        private static string? AudioCodecList(MediaItem item)
        {
            var codecs = item.Streams
                .Where(s => s.Kind == ItemStreamKind.Audio && !s.IsExternal && s.Codec != null)
                .Select(s => s.Codec!.ToUpperInvariant())
                .Distinct()
                .ToList();
            return codecs.Count > 0 ? string.Join(", ", codecs) : null;
        }

        private static string Shorten(string text)
        {
            if (text.Length <= MaxFileNameLength)
            {
                return text;
            }

            var half = (MaxFileNameLength - 1) / 2;
            return text.Substring(0, half) + "…" + text.Substring(text.Length - half);
        }

        private static void Line(StringBuilder lines, string key, string value) => lines.AppendLine(Strings.Get(key, value));
    }
}
