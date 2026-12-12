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

        private static JellyfinClient ClientFor(FakeTransport transport) => new JellyfinClient(
            new System.Uri("http://jellyfin.test:8096"),
            new ClientInfo("FLUMMERI", "Quest 3", "d", "0.1.0"),
            transport,
            new AuthSession("s", "user-1", "Viewer", "t"));

        private static async Task<System.Collections.Generic.IReadOnlyDictionary<string, string>> SentQuery(ItemQuery query)
        {
            var transport = new FakeTransport().Reply(200, "{\"Items\":[],\"TotalRecordCount\":0,\"StartIndex\":0}");
            await ClientFor(transport).GetItemsAsync(query, CancellationToken.None);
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
        public async Task Filters_are_sent_as_jellyfin_reads_them()
        {
            var filter = LibraryFilter.None with
            {
                Status = new[] { WatchStatus.Unplayed, WatchStatus.Favourite, WatchStatus.Resumable },
                Genres = new[] { "Drama", "Science Fiction" },
                Years = new[] { 1999, 2004 },
                ParentalRatings = new[] { "PG-13" },
                Tags = new[] { "tag-a" },
                Studios = new[] { "Studio One", "Studio Two" },
                AudioLanguages = new[] { "eng", "fra" },
                SubtitleLanguages = new[] { "eng" },
                Features = new[] { ItemFeature.Subtitles, ItemFeature.Trailer },
                Video = new[] { VideoKind.Hd, VideoKind.Uhd4K, VideoKind.BluRay },
            };

            var query = await SentQuery(ItemQuery.ForLibrary(Movies) with { Filter = filter });

            Assert.That(query["IsPlayed"], Is.EqualTo("false"));
            Assert.That(query["Filters"], Is.EqualTo("IsFavorite,IsResumable"));
            Assert.That(query["Genres"], Is.EqualTo("Drama|Science Fiction"));
            Assert.That(query["Years"], Is.EqualTo("1999,2004"));
            Assert.That(query["OfficialRatings"], Is.EqualTo("PG-13"));
            Assert.That(query["Tags"], Is.EqualTo("tag-a"));
            Assert.That(query["Studios"], Is.EqualTo("Studio One|Studio Two"));
            Assert.That(query["AudioLanguages"], Is.EqualTo("eng,fra"));
            Assert.That(query["SubtitleLanguages"], Is.EqualTo("eng"));
            Assert.That(query["HasSubtitles"], Is.EqualTo("true"));
            Assert.That(query["HasTrailer"], Is.EqualTo("true"));
            Assert.That(query["IsHd"], Is.EqualTo("true"));
            Assert.That(query["Is4K"], Is.EqualTo("true"));
            Assert.That(query["VideoTypes"], Is.EqualTo("BluRay"));
        }

        [Test]
        public async Task Both_sides_of_a_choice_filter_nothing()
        {
            var filter = LibraryFilter.None with
            {
                Status = new[] { WatchStatus.Played, WatchStatus.Unplayed },
                Video = new[] { VideoKind.Sd, VideoKind.Hd },
            };

            var query = await SentQuery(ItemQuery.ForLibrary(Movies) with { Filter = filter });

            Assert.That(query.ContainsKey("IsPlayed"), Is.False);
            Assert.That(query.ContainsKey("IsHd"), Is.False);
            Assert.That(query.ContainsKey("Filters"), Is.False);
        }

        [Test]
        public async Task Search_and_the_a_to_z_jump_only_apply_where_they_make_sense()
        {
            var byName = LibraryView.Default.WithSort(LibrarySort.Title) with { Search = "  space ", StartsFrom = "M" };

            var named = await SentQuery(byName.ToQuery(Movies));
            var newest = await SentQuery((byName with { Sort = LibrarySort.DateAdded }).ToQuery(Movies));

            Assert.That(named["SearchTerm"], Is.EqualTo("space"));
            Assert.That(named["NameStartsWithOrGreater"], Is.EqualTo("M"));
            Assert.That(newest.ContainsKey("NameStartsWithOrGreater"), Is.False);
            Assert.That(byName.WithSort(LibrarySort.Runtime).StartsFrom, Is.Null);
        }

        [Test]
        public void Toggling_a_choice_adds_it_then_takes_it_out()
        {
            var once = LibraryFilter.Toggle(System.Array.Empty<string>(), "Drama");

            Assert.That(once, Is.EqualTo(new[] { "Drama" }));
            Assert.That(LibraryFilter.Toggle(once, "Drama"), Is.Empty);
            Assert.That(LibraryFilter.None with { Genres = once }, Is.EqualTo(LibraryFilter.None with { Genres = new[] { "Drama" } }));
        }

        [Test]
        public void A_library_keeps_its_sort_but_reopens_unfiltered()
        {
            var store = new LibrarySortStore(new MemoryStore());
            var view = LibraryView.Default.WithSort(LibrarySort.Title) with
            {
                Descending = true,
                Filter = LibraryFilter.None with { Genres = new[] { "Drama" } },
            };

            store.Save("server-1", "user-1", "lib-1", view);

            Assert.That(store.Load("server-1", "user-1", "lib-1"), Is.EqualTo(new LibraryView(LibrarySort.Title, true)));
            Assert.That(store.Load("server-1", "user-1", "lib-2"), Is.EqualTo(LibraryView.Default));
            Assert.That(view.Reopened().IsNarrowed, Is.False);
        }

        [Test]
        public async Task Filter_options_come_from_the_library_sorted_and_without_blanks()
        {
            var transport = new FakeTransport()
                .Reply(200, "{\"Genres\":[\"Drama\",\"Comedy\",\"\"],\"Tags\":[],\"OfficialRatings\":[\"R\",\"PG\"],\"Years\":[1999,2010,1999]}")
                .Reply(200, "{\"AudioLanguages\":[{\"Name\":\"French\",\"Value\":\"fra\"},{\"Name\":\"English\",\"Value\":\"eng\"}],\"SubtitleLanguages\":[]}")
                .Reply(200, "{\"Items\":[{\"Id\":\"st-1\",\"Name\":\"Studio One\"}],\"TotalRecordCount\":1,\"StartIndex\":0}");

            var options = await ClientFor(transport).GetFilterOptionsAsync(Movies, CancellationToken.None);

            Assert.That(options.Genres, Is.EqualTo(new[] { "Comedy", "Drama" }));
            Assert.That(options.Years, Is.EqualTo(new[] { 2010, 1999 }));
            Assert.That(options.ParentalRatings, Is.EqualTo(new[] { "PG", "R" }));
            Assert.That(options.Studios, Is.EqualTo(new[] { "Studio One" }));
            Assert.That(options.AudioLanguages, Is.EqualTo(new[] { new LanguageOption("English", "eng"), new LanguageOption("French", "fra") }));
            Assert.That(FakeTransport.QueryOf(transport.Sent[0])["parentId"], Is.EqualTo("lib-1"));
            Assert.That(FakeTransport.QueryOf(transport.Sent[0])["includeItemTypes"], Is.EqualTo("Movie"));
        }

        [Test]
        public async Task Filter_options_are_asked_once_per_library_but_a_failure_is_retried()
        {
            var transport = new FakeTransport()
                .Reply(500, "{}")
                .Reply(200, "{\"Genres\":[\"Drama\"]}")
                .Reply(200, "{}")
                .Reply(200, "{\"Items\":[],\"TotalRecordCount\":0,\"StartIndex\":0}");
            var cache = new FilterOptionsCache(ClientFor(transport));

            Assert.ThrowsAsync<JellyfinException>(() => cache.GetAsync(Movies, CancellationToken.None));
            var loaded = await cache.GetAsync(Movies, CancellationToken.None);
            var again = await cache.GetAsync(Movies, CancellationToken.None);

            Assert.That(again, Is.SameAs(loaded));
            Assert.That(loaded.Genres, Is.EqualTo(new[] { "Drama" }));
            Assert.That(transport.Sent, Has.Count.EqualTo(4));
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

            Assert.That(query.WithSort(LibrarySort.CommunityRating).StartIndex, Is.EqualTo(0));
        }

        [Test]
        public void Shows_library_lists_series()
        {
            var shows = ItemQuery.ForLibrary(new MediaLibrary("lib-2", "Shows", LibraryKind.TvShows));

            Assert.That(shows.Kinds, Is.EqualTo(new[] { ItemKind.Series }));
        }
    }
}
