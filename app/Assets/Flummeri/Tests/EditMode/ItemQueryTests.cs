using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using NUnit.Framework;

namespace Flummeri.Core.Tests
{
    public sealed class ItemQueryTests
    {
        private static readonly MediaLibrary Movies = new MediaLibrary("lib-1", "Movies", LibraryKind.Movies);

        private static async Task<System.Collections.Generic.IReadOnlyDictionary<string, string>> SentQuery(ItemQuery query)
        {
            var transport = new FakeTransport().Reply(200, "{\"Items\":[],\"TotalRecordCount\":0,\"StartIndex\":0}");
            var client = new JellyfinClient(
                new System.Uri("http://jellyfin.test:8096"),
                new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
                transport,
                new AuthSession("s", "user-1", "Viewer", "t"));
            await client.GetItemsAsync(query, CancellationToken.None);
            return FakeTransport.QueryOf(transport.Last);
        }

        [Test]
        public async Task Movies_library_lists_films_newest_first_by_default()
        {
            var query = await SentQuery(ItemQuery.ForLibrary(Movies));

            Assert.That(query["userId"], Is.EqualTo("user-1"));
            Assert.That(query["ParentId"], Is.EqualTo("lib-1"));
            Assert.That(query["IncludeItemTypes"], Is.EqualTo("Movie"));
            Assert.That(query["Recursive"], Is.EqualTo("true"));
            Assert.That(query["SortBy"], Is.EqualTo("DateCreated,SortName"));
            Assert.That(query["SortOrder"], Is.EqualTo("Descending,Ascending"));
            Assert.That(query["Fields"], Does.Contain("Path"));
            Assert.That(query["StartIndex"], Is.EqualTo("0"));
            Assert.That(query["Limit"], Is.EqualTo("60"));
        }

        [Test]
        public async Task Title_sort_runs_a_to_z()
        {
            var query = await SentQuery(ItemQuery.ForLibrary(Movies).WithSort(LibrarySort.Title));

            Assert.That(query["SortBy"], Is.EqualTo("SortName"));
            Assert.That(query["SortOrder"], Is.EqualTo("Ascending"));
        }

        [Test]
        public async Task Release_date_sort_breaks_ties_by_year_then_title()
        {
            var query = await SentQuery(ItemQuery.ForLibrary(Movies).WithSort(LibrarySort.ReleaseDate));

            Assert.That(query["SortBy"], Is.EqualTo("PremiereDate,ProductionYear,SortName"));
            Assert.That(query["SortOrder"], Is.EqualTo("Descending,Ascending,Ascending"));
        }

        [Test]
        public async Task Unwatched_and_genre_filters()
        {
            var query = await SentQuery(ItemQuery.ForLibrary(Movies) with
            {
                UnwatchedOnly = true,
                Genres = new[] { "Drama", "Science Fiction" },
            });

            Assert.That(query["IsPlayed"], Is.EqualTo("false"));
            Assert.That(query["Genres"], Is.EqualTo("Drama|Science Fiction"));
        }

        [Test]
        public void Next_page_starts_after_the_current_one()
        {
            var first = ItemQuery.ForLibrary(Movies);
            var page = new ItemPage(new MediaItem[60], 200, 0);

            Assert.That(first.NextPage(page).StartIndex, Is.EqualTo(60));
        }

        [Test]
        public void Changing_sort_goes_back_to_the_first_page()
        {
            var query = ItemQuery.ForLibrary(Movies) with { StartIndex = 120 };

            Assert.That(query.WithSort(LibrarySort.Rating).StartIndex, Is.EqualTo(0));
        }

        [Test]
        public void Shows_library_lists_series()
        {
            var shows = ItemQuery.ForLibrary(new MediaLibrary("lib-2", "Shows", LibraryKind.TvShows));

            Assert.That(shows.Kinds, Is.EqualTo(new[] { ItemKind.Series }));
        }
    }
}
