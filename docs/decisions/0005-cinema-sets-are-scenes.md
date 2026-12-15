# 0005. Cinema environments are scenes made in the Editor

Status: accepted
Date: 2026-12-15

## Context

The first environment, the black hole, was built in code: meshes, textures
and unlit materials made when a film started. That was quick to prototype,
but Harvey designs the environments and wants to change them by hand:
remodel them in Blender, texture them, light them with real and baked
light, and place stock models. The underwater sets to come will need that
most. None of it can be done to objects that only exist at run time.

## Decision

Each environment is a Unity scene under `Assets/Flummeri/Cinema/<Name>/`,
made and edited in the Editor. Its root has a `CinemaSet`, built round a
`Viewpoint` where the viewer's eyes are. While a flat film plays, the app
loads the scene additively and moves the set as a whole so the viewpoint
lands on the viewer's eyes, facing their front, and unloads it when the
library shows. Every scene under `Cinema/` goes into the build
(`BuildScenes`).

- Models come in as FBX (Blender round-trips them) and are lit with URP
  Lit materials. Shader-drawn parts (the black hole's sky and disk) keep
  their own shaders.
- What changes while the film is watched is a component on the part
  (`NeonLights`, `GlassTint`, through `IWatchingResponder`), so new parts
  join in by being put under the right object.
- The app's scene stays the active scene, so objects the app creates are
  never unloaded with a set. A set's ambient light and fog are copied onto
  its `CinemaSet` when the scene is saved, and applied while it shows.
- A set's scene can be played on its own (`SetPreview`, on an EditorOnly
  object), in the headset over Quest Link: XR for Windows is set up but
  starts only there.

## Consequences

- Harvey can change a set in the Editor and Blender without code, and see
  it in the headset over Link without a build.
- The set moves as a whole to face the viewer. So static batching is off
  (batched meshes can't move), and baked light probes don't follow the
  set. Lightmaps do.
- Environment assets are files in the repo: Git LFS for models, and a
  private store for licensed stock assets (`Assets/Licensed/`, ignored
  here), which the build will need once there are any.
- Adding a set to the Settings choice is still a code change (the enum,
  its scene name and its label).
- PlayMode tests load each set as the app does and check it against the
  Quest budget in `docs/ENVIRONMENTS.md`.
