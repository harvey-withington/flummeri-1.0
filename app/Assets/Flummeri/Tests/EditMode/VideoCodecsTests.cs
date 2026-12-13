using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class VideoCodecsTests
    {
        // What a Quest 3's decoders take, near enough: no MPEG-2.
        private static readonly string[] Quest = { "video/avc", "video/hevc", "video/av01", "video/x-vnd.on2.vp9", "video/x-vnd.on2.vp8", "video/mp4v-es", "video/3gpp" };

        private static MediaItem WithCodec(string? codec) => new MediaItem { Id = "v1", VideoCodec = codec };

        [Test]
        public void Video_the_headset_decodes_plays_as_it_is()
        {
            Assert.That(VideoCodecs.NeedsConverting(WithCodec("h264"), Quest), Is.False);
            Assert.That(VideoCodecs.NeedsConverting(WithCodec("HEVC"), Quest), Is.False);
            Assert.That(VideoCodecs.NeedsConverting(WithCodec(null), Quest), Is.False, "Unreported codecs are tried as they are.");
        }

        [Test]
        public void Mpeg2_and_codecs_android_has_no_type_for_are_converted()
        {
            Assert.That(VideoCodecs.NeedsConverting(WithCodec("mpeg2video"), Quest), Is.True);
            Assert.That(VideoCodecs.NeedsConverting(WithCodec("vc1"), Quest), Is.True);
            Assert.That(VideoCodecs.NeedsConverting(WithCodec("mpeg2video"), new[] { "video/mpeg2" }), Is.False, "A headset with the decoder plays it.");
        }

        [Test]
        public async Task A_conversion_asks_the_server_for_hls_h264_and_plays_its_url()
        {
            var transport = new FakeTransport()
                .Reply(200, "{\"MediaSources\":[{\"Id\":\"v1\",\"TranscodingUrl\":\"/videos/v1/master.m3u8?PlaySessionId=p1\"}],\"PlaySessionId\":\"p1\"}");
            var client = new JellyfinClient(
                new System.Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));

            var stream = await client.StartConversionAsync("v1", Conversion.Video, null, CancellationToken.None);

            Assert.That(stream.Url.AbsoluteUri, Is.EqualTo("http://jellyfin.test:8096/videos/v1/master.m3u8?PlaySessionId=p1"));
            Assert.That(stream.PlaySessionId, Is.EqualTo("p1"));
            Assert.That(transport.Sent[0].Uri.AbsolutePath, Is.EqualTo("/Items/v1/PlaybackInfo"));
            Assert.That(transport.Sent[0].JsonBody, Does.Contain("\"EnableDirectPlay\":false").And.Contain("\"Protocol\":\"hls\"").And.Contain("\"VideoCodec\":\"h264\""));
        }

        [Test]
        public void A_server_that_wont_convert_says_why()
        {
            var transport = new FakeTransport().Reply(200, "{\"MediaSources\":[],\"ErrorCode\":\"NotAllowed\"}");
            var client = new JellyfinClient(
                new System.Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));

            var error = Assert.ThrowsAsync<JellyfinException>(() => client.StartConversionAsync("v1", Conversion.Video, null, CancellationToken.None));
            Assert.That(error!.Message, Does.Contain("NotAllowed"));
        }
    }
}
