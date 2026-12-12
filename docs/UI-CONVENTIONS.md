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

## Input

Controllers and hand tracking both work everywhere, through the XR
Interaction Toolkit. Rows marked *proposed* are still to confirm in the
headset; the playback rows are decided. X and Y on
the left controller do what A and B do.

| Input | Hands | Does |
|---|---|---|
| Trigger | Pinch | Select, press |
| Trigger on the picture, playing | | Play or pause ("shoot the screen") |
| Hold grip on a panel | Grab | Move the panel: it follows the pointer from where it was gripped, turning to face the user (upright) |
| Hold grip on the picture, playing | | Move a screen the same way; turn a 180°/360° picture (heading and elevation, never rolled) |
| Thumbstick up/down | Pinch and drag | Scroll |
| Thumbstick left/right | | Snap turn |
| Thumbstick left/right, playing | | Seek back 10 s / forward 30 s, repeating while held |
| Thumbstick up/down, playing | | Size the screen (zoom a 180°/360° picture out) |
| A / X, playing | | Hide or show the controls; shown, they come in front of the gaze |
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
| `TextCaption` / `TextBody` / `TextTitle` / `TextDisplay` | Text sizes (degrees) |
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
| `UiKit` | theme | `Column`, `Row`, `Text(style)`, `Button(label, onClick, primary)`, `SetSelected(button, on)` (a chosen option in the accent colour, still pressable), `SetLabel`, `ButtonColours(base)`, `InputField(placeholder)` (one line, button height; the Quest system keyboard, declared in the manifest by `AndroidSystemKeyboard`), `Slider`, `UnavailableAction(label, reason)`. Use it rather than adding raw layout groups (see 0004 on `childForceExpand`) |
| `StatusMessage` | parent | `ShowLoading`, `ShowInfo(message, action?, actionLabel?)`, `ShowError(message, onRetry, retryLabel?)`, `Hide`. Every error offers Retry; an empty state may offer its way out (Clear filters) |
| `PosterCard` | item | Poster (2:3), title (2 lines), year; Watched badge (text and colour) or resume bar. `LoadPosterAsync(loader, url)` |
| `PosterGrid` | loader, poster URL for an item | Scrolling grid keyed by item id; `Append`, `Clear`, raises `NearEnd` to load more |
| `AppScreen` | | Base for full-panel screens: owns its objects and a cancellation token; `Run(work, onError)` sends failures to the UI |
| `MainPanel` | theme, head camera | The world-space panel, placed ahead of the user's front, never head-locked. Keeps `Front`; `SetPlaybackLayout`, `Summon` (to the gaze), `SetVisible` (canvas and raycaster only: screens under it keep ticking). Implements `IControlsPanel` for the player |
| `PlayerControls` | title, back, play/pause, skip, audio, format callbacks | Transport row, audio track buttons (the playing one disabled), format choices with where the format came from, the buttons hint. `Render(snapshot)` each frame |
| `EveryFrame` | component, action | `EveryFrame.Attach(root, tick)`: a per-frame callback for plain-C# screens, stopped with the root |
| `ControllerButtons` | | `Update()` once a frame, then `PrimaryPressed` (A/X) and `SecondaryPressed` (B/Y) for that frame |
| `ControllerRays` | hand | `TryGetRay`: the drawn far ray (never the poke interactor). Panels test the ray against their own rectangle, so they're solid: a ray on a panel never reaches the picture behind |
| `RayGrab` | ray, hit point, position | Holds something where the ray hit it: `Follow(ray)` gives its smoothed position; the caller turns it to face the user |
| `SmoothedVector` | min cutoff, beta | 1€ filter for anything that follows a controller |
| `PictureGrab` | session, panel, head camera | The picture's trigger (play/pause) and grip (move or turn) for both hands (see Input) |
| `Dial` | label, onChanged | A labelled -1..1 slider with its value as a percentage from the middle; `Show(value)` sets it without reporting a change. The picture dials in the player and in Settings |
| `SettingsPage` | user settings | Settings, behind the gear after the library tabs: picture style (Soft / Standard / Punchy / Custom, the chosen one unpressable like a tab) and its dials (moving one makes it Custom), automatic tuning, the screen (flat or curved, and the sizes set in the player), the Jellyfin audio language and where to change it. Kept on the headset per user; a playing film follows a change. What belongs to the environment (screen shape and size, picture taste) is per user; what belongs to the film (aspect, 3D format, tuning, the touch on the picture dials) is per film |
| `MenuPopup` | area to cover | A menu opened from a header button: an opaque sheet over the area below the header (solid to the ray), title with Clear and Done, headed `MenuSection`s of `MenuOption` tiles (5.5 × 1.3 targets, one line, ellipsis). Chosen options in the accent colour; picking again unpicks. `Open(title, sections, onClear?, closeOnPick)`; a section with no options shows its `EmptyText` (loading, none, or the error) |
| `LibraryToolbar` | row parent, menu area | The library's second header row: Sort (single choice), direction, Status, Genres, Years, More filters (parental rating, show status in TV libraries, video, extras, audio and subtitle language, studios, tags), A–Z (sorts by title from a letter), search, Clear filters. A button with choices made shows the count and the accent colour; the open menu's button is lit. Raises `Changed(view)`; `SearchTyped` for the owner to debounce. Each library keeps its sort; filters, search and the jump reset when it's reopened |
| `ConfirmDialog` *planned* | title, message, confirm label, danger | Awaitable, resolves `true`/`false`; Back cancels |
| `Toasts` *planned* | `ShowToast(message, kind)` | In view, not head-locked; errors stay until dismissed |
