# 0004. uGUI on world-space canvases for in-headset UI

Status: accepted
Date: 2026-12-12

## Context

Decision 0001 left open whether the panels use uGUI or UI Toolkit. Spike 1
needs a server list, Quick Connect and a scrolling poster grid, driven by
controller rays (and later hands) through the XR Interaction Toolkit.

## Decision

Use uGUI with TextMeshPro on world-space canvases, made pointable by XRI's
`TrackedDeviceGraphicRaycaster` and `XRUIInputModule`. Canvas units are
millimetres (scale 0.001). Screens are built in code from shared widgets
(`UiKit`, `StatusMessage`, `PosterCard`, `PosterGrid`) that take every
colour and size from `FlummeriTheme`.

UI Toolkit's world-space panels are newer, and XRI's ray, poke and scroll
support is built and tested against uGUI. The selection prototypes will
mostly be 3D objects rather than panels, so the panel toolkit matters less
than it first seemed.

## Consequences

- Rays, trigger to press, and thumbstick and drag scrolling work through XRI with
  no custom input code.
- Building screens in code keeps them reviewable as text and keeps scene
  files small; a designed screen can still move to a prefab later.
- Layout groups have traps. A layout group with `childForceExpand` on
  reports itself as flexible, and parents then stretch it. `UiKit` sets
  these deliberately; follow its patterns rather than adding raw layout
  groups.
- Revisit if UI Toolkit's world-space support and its XRI integration
  mature, or if text-heavy screens (settings, search) get awkward.
