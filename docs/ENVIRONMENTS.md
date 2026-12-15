# Building cinema environments

How to change a cinema environment (a "set") or make a new one: modelling
in Blender, textures, lights and stock models in Unity, trying it in the
headset, and keeping it fast enough for the Quest. Why sets work this way
is in [decision 0005](decisions/0005-cinema-sets-are-scenes.md).

## What a set is

Each set is a Unity scene under `app/Assets/Flummeri/Cinema/<Name>/`, for
example `BlackHole/BlackHole.unity`. While a flat film plays, the app loads
that scene beside its own and turns and moves the whole set so its
**Viewpoint** sits on your eyes, facing your front. A 180°/360° film hides
it, and going back to the library unloads it.

In the scene:

- **The root object** (`Black hole`) has a **Cinema Set** component.
  Everything in the set goes under it; anything outside it won't move with
  the set and won't show in the right place.
- **Viewpoint**, under the root, is where the viewer's eyes are. Its blue
  arrow (forward) points at the screen. Build the set round it.
- **Preview (editor only)** holds a camera and grey stand-ins for the film
  (3.2 × 1.8 m, 3.5 m ahead) and the player's controls. It's tagged
  `EditorOnly`, so it never reaches the headset build.

The black hole set:

| Part | What it is |
| --- | --- |
| `Sky`, `Hole/Disk`, `Hole/Shadow`, `Hole/Halo` | the black hole, drawn by its own shaders (`Flummeri/BlackHole/*`) from the textures in `Textures/` |
| `Glass ship` | the ship, from `Glass ship.fbx`: deck, dome, arch, console, yoke |
| `Glass ship/Console glow` | a real-time cyan light at the console |
| `Disk light` | a real-time amber light from the disk, ahead and below |

## Opening and previewing

1. Open `app/` in Unity Hub (Unity 6.7, the version in `ProjectVersion.txt`).
2. In the Project window, open `Assets/Flummeri/Cinema/BlackHole/BlackHole.unity`.
3. Press **Play**. The Game view looks from the viewpoint.
   - Hold the **right mouse button** and move the mouse to look round.
   - **Space** toggles "watching": the neon flickers down and the glass darkens, as when a film plays with the controls hidden.
   - **R** recentres.

Save the scene (Ctrl+S) to keep changes. Changes made while playing are lost when you stop, as everywhere in Unity.

### In the headset over Quest Link

Pressing Play with the headset on shows the set in the headset straight
away, with no build:

1. Install the **Meta Horizon Link** app on the PC and sign in. In it,
   Settings > General, set it as the **OpenXR runtime**.
2. Connect the headset with a USB-C cable (or Air Link), and turn on
   Link in the headset's Quick Settings.
3. In Unity, open the set's scene and press Play. **A** toggles
   watching, a click on the **right thumbstick** recentres.

Only the set plays over Link. The film itself needs the Android build, so
the grey stand-in takes its place.

### In the headset for real

To see it with a film, build and install as usual (the `run-app` skill,
or **FLUMMERI > Build development APK**, then `adb install -r`). New sets
are added to the build automatically.

## Changing the model in Blender

The ship is `Glass ship.fbx`, made from the prototype. Its parts are
named objects (Deck, Dome, Arch, Console, Console_light…).

1. In Blender: **File > Import > FBX**, pick `Glass ship.fbx`.
2. Change what you like. Keep 1 Blender unit = 1 metre, and the deck's
   centre at the origin: that's where the viewer sits.
3. Before exporting, select everything and **Object > Apply > All
   Transforms**.
4. **File > Export > FBX**, over the same file, with:
   - Include: Mesh only (no cameras or lights).
   - Transform: Forward **-Z Forward**, Up **Y Up**, **Apply Scalings: FBX All**, tick **Apply Transform**.
5. Back in Unity, it reimports by itself and the set updates.

Unity matches materials to the FBX's material **names** (`Neon_cyan` uses
`Materials/Neon cyan`, and so on). A new material name in Blender shows up
grey: select `Glass ship.fbx`, open **Materials** in the Inspector, and
pick a Unity material for it under **Remapped Materials**.

Components added in Unity (the neon dimmer, the glass tint, the console
light) are on the scene's copy of the ship. They stay as long as the
object they're on keeps its name in Blender.

## Materials and textures

Use **Universal Render Pipeline/Lit** (Create > Material) for anything
solid. It takes real light and textures.

