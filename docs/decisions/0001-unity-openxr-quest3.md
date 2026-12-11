# 0001. Native Unity + OpenXR app for Meta Quest 3

Status: accepted
Date: 2026-12-12

## Context

No Jellyfin app on the Quest offers working 3D, VR180 and cinema
environments together. The best one, Hotaru, is a good browser and player
but has none of the three. The features that set FLUMMERI apart are spatial:
stereo and 180/360 projection, environments with seating and lighting, and
3D ways to pick a film. A 2D panel app (Android views or a web client) can't
deliver those.

## Decision

FLUMMERI is a native Unity app using OpenXR, targeting Meta Quest 3 only to
start with. Browsing must match Hotaru's; the 3D features are where it
stands out.

The Editor is Unity 6.7 LTS (6000.7.0f1, released 2026-12-09), chosen over
6.3 LTS for its longer support window so the project doesn't face a major
upgrade mid-way. It is a brand-new LTS: if a plugin the spikes need doesn't
support it yet, dropping to 6.3 LTS is cheap while the project is still a
spike.

Still open, to settle in the first spikes and record here or in a new
record: Unity's OpenXR Meta package versus the Meta XR SDK; uGUI versus UI Toolkit for world-space panels; and the video player
(AVPro Video, an ExoPlayer/Media3 bridge like prism-vr's, or Unity's
VideoPlayer), chosen on hardware decoding of HEVC, AV1 and 8K, seeking,
audio track choice, cost and licence.

## Consequences

- Environments and selection prototypes are quick to iterate in the Editor
  and headset.
- Video is the main risk: Unity's own VideoPlayer is unlikely to handle 8K
  VR180 and track selection, so a plugin or a native bridge is probably
  needed. Spike 2 tests this before anything else depends on it.
- Builds need the Unity Editor, so CI needs a Unity licence (e.g. GameCI)
  before it can build or test; until then checks run locally.
- Other headsets are possible later through OpenXR, but nothing is designed
  for them yet.
