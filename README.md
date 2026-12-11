# Flummeri Player for Jellyfin

A Jellyfin VR player with a superior gelatin-based dessert motif.

FLUMMERI is a Jellyfin client for Meta Quest 3, built in Unity with OpenXR.
It plays 3D films (side-by-side and over-under) and 180° / 360° VR video,
mono or stereo, in cinema environments you can sit in, and lets you pick
what to watch from posters you can browse, sort and pick up.

<!-- Screenshot once there is something to show:
![Flummeri Player for Jellyfin](website/images/screenshot.png) -->

Status: early development. Nothing to install yet.

## Install

Releases will be APKs on
[GitHub Releases](https://github.com/harvey-withington/flummeri-1.0/releases/latest),
sideloaded with [Meta Quest Developer Hub](https://developers.meta.com/horizon/documentation/android-apps/meta-quest-developer-hub)
or `adb install`. The headset needs developer mode on.

## Use

<!-- The two or three things people do first: connect to a server with Quick
Connect, pick a film, set its 3D/VR format if detection got it wrong. -->

## Building

Requirements: Unity 6.7 LTS (6000.7.0f1) with the Android Build Support
module (OpenJDK, Android SDK and NDK), a Quest 3 in developer mode, the .NET 9
SDK, and Node 24 for the npm scripts and the website.

```powershell
npm run check      # build Flummeri.Core as Unity does (C# 9, warnings as errors)
npm test           # Core's tests, with plain dotnet: no Unity licence needed
npm run website    # landing page on http://localhost:5180
```

`npm run dev | build | deploy` (open in Unity, build the Quest APK, install
it) arrive with the Unity project in the first spike (see `app/README.md`).
The npm scripts are the only entry points; VS Code tasks and CI call the
same ones.

| Folder | What |
|---|---|
| `app/` | The Unity project |
| `dotnet/` | Builds and tests the Unity project's pure C# core outside Unity |
| `website/` | The landing page, published to GitHub Pages by `.github/workflows/deploy-pages.yml` |
| `docs/` | In-headset UI conventions and decision records |
| `scripts/` | Build and dev helpers |

## Licence

MIT. Third-party code adapted into this repo is listed, with its licence, in
`THIRD-PARTY-NOTICES.md`.
