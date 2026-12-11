# 0002. 3D and VR formats are decided by the app, not the server

Status: accepted
Date: 2026-12-12

## Context

Jellyfin only sets `Video3DFormat` from filename tags such as `.3D.HSBS.`,
and has no notion of 180° or 360° video at all. On the home server none of
the items checked carries a 3D format (0 of 79 in the VR library, 0 of 1,738
in Movies). Relying on server metadata would mean every 3D and VR video
plays flat.

## Decision

The app decides each video's format: projection (flat, 180°, 360°) and
stereo layout (mono, side-by-side, over-under). It resolves it in this
order:

1. an override the user set for that item, remembered on the device;
2. detection from filename conventions (`_180_LR`, `_360_TB`, `SBS`,
   `3D.HSBS`, ...);
3. a default for the item's library (e.g. a VR library is 180° SBS);
4. the server's `Video3DFormat`, if set;
5. flat 2D.

## Consequences

- The user can always fix a wrong guess in the player, and the fix sticks.
- Overrides live on the device, so they don't follow the user to another
  device unless they are later synced (e.g. via Jellyfin user data or
  display preferences). That is out of scope for now.
- Detection is pure logic in Core and gets a test table built from real
  filenames.
