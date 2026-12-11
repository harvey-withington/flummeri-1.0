# 0003. Play video with Media3 straight into OpenXR composition layers

Status: accepted after Spike 2 on the headset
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

A small Android plugin (`Plugins/Android/FlummeriVideo.androidlib`) wraps
Media3 ExoPlayer (Apache-2.0) and decodes into a surface swapchain shown as
OpenXR composition layers, all from C# (`Flummeri.Rendering`):

- our own OpenXR feature (`SurfaceSwapchainFeature`, enabling
  `XR_KHR_android_surface_swapchain`) creates and destroys the surface
  swapchains, one per video layer, the size of the decoded frame;
- custom layer handlers submit one native layer per eye from that
  swapchain, each eye cropping its half of the frame: a quad for flat 2D and
  3D films, equirect2 for 180° and 360°. Fisheye isn't supported yet;
- the layers sit under the eye buffer, which is composited with its alpha,
  so the controls are drawn over the video.

The player sits behind Core's video player interface (conventions:
Platform adapter), so a fallback can replace it.

## What Spike 2 found

Tried on Quest 3 with 1080p x265, 4K HEVC (Monsters, Inc.) and several 180°
SBS films: hardware HEVC decode (`c2.qti.hevc.decoder`), correct stereo and
180° projection, seeking and audio track choice all work, and the picture is
sharper than the other Quest players tried. 8K 180° hasn't been checked on
its own yet. What it took:

- **Our own swapchains, not Unity's surface path.** Composition layer ids
  are recycled, and Unity's native code handed a new layer the old, stale
  surface (seen as a smeared half-width picture, or a single line). Creating
  the swapchains ourselves, and destroying them a few frames after their
  layer goes, fixed it.
- **An explicit negative layer order.** Left to itself the first layer took
  order 0, over the eye buffer, hiding the controls.
- **HDR off in URP.** The HDR colour format has no alpha, so the eye buffer
  couldn't let the video through.
- **Flattened while the controls show.** Stereo depth can put a subject
  nearer than the controls while they're drawn over it, which the eyes can't
  fuse. While the controls show, both eyes get the left picture (so the
  film looks infinitely far) and a dark shell in the eye buffer dims it.

## Consequences

- Everything stays MIT/Apache and public. Media3 brings MKV, track
  selection, embedded subtitles (drawn by our UI), HTTP seeking and HLS.
- Video is as sharp as the decoder allows, at no GPU cost to the app.
- Costs: native Android and OpenXR code; no GPU post-processing of video
  frames (so "lighting that reacts to the film" must sample something
  cheaper, e.g. a low-res copy or Jellyfin's trickplay images).
- The risk Spike 2 tested, submitting surface-backed equirect layers from a
  Unity 6.7 OpenXR app with Unity UI drawn over them, is retired. The
  fallbacks (Meta's `OVROverlay`, then AVPro Video) aren't needed.
- Upgrading the Composition Layers or OpenXR packages needs a check of our
  handlers: they lean on `OpenXRCustomLayerHandler` internals (per-frame
  `SetActiveLayer`, layer ids, removal order).
