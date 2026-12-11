using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class LibraryBrowserTests
    {
        private static readonly MediaLibrary Films = new MediaLibrary("lib-1", "Films", LibraryKind.Movies);

        private static LibraryBrowser Browser(FakeTransport transport) =>
            new LibraryBrowser(
                new JellyfinClient(
                    new Uri("http://jellyfin.test:8096"),
                    new ClientInfo("FLUMMERI", "Quest 3", "device-1", "0.1.0"),
                    transport,
                    new AuthSession("server-1", "user-1", "Viewer", "token-1")),
                Films);

        private static string Page(int total, int start, params string[] ids) =>
            "{\"Items\":[" + string.Join(",", ids.Select(id => $"{{\"Id\":\"{id}\",\"Name\":\"Film {id}\",\"Type\":\"Movie\"}}"))
            + $"],\"TotalRecordCount\":{total},\"StartIndex\":{start}}}";

        [Test]
        public async Task Loads_pages_in_order_until_the_end()
        {
            var transport = new FakeTransport().Reply(200, Page(3, 0, "a", "b")).Reply(200, Page(3, 2, "c"));
            var browser = Browser(transport);

            Assert.That(browser.HasMore, Is.True);
            await browser.LoadMoreAsync(CancellationToken.None);
            Assert.That(browser.HasMore, Is.True);
            await browser.LoadMoreAsync(CancellationToken.None);

            Assert.That(browser.Items.Select(i => i.Id), Is.EqualTo(new[] { "a", "b", "c" }));
            Assert.That(browser.TotalCount, Is.EqualTo(3));
            Assert.That(browser.HasMore, Is.False);
            Assert.That(FakeTransport.QueryOf(transport.Last)["StartIndex"], Is.EqualTo("2"));
        }

        [Test]
        public async Task Defaults_to_newest_added_first()
        {
            var transport = new FakeTransport().Reply(200, Page(0, 0));
            await Browser(transport).LoadMoreAsync(CancellationToken.None);

            var query = FakeTransport.QueryOf(transport.Last);
            Assert.That(query["SortBy"], Is.EqualTo("DateCreated,SortName"));
            Assert.That(query["SortOrder"], Does.StartWith("Descending"));
            Assert.That(query["ParentId"], Is.EqualTo("lib-1"));
        }

        [Test]
        public async Task An_item_repeated_on_the_next_page_appears_once()
        {
            var transport = new FakeTransport().Reply(200, Page(4, 0, "a", "b")).Reply(200, Page(4, 2, "b", "c"));
            var browser = Browser(transport);

            await browser.LoadMoreAsync(CancellationToken.None);
            var added = await browser.LoadMoreAsync(CancellationToken.None);

            Assert.That(added.Select(i => i.Id), Is.EqualTo(new[] { "c" }));
            Assert.That(browser.Items.Select(i => i.Id), Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public async Task An_empty_page_ends_the_listing_even_if_the_total_says_otherwise()
        {
            var transport = new FakeTransport().Reply(200, Page(10, 0));
            var browser = Browser(transport);

            await browser.LoadMoreAsync(CancellationToken.None);

            Assert.That(browser.HasMore, Is.False);
            Assert.That(await browser.LoadMoreAsync(CancellationToken.None), Is.Empty);
            Assert.That(transport.Sent, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task A_failed_page_can_be_retried()
        {
            var transport = new FakeTransport().Reply(500, "").Reply(200, Page(1, 0, "a"));
            var browser = Browser(transport);

            Assert.ThrowsAsync<JellyfinException>(() => browser.LoadMoreAsync(CancellationToken.None));
            Assert.That(browser.IsLoading, Is.False);
            await browser.LoadMoreAsync(CancellationToken.None);

            Assert.That(browser.Items.Select(i => i.Id), Is.EqualTo(new[] { "a" }));
            Assert.That(FakeTransport.QueryOf(transport.Last)["StartIndex"], Is.EqualTo("0"));
        }

        [Test]
        public void The_default_library_is_the_first_movies_library()
        {
            var shows = new MediaLibrary("lib-0", "Series", LibraryKind.TvShows);

            Assert.That(DefaultLibrary.Choose(new[] { shows, Films }), Is.EqualTo(Films));
            Assert.That(DefaultLibrary.Choose(new[] { shows }), Is.EqualTo(shows));
            Assert.That(DefaultLibrary.Choose(Array.Empty<MediaLibrary>()), Is.Null);
        }
    }
}
