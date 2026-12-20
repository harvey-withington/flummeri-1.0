using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Playback;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class JellyfinClientTests
    {
        private static readonly Uri Server = new Uri("http://jellyfin.test:8096");
        private static readonly ClientInfo Client = new ClientInfo("FLUMMERI", "Quest 3", "device-1", "0.1.0");
        private static readonly AuthSession Session = new AuthSession("server-1", "user-1", "Viewer", "token-1");

        [Test]
        public void Authorization_header_without_a_token()
        {
            Assert.That(
                AuthorizationHeader.Build(Client, null),
                Is.EqualTo("MediaBrowser Client=\"FLUMMERI\", Device=\"Quest%203\", DeviceId=\"device-1\", Version=\"0.1.0\""));
        }

        [Test]
        public void Authorization_header_with_a_token()
        {
            Assert.That(AuthorizationHeader.Build(Client, "abc"), Does.EndWith(", Token=\"abc\""));
        }

        [Test]
        public async Task Reads_public_server_info()
        {
            var transport = new FakeTransport()
                .Reply(200, "{\"ServerName\":\"Home\",\"Version\":\"12.4.0\",\"Id\":\"abc\",\"StartupWizardCompleted\":true}");

            var info = await new JellyfinClient(Server, Client, transport).GetServerInfoAsync(CancellationToken.None);

            Assert.That(info, Is.EqualTo(new ServerInfo("abc", "Home", "12.4.0")));
            Assert.That(transport.Last.Uri.AbsolutePath, Is.EqualTo("/System/Info/Public"));
        }

        [Test]
        public async Task Password_sign_in_returns_a_session_and_sends_the_trimmed_name()
        {
            var transport = new FakeTransport().Reply(
                200,
                "{\"User\":{\"Name\":\"Viewer\",\"Id\":\"user-1\"},\"AccessToken\":\"token-1\",\"ServerId\":\"server-1\"}");

            var session = await new JellyfinClient(Server, Client, transport)
                .AuthenticateByNameAsync(" Viewer ", "pw", CancellationToken.None);

            Assert.That(session, Is.EqualTo(Session));
            Assert.That(transport.Last.Verb, Is.EqualTo(HttpVerb.Post));
            Assert.That(transport.Last.JsonBody, Is.EqualTo("{\"Username\":\"Viewer\",\"Pw\":\"pw\"}"));
        }

        [Test]
        public async Task Lists_the_users_on_the_servers_sign_in_screen()
        {
            var transport = new FakeTransport().Reply(
                200, "[{\"Name\":\"Viewer\",\"Id\":\"user-1\",\"HasPassword\":true},{\"Name\":\"Kids\",\"Id\":\"user-2\",\"HasPassword\":false},{\"Id\":\"user-3\"}]");

            var users = await new JellyfinClient(Server, Client, transport).GetPublicUsersAsync(CancellationToken.None);

            Assert.That(users, Is.EqualTo(new[] { new PublicUser("user-1", "Viewer", true), new PublicUser("user-2", "Kids", false) }));
            Assert.That(transport.Last.Uri.AbsolutePath, Is.EqualTo("/Users/Public"));
        }

        [Test]
        public async Task Signing_out_ends_the_session_on_the_server()
        {
            var transport = new FakeTransport().Reply(204, string.Empty);

            await new JellyfinClient(Server, Client, transport, Session).SignOutAsync(CancellationToken.None);

            Assert.That(transport.Last.Verb, Is.EqualTo(HttpVerb.Post));
            Assert.That(transport.Last.Uri.AbsolutePath, Is.EqualTo("/Sessions/Logout"));
            Assert.That(transport.Last.Headers[AuthorizationHeader.Name], Does.Contain("Token=\"token-1\""));
        }

        [Test]
        public void Another_address_keeps_the_user()
        {
            var away = new JellyfinClient(Server, Client, new FakeTransport(), Session).AtAddress(new Uri("http://box.tailnet.test:8096"));

            Assert.That(away.Session, Is.EqualTo(Session));
            Assert.That(away.ServerUrl.Host, Is.EqualTo("box.tailnet.test"));
        }

        [Test]
        public async Task Signed_in_requests_send_the_token()
        {
            var transport = new FakeTransport().Reply(200, "{\"Items\":[],\"TotalRecordCount\":0,\"StartIndex\":0}");

            await new JellyfinClient(Server, Client, transport, Session).GetLibrariesAsync(CancellationToken.None);

            Assert.That(transport.Last.Headers[AuthorizationHeader.Name], Does.Contain("Token=\"token-1\""));
        }

        [Test]
        public async Task Reads_the_users_audio_language()
        {
            var transport = new FakeTransport().Reply(
                200, "{\"Id\":\"user-1\",\"Configuration\":{\"AudioLanguagePreference\":\"eng\"}}");

            var preferences = await new JellyfinClient(Server, Client, transport, Session)
                .GetPlaybackPreferencesAsync(CancellationToken.None);

            Assert.That(preferences.AudioLanguage, Is.EqualTo("eng"));
            Assert.That(transport.Last.Uri.AbsolutePath, Is.EqualTo("/Users/user-1"));
        }

        [TestCase("{\"Id\":\"user-1\",\"Configuration\":{\"AudioLanguagePreference\":\"\"}}")]
        [TestCase("{\"Id\":\"user-1\",\"Configuration\":{}}")]
        [TestCase("{\"Id\":\"user-1\"}")]
        public async Task No_audio_language_when_the_user_has_not_chosen(string body)
        {
            var transport = new FakeTransport().Reply(200, body);

            var preferences = await new JellyfinClient(Server, Client, transport, Session)
                .GetPlaybackPreferencesAsync(CancellationToken.None);

            Assert.That(preferences, Is.EqualTo(PlaybackPreferences.None));
        }

        [Test]
        public async Task Maps_libraries_by_collection_type()
        {
            var transport = new FakeTransport().Reply(
                200,
                "{\"Items\":[" +
                "{\"Id\":\"m\",\"Name\":\"Movies\",\"CollectionType\":\"movies\",\"Type\":\"CollectionFolder\"}," +
                "{\"Id\":\"s\",\"Name\":\"Shows\",\"CollectionType\":\"tvshows\",\"Type\":\"CollectionFolder\"}," +
                "{\"Id\":\"v\",\"Name\":\"VR\",\"Type\":\"CollectionFolder\"}]," +
                "\"TotalRecordCount\":3,\"StartIndex\":0}");

            var libraries = await new JellyfinClient(Server, Client, transport, Session).GetLibrariesAsync(CancellationToken.None);

            Assert.That(libraries, Is.EqualTo(new[]
            {
                new MediaLibrary("m", "Movies", LibraryKind.Movies),
                new MediaLibrary("s", "Shows", LibraryKind.TvShows),
                new MediaLibrary("v", "VR", LibraryKind.Mixed),
            }));
        }

        [Test]
        public async Task Maps_an_item_page()
        {
            var transport = new FakeTransport().Reply(
                200,
                "{\"Items\":[{\"Id\":\"i1\",\"Name\":\"Film\",\"Type\":\"Movie\",\"ProductionYear\":2010," +
                "\"DateCreated\":\"2026-11-30T10:00:00.0000000Z\",\"CommunityRating\":7.5,\"RunTimeTicks\":72000000000," +
                "\"Path\":\"T:\\\\Media\\\\Movies\\\\Film (2010)\\\\Film.3D.HSBS.mkv\",\"ImageTags\":{\"Primary\":\"tag1\"}," +
                "\"Genres\":[\"Drama\"],\"UserData\":{\"Played\":false,\"PlaybackPositionTicks\":6000000000," +
                "\"PlayedPercentage\":8.3,\"IsFavorite\":true,\"PlayCount\":0,\"Key\":\"k\",\"ItemId\":\"i1\"}}]," +
                "\"TotalRecordCount\":61,\"StartIndex\":0}");

            var page = await new JellyfinClient(Server, Client, transport, Session)
                .GetItemsAsync(new ItemQuery { ParentId = "m" }, CancellationToken.None);

            var item = page.Items[0];
            Assert.That(item.Kind, Is.EqualTo(ItemKind.Movie));
            Assert.That(item.FileName, Is.EqualTo("Film.3D.HSBS.mkv"));
            Assert.That(item.PrimaryImageTag, Is.EqualTo("tag1"));
            Assert.That(item.RunTime, Is.EqualTo(TimeSpan.FromHours(2)));
            Assert.That(item.DateAdded, Is.EqualTo(new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero)));
            Assert.That(item.WatchState.IsResumable, Is.True);
            Assert.That(item.WatchState.Position, Is.EqualTo(TimeSpan.FromMinutes(10)));
            Assert.That(item.Genres, Is.EqualTo(new[] { "Drama" }));
            Assert.That(page.HasMore, Is.True);
            Assert.That(page.NextStartIndex, Is.EqualTo(1));
        }

        [Test]
        public void Unknown_item_types_map_to_unknown()
        {
            var transport = new FakeTransport().Reply(
                200, "{\"Items\":[{\"Id\":\"x\",\"Type\":\"SomethingNew\"}],\"TotalRecordCount\":1,\"StartIndex\":0}");

            var page = new JellyfinClient(Server, Client, transport, Session)
                .GetItemsAsync(new ItemQuery(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(page.Items[0].Kind, Is.EqualTo(ItemKind.Unknown));
        }

        [TestCase(401, JellyfinErrorKind.Unauthorized)]
        [TestCase(403, JellyfinErrorKind.Unauthorized)]
        [TestCase(404, JellyfinErrorKind.NotFound)]
        [TestCase(500, JellyfinErrorKind.Server)]
        public void Maps_http_errors(int status, JellyfinErrorKind kind)
        {
            var transport = new FakeTransport().Reply(status, "");

            var error = Assert.ThrowsAsync<JellyfinException>(
                () => new JellyfinClient(Server, Client, transport).GetServerInfoAsync(CancellationToken.None));

            Assert.That(error!.Kind, Is.EqualTo(kind));
            Assert.That(error.StatusCode, Is.EqualTo(status));
        }

        [Test]
        public void Maps_a_dropped_connection_to_a_network_error()
        {
            var transport = new FakeTransport().Fail(new System.IO.IOException("connection reset"));

            var error = Assert.ThrowsAsync<JellyfinException>(
                () => new JellyfinClient(Server, Client, transport).GetServerInfoAsync(CancellationToken.None));

            Assert.That(error!.Kind, Is.EqualTo(JellyfinErrorKind.Network));
        }

        [Test]
        public void Maps_unreadable_json_to_an_invalid_response()
        {
            var transport = new FakeTransport().Reply(200, "<html>proxy login</html>");

            var error = Assert.ThrowsAsync<JellyfinException>(
                () => new JellyfinClient(Server, Client, transport).GetServerInfoAsync(CancellationToken.None));

            Assert.That(error!.Kind, Is.EqualTo(JellyfinErrorKind.InvalidResponse));
        }

        [Test]
        public void Library_calls_need_a_session()
        {
            Assert.ThrowsAsync<InvalidOperationException>(
                () => new JellyfinClient(Server, Client, new FakeTransport()).GetLibrariesAsync(CancellationToken.None));
        }

        [Test]
        public void Poster_url_asks_for_the_drawn_height_and_carries_the_tag()
        {
            var url = new JellyfinClient(new Uri("http://jellyfin.test:8096/jf/"), Client, new FakeTransport())
                .GetPrimaryImageUrl("item 1", "tag1", 480);

            Assert.That(
                url.AbsoluteUri,
                Is.EqualTo("http://jellyfin.test:8096/jf/Items/item%201/Images/Primary?fillHeight=480&quality=90&tag=tag1"));
        }

        [Test]
        public async Task Reads_one_item_with_its_frame_size_and_file_name()
        {
            var transport = new FakeTransport().Reply(
                200,
                "{\"Id\":\"v1\",\"Name\":\"Clip\",\"Type\":\"Video\",\"Path\":\"D:\\\\Media\\\\clip_180_LR.mp4\",\"Width\":8192,\"Height\":4096}");

            var item = await new JellyfinClient(Server, Client, transport, Session).GetItemAsync("v1", CancellationToken.None);

            Assert.That(item.FileName, Is.EqualTo("clip_180_LR.mp4"));
            Assert.That((item.FrameWidth, item.FrameHeight), Is.EqualTo((8192, 4096)));
            Assert.That(transport.Last.Uri.AbsolutePath, Is.EqualTo("/Items/v1"));
            Assert.That(FakeTransport.QueryOf(transport.Last)["userId"], Is.EqualTo("user-1"));
            Assert.That(item.IsHdr, Is.False);
        }

        [Test]
        public async Task An_item_is_hdr_when_its_video_stream_is()
        {
            var transport = new FakeTransport().Reply(
                200,
                "{\"Id\":\"v1\",\"Type\":\"Movie\",\"MediaStreams\":[{\"Type\":\"Audio\"},{\"Type\":\"Video\",\"VideoRange\":\"HDR\"}]}");

            var item = await new JellyfinClient(Server, Client, transport, Session).GetItemAsync("v1", CancellationToken.None);

            Assert.That(item.IsHdr, Is.True);
        }

        [Test]
        public void Direct_stream_url_serves_the_original_file_and_headers_carry_the_token()
        {
            var client = new JellyfinClient(Server, Client, new FakeTransport(), Session);

            Assert.That(
                client.GetDirectStreamUrl("v1").AbsoluteUri,
                Is.EqualTo("http://jellyfin.test:8096/Videos/v1/stream?static=true&mediaSourceId=v1&deviceId=device-1"));
            Assert.That(client.StreamHeaders()[AuthorizationHeader.Name], Does.EndWith("Token=\"token-1\""));
        }
    }
}
