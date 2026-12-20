#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;
using Flummeri.Core.Preferences;
using Flummeri.Core.Servers;
using Flummeri.Core.Storage;
using Flummeri.UI.App;
using Flummeri.UI.Browse;
using Flummeri.UI.Components;
using Flummeri.UI.Screens;
using Flummeri.UI.Settings;
using Flummeri.UI.Theme;
using Flummeri.UI.Widgets;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Flummeri.PlayMode.Tests
{
    /// <summary>
    /// Loads the app's scene signed out, checks the first screen says what the
    /// user needs, and saves what the head camera sees to $FLUMMERI_CAPTURE_DIR
    /// (main-scene.png, settings.png, library-toolbar.png, library-menu.png, episodes.png, poster-grid.png;
    /// when set) for a visual check. Screens past sign-in are built straight
    /// into the panel.
    /// </summary>
    public sealed class MainSceneSmokeTests
    {
        // The saved servers (and, from before there were several, the one session), set aside while a test runs.
        private static readonly string[] SignInKeys = { "flummeri.servers", "flummeri.session" };

        private readonly Dictionary<string, string> _savedSignIns = new Dictionary<string, string>();

        [SetUp]
        public void SignOut()
        {
            _savedSignIns.Clear();
            foreach (var key in SignInKeys.Where(PlayerPrefs.HasKey))
            {
                _savedSignIns[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
        }

        [TearDown]
        public void RestoreSignIns()
        {
            foreach (var key in SignInKeys)
            {
                PlayerPrefs.DeleteKey(key);
            }

            foreach (var saved in _savedSignIns)
            {
                PlayerPrefs.SetString(saved.Key, saved.Value);
            }
        }

        [UnityTest]
        public IEnumerator Signed_out_start_shows_the_servers_screen()
        {
            yield return LoadSignedOut();
            Capture("main-scene.png");
            Assert.That(Texts(), Is.SupersetOf(new[] { "Servers", "Your servers", "Add a server by address", "Found on this network" }));
            Assert.That(Texts().Any(t => t.StartsWith("No servers yet")), "An empty list says how to add one.");
        }

        [UnityTest]
        public IEnumerator Servers_screen_shows_each_server_who_is_signed_in_and_where_it_answers()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            var servers = new ServerDirectory(new MemoryStore());
            var box = new ServerInfo("server-1", "Box", "10.10.7");
            servers.Remember(box, new Uri("http://box.test:8096"));
            servers.SignIn(box.Id, new AuthSession(box.Id, "user-1", "Viewer", "token"));
            servers.Remember(new ServerInfo("server-2", "Cabin", "10.10.7"), new Uri("http://cabin.test:8096"));
            IReadOnlyList<ServerAnswer> found = new[] { new ServerAnswer(new Uri("http://attic.test:8096"), new ServerInfo("server-3", "Attic", string.Empty)) };
            Task<ServerInfo> Ask(Uri address, CancellationToken cancellation) => address.Host == "box.test"
                ? Task.FromResult(box)
                : Task.FromException<ServerInfo>(new JellyfinException(JellyfinErrorKind.Network, "No."));
            var actions = new ServerActions(_ => { }, _ => { }, _ => { }, _ => { }, () => { }, () => { });

            using var screen = new ServersScreen(kit, content, servers, Array.Empty<KnownServer>(), _ => Task.FromResult(found), Ask, actions);
            yield return new WaitForSeconds(0.5f);
            Capture("servers.png");

            Assert.That(Texts(), Is.SupersetOf(new[]
            {
                "Box", "Cabin", "Attic", "Back to the library", "Signed in as Viewer · Open now", "Not signed in",
                "Answers at box.test:8096", "Can't reach it now, at cabin.test:8096", "attic.test:8096",
            }));
        }

        [UnityTest]
        public IEnumerator Confirming_says_what_will_happen_and_cancel_means_no()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            var asked = ConfirmDialog.AskAsync(kit, content, "Sign out of Box?", "FLUMMERI forgets your sign-in to Box.", "Sign out", true, CancellationToken.None);
            yield return new WaitForSeconds(0.3f);
            Capture("confirm.png");

            Assert.That(Texts(), Is.SupersetOf(new[] { "Sign out of Box?", "Cancel", "Sign out" }));
            Press("Cancel");
            yield return null;
            Assert.That(asked.IsCompleted && !asked.Result, "Cancel answers no.");
            Assert.That(Texts(), Does.Not.Contain("Sign out of Box?"));
        }

        [UnityTest]
        public IEnumerator Adding_a_server_says_when_what_was_typed_isnt_an_address()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            IReadOnlyList<Uri>? tried = null;
            using var screen = new AddServerScreen(kit, content, addresses => tried = addresses, () => { });
            UnityEngine.Object.FindAnyObjectByType<TMP_InputField>().text = "two words";
            Press("Connect");
            yield return new WaitForSeconds(0.3f);
            Capture("add-server.png");

            Assert.That(tried, Is.Null);
            Assert.That(Texts().Any(t => t.StartsWith("That isn't an address")));

            UnityEngine.Object.FindAnyObjectByType<TMP_InputField>().text = "10.0.0.5";
            Press("Connect");
            Assert.That(tried?.Select(u => u.AbsoluteUri), Is.EqualTo(new[] { "http://10.0.0.5:8096/", "https://10.0.0.5/" }));
        }

        [UnityTest]
        public IEnumerator Settings_show_the_picture_styles_and_where_to_set_the_audio_language()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            var settings = new UserSettings(new PreferencesStore(new MemoryStore()), "server", "user");
            settings.Change(p => p.WithTaste(p.Taste with { Contrast = 0.3f }));
            var page = new SettingsPage(kit, content, settings, () => { }, new LibraryAccount("Box", () => { }, () => { }, () => { }, () => { }), TestClient());
            UiKit.Stretch(page.Root);
            yield return new WaitForSeconds(0.5f);
            Capture("settings.png");

            Assert.That(Texts(), Is.SupersetOf(new[] { "Soft", "Standard", "Punchy", "Custom", "+30%" }));
            Assert.That(Texts(), Does.Contain("Tune new films automatically: On"));
            Assert.That(Texts().Any(t => t.StartsWith("Set it in Jellyfin")), "Where to change the audio language is shown.");
            Assert.That(Texts(), Is.SupersetOf(new[] { "Account", "Servers", "Sign out" }));
        }

        [UnityTest]
        public IEnumerator Library_toolbar_menus_pick_filters_and_count_them()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            var browse = kit.Column("Browse", content);
            UiKit.Stretch(browse);
            var results = kit.Column("Results", browse);
            results.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var toolbar = new LibraryToolbar(kit, browse, results, System.Threading.CancellationToken.None);
            toolbar.Root.SetAsFirstSibling();
            var views = new List<LibraryView>();
            toolbar.Changed += views.Add;
            toolbar.Show(LibraryView.Default, shows: false);
            toolbar.ShowOptions(FilterOptions.Empty with
            {
                Genres = new[] { "Animation", "Comedy", "Documentary", "Drama", "Science Fiction", "Thriller" },
                Years = new[] { 2024, 2023, 1999 },
            });
            yield return new WaitForSeconds(0.3f);
            Capture("library-toolbar.png");
            Assert.That(Texts(), Is.SupersetOf(new[] { "Sort: Date added", "Status", "Genres", "Years", "More filters", "A–Z" }));

            Press("Genres");
            yield return null;
            Press("Drama");
            Press("Science Fiction");
            yield return new WaitForSeconds(0.3f);
            Capture("library-menu.png");

            Assert.That(Texts(), Does.Contain("Genres (2)"));
            Assert.That(views.Last().Filter.Genres, Is.EqualTo(new[] { "Drama", "Science Fiction" }));
            Press("Done");
            Press("A–Z");
            yield return null;
            Press("M");
            Assert.That(views.Last().Sort, Is.EqualTo(LibrarySort.Title));
            Assert.That(views.Last().StartsFrom, Is.EqualTo("M"));
            Assert.That(Texts(), Does.Contain("Sort: Title"));
        }

        [UnityTest]
        public IEnumerator Episodes_show_their_number_running_time_and_where_the_user_is()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            var list = kit.Column("Episodes", content);
            UiKit.Stretch(list);
            var played = new WatchState(true, TimeSpan.Zero, 100, null, false);
            var started = new WatchState(false, TimeSpan.FromMinutes(20), 45, null, false);
            Row(1, "The Arrival", played);
            Row(2, "A Long Way Down", started);
            Row(3, "Third Time Lucky", WatchState.Unwatched);
            yield return new WaitForSeconds(0.3f);
            Capture("episodes.png");

            Assert.That(Texts(), Is.SupersetOf(new[] { "1. The Arrival", "2. A Long Way Down", "45 min · In progress", "45 min · Watched", "45 min" }));

            void Row(int number, string name, WatchState state) => new EpisodeRow(kit, list, new MediaItem
            {
                Id = "episode-" + number,
                Name = name,
                Kind = ItemKind.Episode,
                IndexNumber = number,
                RunTime = TimeSpan.FromMinutes(45),
                Overview = "Something happens to someone, somewhere, and it matters more than they first think.",
                WatchState = state,
            }, _ => { });
        }

        [UnityTest]
        public IEnumerator Home_shows_what_to_continue_and_says_when_there_are_no_next_episodes()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            using var posters = new Flummeri.Platform.PosterImageLoader();
            var home = new HomePage(kit, content, TestClient(), posters, _ => { }, _ => false);
            UiKit.Stretch(home.Root);
            var started = new WatchState(false, TimeSpan.FromMinutes(40), 45, null, false);
            var resume = new ItemPage(new[]
            {
                new MediaItem { Id = "film-1", Name = "Film 0001", Kind = ItemKind.Movie, ProductionYear = 2001, WatchState = started },
                new MediaItem
                {
                    Id = "episode-1", Name = "The Arrival", Kind = ItemKind.Episode, SeriesName = "Show 0001",
                    ParentIndexNumber = 2, IndexNumber = 3, WatchState = started,
                },
            }, 2, 0);
            home.Show(resume, new ItemPage(Array.Empty<MediaItem>(), 0, 0), System.Threading.CancellationToken.None);
            yield return new WaitForSeconds(0.3f);
            Capture("home.png");

            Assert.That(Texts(), Is.SupersetOf(new[] { "Continue Watching", "Film 0001", "Show 0001", "S2 E3 · The Arrival", "Next Up" }));
            Assert.That(Texts().Any(t => t.StartsWith("No next episodes")), "An empty strip says why.");
        }

        [UnityTest]
        public IEnumerator Subtitles_page_names_each_track_and_says_why_pictures_cant_be_picked()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            var film = new MediaItem
            {
                Id = "film-1",
                Streams = new[]
                {
                    new ItemStream(ItemStreamKind.Subtitle, 2, "subrip", "eng", null, false, false, false, true),
                    new ItemStream(ItemStreamKind.Subtitle, 3, "subrip", "eng", "SDH", false, false, true, true),
                    new ItemStream(ItemStreamKind.Subtitle, 4, "subrip", "ger", null, false, true, false, true),
                    new ItemStream(ItemStreamKind.Subtitle, 5, "PGSSUB", "fre", null, false, false, false, false),
                },
            };
            var none = new Flummeri.Core.Playback.PlaybackPreferences("eng") { SubtitleMode = Flummeri.Core.Playback.SubtitleMode.None };
            using var subtitles = new Flummeri.UI.Player.FilmSubtitles(TestClient(), film, none);
            var page = new Flummeri.UI.Player.SubtitlesPage(kit, content, subtitles);
            UiKit.Stretch(page.Root);
            page.Refresh();
            yield return new WaitForSeconds(0.3f);
            Capture("subtitles.png");

            Assert.That(Texts(), Is.SupersetOf(new[] { "Off", "English", "English (SDH)", "German · forced", "French" }));
            Assert.That(Texts().Any(t => t.StartsWith("Greyed-out subtitles are pictures")), "Why the French track can't be picked is shown.");
        }

        [UnityTest]
        public IEnumerator Private_libraries_stay_hidden_till_the_more_button()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            var row = kit.Row("Header", content);
            var tabs = new LibraryTabs(kit, row, () => { });
            tabs.Add(new MediaLibrary("lib-1", "Films", LibraryKind.Movies), false, _ => { });
            tabs.Add(new MediaLibrary("lib-2", "Private Clips", LibraryKind.HomeVideos), true, _ => { });
            yield return null;
            Assert.That(Texts(), Does.Contain("Films"));
            Assert.That(Texts(), Does.Not.Contain("Private Clips"));

            row.Find("Tabs/Show private libraries").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(Texts(), Does.Contain("Private Clips"));
            Assert.That(tabs.PrivateShown);
        }

        private static Flummeri.Core.Jellyfin.JellyfinClient TestClient() => new Flummeri.Core.Jellyfin.JellyfinClient(
            new Uri("http://jellyfin.test:8096"),
            new Flummeri.Core.Jellyfin.ClientInfo("FLUMMERI", "Editor", "device", "0.1.0"),
            new Flummeri.Platform.UnityWebRequestTransport());

        [UnityTest]
        public IEnumerator Poster_grid_keeps_one_screenful_of_cards_however_long_the_library()
        {
            yield return LoadSignedOut();
            var (kit, content) = EmptyPanel();
            using var posters = new Flummeri.Platform.PosterImageLoader();
            var grid = new PosterGrid(kit, content, posters, _ => null, _ => { });
            UiKit.Stretch(grid.Root);
            yield return null;
            var played = new WatchState(true, TimeSpan.Zero, 100, null, false);
            grid.Append(Enumerable.Range(1, 2000).Select(n => new MediaItem
            {
                Id = "film-" + n,
                Name = $"Film {n:0000}",
                Kind = ItemKind.Movie,
                ProductionYear = 1990 + n % 30,
                WatchState = n % 3 == 0 ? played : WatchState.Unwatched,
            }), System.Threading.CancellationToken.None);
            yield return new WaitForSeconds(0.3f);
            Capture("poster-grid.png");

            var cards = grid.Root.Find("Viewport/Content");
            Assert.That(grid.Count, Is.EqualTo(2000));
            Assert.That(Texts(), Does.Contain("Film 0001"));
            Assert.That(cards.childCount, Is.LessThan(80), "Only the rows in view have cards.");

            var scroll = grid.Root.GetComponent<ScrollRect>();
            scroll.verticalNormalizedPosition = 0f;
            yield return new WaitForSeconds(0.3f);

            Assert.That(Texts(), Does.Contain("Film 2000"), "Cards are bound to the items scrolled to.");
            Assert.That(Texts(), Does.Not.Contain("Film 0001"));
            Assert.That(cards.childCount, Is.LessThan(80), "Scrolling reuses cards rather than making more.");
        }

        private static IEnumerator LoadSignedOut()
        {
            SceneManager.LoadScene("Main");
            var deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && !Texts().Any(t => t == "Your servers"))
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.5f);
        }

        // The panel with its screens hidden, and a kit to build into it.
        private static (UiKit Kit, Transform Content) EmptyPanel()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<MainPanel>();
            foreach (Transform screen in panel.Content)
            {
                screen.gameObject.SetActive(false);
            }

#if UNITY_EDITOR
            var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<FlummeriTheme>("Assets/Flummeri/UI/Theme/FlummeriTheme.asset");
#else
            Assert.Ignore("The theme asset is loaded through the Editor.");
            FlummeriTheme theme = null!;
#endif
            return (new UiKit(theme), panel.Content);
        }

        // Clicks the visible button labelled exactly so.
        private static void Press(string label)
        {
            var text = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude)
                .First(t => t.text == label);
            text.GetComponentInParent<Button>().onClick.Invoke();
        }

        private static string[] Texts() =>
            UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude).Select(t => t.text).ToArray();

        private static void Capture(string name)
        {
            var folder = Environment.GetEnvironmentVariable("FLUMMERI_CAPTURE_DIR");
            var camera = Camera.main;
            if (string.IsNullOrEmpty(folder) || camera == null)
            {
                return;
            }

            var target = new RenderTexture(1600, 1000, 24);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            camera.targetTexture = previous;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
            target.Release();
        }

        private sealed class MemoryStore : IKeyValueStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

            public string? Get(string key) => _values.TryGetValue(key, out var value) ? value : null;

            public void Set(string key, string value) => _values[key] = value;

            public void Remove(string key) => _values.Remove(key);
        }
    }
}
