# Flummeri Player for Jellyfin UI conventions

This is a contract for everything the user sees and touches in the headset.
Update it in the same change as any shared component, token or pattern, and
keep the component tables and input mapping in step with the code.

Rows marked *planned* don't exist yet; they are what to build first.

## Ground rules

- **Strings:** every user-visible string comes from the Unity Localization
  `UI` string table, keyed like `library.sort.dateAdded`. No literal text in
  code, prefabs or scenes: code-built text uses `Strings.Get`, and text in a
  prefab or scene gets a `LocalizeStringEvent`. Names from the server (titles,
  libraries, users) are shown as they come.
- **Tokens:** colours, sizes, distances, durations and materials come from
  the `FlummeriTheme` ScriptableObject. No `Color` literals or magic sizes in
  scripts or prefabs. Colour is never the only signal.
- **Units:** world sizes and distances in metres; text and target sizes in
  degrees of visual angle, so they hold at any distance. Tune them in the
  headset, not in the Editor's Game view.
- **Size:** no UI script over about 300 lines. A view binds to a presenter
  (plain C#) and owns one clear responsibility.
- **Errors:** anything that affects the user is shown, never only logged.
  Network and server errors say what failed and offer Retry. No modal the
  user can't dismiss.
- **Destructive actions** (forget server, clear format override, mark
  unwatched in bulk) go through `ConfirmDialog`.
- **Inactive features stay visible:** a control that can't act yet is
  disabled with a line saying why (e.g. "Stereo needs a 3D format: set one
  in Format"), not hidden.
- **State by id:** lists, selections and overrides are keyed by Jellyfin
  item id, never by index.
- **Grab and place** is the drag and drop of VR: prefer picking a poster up
  and putting it somewhere over menus and buttons, where it makes sense.

## Comfort

- UI sits 1 to 3 m away, inside a comfortable field of view; never
  head-locked. Panels may lazy-follow or recenter on request.
- The app never moves the camera the user didn't move. No forced motion,
  horizon tilt or camera shake.
- Hold the headset's frame rate. Loading is async, with a visible state; a
  hitch while scrolling posters or starting a film is a bug.
- During playback the controls come and go with A, and come back in front of
  the user's gaze. While they show, the film is flattened (both eyes see the
  left picture) and dimmed, so stereo depth never puts the picture in front
  of them.
- Films play centred on the user's front (their level gaze at launch, on
  putting the headset on, or at a recentre), not on wherever they happened
  to be looking when they picked one. A picture the user has moved stays
  where they put it (through a format change or a trip to the library) until
  a recentre re-centres it.
- Anything held follows the pointer through a 1€ filter (`SmoothedVector`):
  controller jitter, magnified at a screen's distance, is disorientating.
- A cinema environment (Settings, Surroundings) surrounds flat films only;
  a 180°/360° picture fills the view itself. Its scenery sits far off (tens
  of metres), so both eyes see the same picture and nothing competes with
  the screen for focus; only the user's own seat (deck, glass) is close, and
  it never moves. It dims while the film plays with the controls away,
  and never covers or tints the film: the screen's window cuts through it.

## Input

Controllers and hand tracking both work everywhere, through the XR
Interaction Toolkit. Rows marked *proposed* are still to confirm in the
headset; the playback rows are decided. X and Y on
the left controller do what A and B do.

