# Flummeri Player for Jellyfin UI conventions

This is a contract for everything the user sees and touches in the headset.
Update it in the same change as any shared component, token or pattern, and
keep the component tables and input mapping in step with the code.

Rows marked *planned* don't exist yet; they are what to build first.

## Ground rules

- **Strings:** every user-visible string comes from the Unity Localization
  `UI` string table, keyed like `library.sort.dateAdded`. No literal text in
  code, prefabs or scenes; text components get a `LocalizeStringEvent`.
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
- During playback, controls fade away and come back on any input.

## Input

Controllers and hand tracking both work everywhere, through the XR
Interaction Toolkit. Proposed mapping, to confirm in the headset:

| Input | Hands | Does |
|---|---|---|
| Trigger | Pinch | Select, press |
| Grip | Grab | Pick up a poster or a panel |
| Thumbstick up/down | Pinch and drag | Scroll |
| Thumbstick left/right | | Snap turn, or seek during playback |
| B / Y | Palm-up menu: Back | Back one layer |
| Menu | Palm-up menu | Playback / app menu |

## Theme tokens

| Token | Use |
|---|---|
| `Surface` / `SurfaceRaised` | Panels and cards |
| `Text` / `TextMuted` | Body and secondary text |
| `Accent` | Primary actions, focus, selection |
| `Danger` | Destructive actions and errors |
| `Watched` / `Progress` | Watched badge, resume bar |
| `PanelDistance` | Default distance to a UI panel (m) |
| `TextBody` / `TextTitle` | Text sizes (degrees) |
| `TargetMin` | Smallest pointable target (degrees) |
| `Transition` | Default animation duration (s) |

## Components

| Component | Inputs | Notes |
|---|---|---|
| `ConfirmDialog` *planned* | title, message, confirm label, danger | Awaitable, resolves `true`/`false`; Back cancels |
| `Toasts` *planned* | `ShowToast(message, kind)` | In view, not head-locked; errors stay until dismissed |
| `PosterCard` *planned* | item id, image, title, watched, progress | Shared by every browser and selection prototype |
