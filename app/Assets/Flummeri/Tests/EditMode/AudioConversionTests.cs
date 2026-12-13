using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class AudioConversionTests
    {
        // What a Quest 3's decoders take, near enough: no DTS, no TrueHD.
        private static readonly string[] QuestAudio = { "audio/mp4a-latm", "audio/ac3", "audio/eac3", "audio/ac4", "audio/mpeg", "audio/flac", "audio/opus", "audio/vorbis" };
        private static readonly string[] QuestVideo = { "video/avc", "video/hevc", "video/av01" };

        private static MediaItem WithAudio(params string?[] codecs) => new MediaItem
        {
            Id = "film",
            VideoCodec = "hevc",
            Streams = codecs.Select((codec, i) => new ItemStream(ItemStreamKind.Audio, i + 1, codec, "eng", null, i == 0, false, false, false)).ToArray(),
        };

        [Test]
        public void A_film_with_one_track_the_headset_decodes_plays_as_it_is()
        {
            Assert.That(Conversions.For(WithAudio("truehd", "eac3"), QuestVideo, QuestAudio), Is.EqualTo(Conversion.None), "The player picks the E-AC-3 track.");
            Assert.That(Conversions.For(WithAudio("pcm_s16le"), QuestVideo, QuestAudio), Is.EqualTo(Conversion.None));
            Assert.That(Conversions.For(WithAudio("someNewCodec"), QuestVideo, QuestAudio), Is.EqualTo(Conversion.None), "Unknown codecs are tried as they are.");
            Assert.That(Conversions.For(WithAudio(), QuestVideo, QuestAudio), Is.EqualTo(Conversion.None), "No audio: nothing to convert.");
        }

        [Test]
        public void A_film_with_only_dts_or_truehd_has_its_audio_converted()
        {
            Assert.That(Conversions.For(WithAudio("dts"), QuestVideo, QuestAudio), Is.EqualTo(Conversion.Audio));
            Assert.That(Conversions.For(WithAudio("truehd", "dts"), QuestVideo, QuestAudio), Is.EqualTo(Conversion.Audio));
        }

        [Test]
        public void Video_the_headset_cant_decode_wins_over_audio()
        {
            var film = WithAudio("dts") with { VideoCodec = "mpeg2video" };
            Assert.That(Conversions.For(film, QuestVideo, QuestAudio), Is.EqualTo(Conversion.Video));
        }

        [Test]
        public void The_track_converted_is_in_the_users_language_else_the_default()
        {
            var film = WithAudio("truehd", "dts") with
            {
                Streams = new[]
                {
                    new ItemStream(ItemStreamKind.Audio, 1, "truehd", "eng", null, true, false, false, false),
                    new ItemStream(ItemStreamKind.Audio, 2, "dts", "fre", null, false, false, false, false),
                },
            };

            Assert.That(AudioCodecs.TrackToConvert(film, "FRE"), Is.EqualTo(2));
            Assert.That(AudioCodecs.TrackToConvert(film, "ger"), Is.EqualTo(1), "No German: the default.");
            Assert.That(AudioCodecs.TrackToConvert(film, null), Is.EqualTo(1));
            Assert.That(AudioCodecs.TrackToConvert(WithAudio(), "eng"), Is.Null);
        }

        [Test]
        public async Task An_audio_conversion_copies_the_video_and_converts_the_chosen_track()
        {
            var transport = new FakeTransport()
                .Reply(200, "{\"MediaSources\":[{\"Id\":\"v1\",\"TranscodingUrl\":\"/videos/v1/master.m3u8?PlaySessionId=p2\"}],\"PlaySessionId\":\"p2\"}");
            var client = new JellyfinClient(
                new System.Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));

            await client.StartConversionAsync("v1", Conversion.Audio, 2, CancellationToken.None);

            Assert.That(transport.Last.JsonBody, Does.Contain("\"AllowVideoStreamCopy\":true")
                .And.Contain("\"AudioStreamIndex\":2")
                .And.Contain("\"VideoCodec\":\"hevc,h264,av1,vp9\"")
                .And.Contain("\"Container\":\"mp4\""));
        }
    }
}
