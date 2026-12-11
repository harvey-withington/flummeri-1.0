# 0003. Play video with Media3 straight into OpenXR composition layers

Status: proposed, to be accepted or replaced after Spike 2 on the headset
Date: 2026-12-12

## Context

FLUMMERI must play 1080p x265 MKV, 4K HEVC, some AV1 and up to 8K 180°
side-by-side video from Jellyfin, hardware-decoded, with seeking, audio track
choice and ideally embedded subtitles. The repo is public and MIT.

Findings (research, December 2026):

- Both native Quest players studied (prism-vr, MIT; quest-jellyfin-3d) decode
  with MediaCodec/ExoPlayer into an Android Surface that belongs to an OpenXR
  swapchain (`XR_KHR_android_surface_swapchain`), and show it as composition
  layers: one equirect2 layer per eye for 180°/360° (each eye sampling its
  half of the frame), quad or cylinder layers for flat films. The video never
  passes through the app's render resolution, which is how 8K stays sharp.
- Unity on Vulkan can't sample Android's external (OES) video textures, so
  drawing video into a Unity texture means a copy per frame, or GLES.
- **Unity VideoPlayer**: no documented MKV support, no subtitles, audio
  tracks can't change while playing, known Vulkan problems at high
  resolution. Not viable.
- **AVPro Video v3** ($250 Core Mobile to $900 Ultra): MKV, HEVC, AV1, audio
  tracks, stereo and 180/360, but its zero-copy path is GLES-only, MKV
  embedded subtitles aren't supported, and the Asset Store licence is per
  seat and can't be committed to a public repo.
- **Unity XR Composition Layers** (2.4) can take an Android Surface on quad
  and cylinder layers, but not on equirect layers.
- Meta's media requirements list 8192×4096 at 60 fps for 180° 3D SBS, and AV1
  hardware decode on Quest 3.

## Decision

Proposed: a small Android plugin wraps Media3 (ExoPlayer, Apache-2.0) and
decodes into a surface swapchain shown as OpenXR composition layers:

- flat 2D and 3D films: Unity XR Composition Layers' Android Surface on a
  quad or cylinder layer (per-eye layers for 3D);
- 180°, 360° and fisheye: a small native OpenXR feature that submits
  equirect2 layers on the same kind of surface swapchain, one per eye.

The player sits behind Core's video player interface (conventions:
Platform adapter), so a fallback can replace it.

## Consequences

- Everything stays MIT/Apache and public. Media3 brings MKV, track
  selection, embedded subtitles (drawn by our UI), HTTP seeking and HLS.
- Video is as sharp as the decoder allows, at no GPU cost to the app.
- Costs: native Android and OpenXR code; no GPU post-processing of video
  frames (so "lighting that reacts to the film" must sample something
  cheaper, e.g. a low-res copy or Jellyfin's trickplay images).
- The main risk, tested first in Spike 2: submitting surface-backed equirect
  layers from a Unity 6.7 OpenXR app, with Unity UI drawn correctly over
  them. Fallbacks: Meta's `OVROverlay` (external surface, needs the Meta XR
  SDK), then AVPro Video.
