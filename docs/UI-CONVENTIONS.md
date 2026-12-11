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
  to be looking when they picked one. A recentre re-centres the film.

## Input

Controllers and hand tracking both work everywhere, through the XR
Interaction Toolkit. Rows marked *proposed* are still to confirm in the
headset; the playback rows are decided. X and Y on
the left controller do what A and B do.

| Input | Hands | Does |
|---|---|---|
| Trigger | Pinch | Select, press |
| Grip | Grab | Pick up a poster or a panel *(proposed)* |
| Thumbstick up/down | Pinch and drag | Scroll |
| Thumbstick left/right | | Snap turn |
| A / X, playing | | Hide or show the controls; shown, they come in front of the gaze |
| B / Y | | Between the film and the library, both ways; the film pauses while the library shows |
| Hold right trigger and move, playing | | Drag the picture round the user: left/right turns it about the vertical, up/down raises or lowers it, never rolled. A pull that starts on the controls is a click |
| Menu | Palm-up menu | Playback / app menu *(proposed)* |

In code, `ControllerButtons` reports A/X and B/Y presses and `PictureDrag`
does the trigger drag; the B toggle belongs to `FlummeriApp`, the rest to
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
| `PlaybackPanelDistance` / `PlaybackPanelHeight` / `PlaybackPanelDrop` | The controls strip during playback (m): nearer than any picture, scaled to keep its angular size |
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
| `UiKit` | theme | `Column`, `Row`, `Text(style)`, `Button(label, onClick, primary)`, `UnavailableAction(label, reason)`. Use it rather than adding raw layout groups (see 0004 on `childForceExpand`) |
| `StatusMessage` | parent | `ShowLoading`, `ShowInfo`, `ShowError(message, onRetry, retryLabel?)`, `Hide`. Every error offers Retry |
| `PosterCard` | item | Poster (2:3), title (2 lines), year; Watched badge (text and colour) or resume bar. `LoadPosterAsync(loader, url)` |
| `PosterGrid` | loader, poster URL for an item | Scrolling grid keyed by item id; `Append`, `Clear`, raises `NearEnd` to load more |
| `AppScreen` | | Base for full-panel screens: owns its objects and a cancellation token; `Run(work, onError)` sends failures to the UI |
| `MainPanel` | theme, head camera | The world-space panel, placed ahead of the user's front, never head-locked. Keeps `Front`; `SetPlaybackLayout`, `Summon` (to the gaze), `SetVisible` (canvas and raycaster only: screens under it keep ticking). Implements `IControlsPanel` for the player |
| `PlayerControls` | title, back, play/pause, skip, audio, format callbacks | Transport row, audio track buttons (the playing one disabled), format choices with where the format came from, the buttons hint. `Render(snapshot)` each frame |
| `EveryFrame` | component, action | `EveryFrame.Attach(root, tick)`: a per-frame callback for plain-C# screens, stopped with the root |
| `ControllerButtons` | | `Update()` once a frame, then `PrimaryPressed` (A/X) and `SecondaryPressed` (B/Y) for that frame |
| `PictureDrag` | head camera, "pointing at controls?" | Right-trigger drag of a `VideoSurface` (see Input) |
| `ConfirmDialog` *planned* | title, message, confirm label, danger | Awaitable, resolves `true`/`false`; Back cancels |
| `Toasts` *planned* | `ShowToast(message, kind)` | In view, not head-locked; errors stay until dismissed |