| Input | Hands | Does |
|---|---|---|
| Trigger | Pinch | Select, press |
| Trigger on the picture, playing | | Play or pause ("shoot the screen") |
| Hold grip on a panel | Grab | Move the panel: it follows the pointer from where it was gripped, turning to face the user (upright), and stops 5 cm above the floor (`FloorClearance`). The room's floor is 1 m below the real one (`FloorHeight`): it shows which way is down, not where the user's feet are, so a panel can go low. It stays there for the session (browsing and the player's controls apart), till Settings' Reset panels |
| Hold grip on the picture, playing | | Move a screen the same way; turn a 180°/360° picture (heading and elevation, never rolled) |
| Thumbstick up/down | Pinch and drag | Scroll |
| Thumbstick left/right | | Nothing outside the player: there's no turning (panels and the picture are placed with the grip instead) |
| Thumbstick left/right, playing | | Seek back 10 s / forward 30 s, repeating while held |
| Thumbstick up/down, playing | | Size the screen (zoom a 180°/360° picture out) |
| A / X, playing | | Hide or show the controls; shown, they come back where they were moved to, else in front of the gaze |
| B / Y | | Between the film and the library, both ways; the film pauses while the library shows |
| Menu | Palm-up menu | Playback / app menu *(proposed)* |

Either controller works for every row. A trigger or grip that starts on a
panel belongs to the panel. The controls hide by themselves after
`ControlsHideDelay` while the film plays and nothing is pointed at or held.

In code, `ControllerButtons` reports button presses, `ControllerRays` gives
the drawn pointer rays, `PictureGrab` does the picture's trigger and grip and
`MainPanel` its own grip; the B toggle belongs to `FlummeriApp`, the rest to
`PlayerScreen`.

## Theme tokens

| Token | Use |
|---|---|
| `Backdrop` / `Floor` | The placeholder room behind the panels |
| `Surface` / `SurfaceRaised` | Panels and cards |
| `Text` / `TextMuted` | Body and secondary text |
| `Accent` / `AccentText` | Primary actions, focus, selection; text on them |
| `Danger` | Destructive actions and errors |
| `Watched` / `Progress` | Watched badge, resume bar |
| `PanelDistance` / `PanelWidth` / `PanelHeight` / `PanelDrop` | Panel placement and size (m) |
| `PlaybackPanelDistance` / `PlaybackPanelDrop` | The controls during playback (m): nearer than any picture, scaled to keep its angular size; the panel fits the controls' height |
| `VideoDim` | Laid over a playing video while its controls show; alpha is how much it darkens |
| `SubtitleOutline` | Round subtitle letters, so they read on any picture |
| `TextCaption` / `TextBody` / `TextTitle` / `TextDisplay` | Text sizes (degrees) |
| `TextSubtitle` | Subtitle text (degrees), the same angular size at whatever distance the picture is |
| `TargetMin` | Smallest pointable target (degrees) |
| `Spacing` / `PosterWidth` | Gaps and poster card width (degrees) |
| `ScrollStep` | How far one thumbstick scroll step moves a list (degrees) |
| `Transition` | Default animation duration (s) |

The asset is `UI/Theme/FlummeriTheme.asset`.

## Components

Panels are uGUI on world-space canvases, built in code (decision 0004).
Canvas units are millimetres; `UiKit.Mm(degrees)` converts a token size at
the panel's distance. In code, strings come from `Strings.Get(key, args)`
(the `UI` table, whose source is `Localization/UI.en.csv`; run **FLUMMERI ›
Setup › Sync UI strings from CSV** after editing it), and error messages
from `ErrorText.For(error, server)`.

| Component | Inputs | Notes |
|---|---|---|
| `UiKit` | theme | `Column`, `Row`, `VerticalScroll(name, out content)`, `HorizontalScroll(name, height, out content)` (a sideways strip; cards top-aligned), `ClearChildren`, `Text(style)`, `Button(label, onClick, primary)`, `SetSelected(button, on)` (a chosen option in the accent colour, still pressable), `SetLabel`, `ButtonColours(base)`, `InputField(placeholder)` (one line, button height; the Quest system keyboard, declared in the manifest by `AndroidSystemKeyboard`), `Slider`, `UnavailableAction(label, reason)`. Use it rather than adding raw layout groups (see 0004 on `childForceExpand`) |
| `StatusMessage` | parent | `ShowLoading`, `ShowInfo(message, action?, actionLabel?)`, `ShowError(message, onRetry, retryLabel?)`, `Hide`. Every error offers Retry; an empty state may offer its way out (Clear filters) |
| `PosterCard` | item | Poster (2:3, an `ItemImage`), title (2 lines), year, and for a series how many episodes are left; an episode is titled by its series, with "S2 E3 · name" below (its poster is the series', `JellyfinClient.GetPosterUrl`). `Size(kit)` is the room a card takes. `Bind(item)` (recycled by `PosterGrid`), `ShowPoster(loader, url)`, `HidePoster()` |
| `LibraryTabs` | onHome | The library header's tabs: Home, then each library (`Add(library, isPrivate, onSelect)`). Private libraries (those the user keeps out of Jellyfin's Latest media, so off Continue Watching and Next Up too) stay hidden behind a "…" that shows or hides them, hidden again each time the app starts, so they don't show in screenshots or to onlookers; hiding them while one is open goes Home. `ShowOpen(home, libraryId)`: the open one can't be pressed; with nothing open (Settings, a series) all can |
| `HomePage` | client, posters, onSelect | The Home tab, where the library opens: Continue Watching and Next Up as sideways strips of `PosterCard`s (up to 24 each), read afresh each time it opens and when the library comes back after a film. An empty strip says what would show there |
| `ItemImage` | item, aspect, height | An item's picture cropped to a fixed frame, with its Watched badge (text and colour) or resume bar; `Bind(item)` swaps the item, `Show(loader, url)` holds the picture till `Hide()` or the frame is destroyed (the loader frees what nothing shows); a failure leaves the plain frame |
| `EpisodeRow` | episode, onPlay | Still (16:9 `ItemImage`), "number. name", running time with Watched / In progress, plot (3 lines). The whole row plays it |
| `SeriesPage` | client, images, onPlay, onBack | A TV series in the grid's place (picking a series poster opens it): Back, its seasons as tabs (the open one in the accent colour), the season's `EpisodeRow`s. Opens on the first season with episodes left (specials aside), scrolled to the next episode |
| `PosterGrid` | loader, poster URL for an item | Scrolling grid over a list of items, kept once by item id; `Append`, `Clear`, raises `NearEnd` to load more. Recycled: only the rows in view and one either side have cards, bound to new items as they scroll (`PosterCard.Bind`), placed by hand (no layout group), so a library of thousands costs one screenful |
| `ViewSignals` | GameObject | `ViewSignals.For(go)`: `Destroyed` and `Resized` events for plain C# views (give back held textures; recheck what fits) |
| `AppScreen` | | Base for full-panel screens: owns its objects and a cancellation token; `Run(work, onError)` (`AsyncWork.Run` for views that aren't screens) sends failures to the UI; `OnShownAgain()` when `SetVisible(true)` brings it back (refresh what may have changed meanwhile) |
| `MainPanel` | theme, head camera | The world-space panel, placed ahead of the user's front, never head-locked. Keeps `Front`; `SetPlaybackLayout`, `Summon` (to where the user last moved it, else the gaze), `ResetPlacement` (Settings' Reset panels), `SetVisible` (canvas and raycaster only: screens under it keep ticking). Implements `IControlsPanel` for the player |
| `PlayerControls` | session, tuner, reporter, subtitles, settings | Seek bar, transport (Library, Play from the start, back 10 s, play/pause, forward 30 s), and pages: speed, audio, subtitles, format, screen, picture, info. Format: the choices (kept for the film), Work it out (forget the film's choice), Default for the library / Clear library default, and what the library's default is. Subtitles: Off and each track by language and title; picture subtitles (PGS, DVD) greyed with the reason. Info adds what the server converts and a failed playback report. Play from the start seeks to the beginning, or opens the film afresh from there if it failed or is stuck (a resume point it couldn't reach). `Render()` each frame |
| `SubtitleView` | kit | Subtitle lines on the picture: near the bottom of a screen at its depth, or a little below where a 180°/360° picture faces at 1.5 m; outlined (`SubtitleOutline`), `TextSubtitle` in size. `Show(text, surface, eye)` each frame |
| `PlaybackFollower` | kit, client, session, preferences, head | What follows a playing film: the Jellyfin playback reports (start, progress every 10 s and on pause/play/seek/subtitle change, a pause when the library takes over, stop) and the subtitles. `Tick()` each frame |
| `EveryFrame` | component, action | `EveryFrame.Attach(root, tick)`: a per-frame callback for plain-C# screens, stopped with the root |
| `ControllerButtons` | | `Update()` once a frame, then `PrimaryPressed` (A/X) and `SecondaryPressed` (B/Y) for that frame |
| `ControllerRays` | hand | `TryGetRay`: the drawn far ray (never the poke interactor). Panels test the ray against their own rectangle, so they're solid: a ray on a panel never reaches the picture behind |
| `RayGrab` | ray, hit point, position | Holds something where the ray hit it: `Follow(ray)` gives its smoothed position; the caller turns it to face the user |
| `Floor` | | `KeepAbove(rect, height, clearance)`: lifts a world-space rect so its lowest corner clears the floor; `MainPanel` calls it after a move, a resize or a kept spot coming back |
| `SmoothedVector` | min cutoff, beta | 1€ filter for anything that follows a controller |
| `PictureGrab` | session, panel, head camera | The picture's trigger (play/pause) and grip (move or turn) for both hands (see Input) |
| `Dial` | label, onChanged | A labelled -1..1 slider with its value as a percentage from the middle; `Show(value)` sets it without reporting a change. The picture dials in the player and in Settings |
| `SettingsPage` | user settings, account, client | Settings, behind the gear after the library tabs, scrolling: first the account (signed in to which server as whom, at which address; Servers and Sign out), then picture style (Soft / Standard / Punchy / Custom, the chosen one unpressable like a tab) and its dials (moving one makes it Custom), automatic tuning, the Jellyfin audio language and where to change it. Kept on the headset per user; a playing film follows a change. What belongs to the environment (picture taste here; screen shape and size, set in the player) is per user; what belongs to the film (aspect, 3D format, tuning, the touch on the picture dials) is per film, and a library may have a default 3D format (set from the player's Format page) |
| `MenuPopup` | area to cover | A menu opened from a header button: an opaque sheet over the area below the header (solid to the ray), title with Clear and Done, headed `MenuSection`s of `MenuOption` tiles (5.5 × 1.3 targets, one line, ellipsis). Chosen options in the accent colour; picking again unpicks. `Open(title, sections, onClear?, closeOnPick)`; a section with no options shows its `EmptyText` (loading, none, or the error) |
| `ServersScreen` | directory, built-in servers, discover, ask, actions | Every saved server as a `ServerRow`, then Add a server by address, then `FoundServers`. Back to the library when a signed-in server is open. Each server is asked at all its addresses at once (`AddressFinder`) and says where it answers |
| `ServerRow` | server, is open | The name (accent when it's the open server; pressing it opens it, or signs in), who is signed in, where it answers now (`ShowReach`), Sign out (greyed when signed out) and Remove |
| `FoundServers` | directory, built-in servers, discover, ask | Servers on this network (Jellyfin's UDP discovery) and built into this copy, each asked who it is; one that's a saved server at another address joins it instead of being offered. Look again; an empty or failed look says why |
| `AddServerScreen` | onConnect | One address field (the headset keyboard), with what to type; what can't be an address says so inline. `ServerAddress` turns it into the addresses to try |
| `PasswordSignInScreen` | client | User name and password (masked), the server's listed users as buttons that fill the name, Sign in, Use Quick Connect instead. A rejected sign-in says so inline |
| `ConnectingScreen` | name, find | Finding where a server answers; if none does, why, with Retry and Choose another server |
| `LibraryToolbar` | row parent, menu area | The library's second header row: Sort (single choice), direction, Status, Genres, Years, More filters (parental rating, show status in TV libraries, video, extras, audio and subtitle language, studios, tags), A–Z (sorts by title from a letter), search, Clear filters. A button with choices made shows the count and the accent colour; the open menu's button is lit. Raises `Changed(view)`; search waits for a pause in typing. Each library keeps its sort; filters, search and the jump reset when it's reopened |
| `ConfirmDialog` | area to cover, title, message, confirm label, danger | `AskAsync(...)` resolves `true` (confirmed) or `false` (Cancel, or the token ending it). A card over a scrim that stops the ray reaching what's behind; the action in `Danger` when it destroys something. Signing out of and removing a server go through it |
| `Toasts` *planned* | `ShowToast(message, kind)` | In view, not head-locked; errors stay until dismissed |