- **Free textures**: [Poly Haven](https://polyhaven.com/textures) and
  [ambientCG](https://ambientcg.com) (both CC0: anything goes). Download
  1K or 2K JPGs. Put the colour map in **Base Map** and the normal map in
  **Normal Map**. In the normal map's import settings, set **Texture
  Type: Normal map**; use the OpenGL ("GL") normal map, not DirectX. Then
  set **Smoothness** with the slider.
- **Glow (neon)**: tick **Emission** and pick the colour (and an emission
  map if only part should glow, as on the deck). Emission's mode must
  include **Realtime Direct Emission**, or it switches itself off.
- **Dimming while watching**: anything glowing under `Glass ship` dims
  with the rest, through its **Neon Lights** component, and so does any
  light under it. To dim glow elsewhere, add a **Neon Lights** component
  to its parent.
- **Glass**: the dome uses `Flummeri/Glass`, which darkens while
  watching (**Glass Tint** component). **Outside Lights** lists lights
  that shine in through the glass; they dim with it.
- Turn off **Environment Reflections** on shiny materials in a dark set,
  or they reflect Unity's default sky (a bright grey).
- Glow can't bloom (soft light spilling round it). The headset build
  keeps the picture in plain 8-bit colour so the film can show through,
  so glow is as bright as its colour and no more.

## Lights

There are two kinds, and the Quest needs both used carefully:

- **Real-time** lights light things as they move and change (the neon
  flicker, a passing light). Each costs every frame. Keep to **4 per set**
  (a test checks this), with **Shadow Type: No Shadows**.
- **Baked** lighting is worked out once in the Editor and stored as
  textures (lightmaps), so rich light and soft shadows cost almost
  nothing. Use it for everything that doesn't move. Set a light's
  **Mode** to Baked. Tick **Static > Contribute GI** on the objects (never
  **Batching Static**: see the rules below). Then **Window > Rendering >
  Lighting > Generate Lighting**. The ship's FBX already has the second
  set of UVs lightmaps need.

Ambient light and fog are in **Window > Rendering > Lighting >
Environment**. They're saved with the set's scene, and the app puts them
on while the set shows.

Baked **light probes** (for moving objects in baked light) don't follow
when the set is turned to face you, so don't rely on them.

## Stock models

Prefer **FBX**. For `.glb`/`.gltf`, ask for the glTFast package to be added.

- **Free to share** (CC0, or CC-BY with a credit line in
  `THIRD-PARTY-NOTICES.md`): put them in the set's folder, e.g.
  `Cinema/BlackHole/Models/`. They go in the public repo.
- **Paid, or a licence that forbids sharing** (most Asset Store, Fab and
  Sketchfab purchases): put them in `app/Assets/Licensed/<shop>/`. That
  folder is kept out of the public repo; it will live in a private repo,
  like `plan/`, once the first one is bought. Note where each came from
  and its licence in a `README.md` next to it.

When you drop a model in, check its size against the stand-ins (1 unit =
1 m), and look at its triangle count and texture sizes (see below).
Stock models are often far heavier than the Quest needs.

## Rules the app depends on

- Everything goes under the set's root object.
- Nothing between the viewpoint and the screen. The film is on its own
  layer behind the set and only shows through a window cut where the
  screen is, so anything in front of the screen would block it.
- No see-through material drawn after the screen's window (**render
  queue 2800** or later, like plain URP "Transparent" materials at
  3000), or it covers the film. In a see-through material's
  **Advanced Options**, set **Render Queue** to 2799 or lower (water,
  glass, particles).
- Never tick **Batching Static**. Statically batched objects can't move,
  so they'd stay behind when the set turns to face you (static batching
  is off in the build anyway).

## Keeping it fast on the Quest

The film already takes much of the headset's power, so a set gets a
budget. The PlayMode tests (`CinemaTests`) check it:

| | Budget |
| --- | --- |
| Triangles in the set | 150,000 |
| Real-time lights | 4 |
| Largest texture | 2048 px |

Tools:

- **OVR Metrics Tool**: install it on the headset from the Meta Horizon
  Store (free). Turn on its overlay to see frame rate and GPU load while
  you watch a film in the set. Aim for a steady 72 or 90 fps.
- **Unity Profiler**: with the headset on USB and the development build
  running, **Window > Analysis > Profiler**, then pick the headset in the
  target menu. It shows where each frame's time goes.
- **Frame Debugger** (**Window > Analysis > Frame Debugger**): steps
  through every draw in a frame, in the Editor or on the headset.

Fixes, roughly in order:

- Bake the lighting and drop real-time lights.
- Shrink textures: select a texture, open the **Android** tab in its
  import settings, set **Max Size** to 1024 or 512. You rarely see the
  difference in a headset.
- Cut triangles in Blender with the **Decimate** modifier, especially on
  stock models.
- Add a **LOD Group** to detailed objects, so a simpler version is drawn
  when they're far off.
- Fewer materials: each material is at least one draw. Share materials
  between objects where you can.

## A new set

Duplicate `Cinema/BlackHole/BlackHole.unity` into a new folder,
`Cinema/<Name>/<Name>.unity`, and replace the contents under the root
(keep the root's **Cinema Set**, the **Viewpoint** and the preview). The
scene is added to the build automatically. Picking it in Settings needs a
small code change (a new choice and its label), so ask for that.
