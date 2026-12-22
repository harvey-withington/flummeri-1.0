# app

The Unity project: **Unity 6.7 LTS (6000.7.0f1)**, URP, OpenXR, for Quest 3
(see `docs/decisions/`). Open this folder in Unity Hub.

## A fresh machine (Windows)

```powershell
winget install Unity.UnityHub          # Hub 4 (MSIX), then sign in and activate a Personal licence
irm https://unity.com/install.ps1 | iex   # the `unity` CLI; set UNITY_CLI_SKIP_SETUP=1 first to skip its AI-agent skills
unity install 6000.7.0f1 -m android --cm --accept-eula --set-default
winget install Google.PlatformTools    # adb on PATH
```

Everything else is committed: packages, project settings, the TextMeshPro
essentials, the XR Interaction Toolkit Starter Assets and the generated
scene. The **FLUMMERI** menu (and `-executeMethod` in batch mode) holds the
tools that made them, to rerun after a package upgrade:

| Menu | Method | Does |
|---|---|---|
| Apply Quest project settings | `Flummeri.Editor.QuestProjectSetup.Apply` | Android, IL2CPP, ARM64, Vulkan, min API 32, OpenXR with the Meta Quest features, HTTP allowed |
| Build development APK | `Flummeri.Editor.QuestBuild.Development` | Applies the settings, then builds `Builds/Android/flummeri.apk` |
| Generate main scene | `Flummeri.Editor.MainSceneBuilder.Generate` | `Scenes/Main.unity`: XR rig, event system, room, app |
| Setup › Sync UI strings from CSV | `Flummeri.Editor.StringTableSync.Sync` | Makes the `UI` string table match `Localization/UI.en.csv` |
| Setup › Import … | `Flummeri.Editor.ProjectBootstrap.*` | TextMeshPro essentials, XRI Starter Assets |

To hand a build to a tester who installs it themselves, `npm run
publish-apk` builds `Builds/Android/flummeri.apk` (or not, with `--
--skip-build`) and copies it over `scp` to a Windows machine with OpenSSH,
as `flummeri-<date>-<n>.apk` from `main` or `flummeri-<branch>-<date>-<n>.apk`
from another branch, plus `flummeri-latest.apk`. It keeps the newest six of
each (`-- --keep <n>`) and prints the build as one JSON line. The destination is private: it's read from
`plan/build/flummeri-installers.json` (`{ "host": "user@machine",
"folder": "installers/flummeri" }`) or the `FLUMMERI_PUBLISH_HOST` and
`FLUMMERI_PUBLISH_FOLDER` environment variables.

## Servers and plain HTTP

Servers are added in the app (found on the network, or by address) and
kept on the headset with the user signed in to each; one server's home and
Tailscale addresses are one server, known by Jellyfin's id. Our own server
is LAN / Tailscale only, on plain HTTP, and its address is private, so the
servers built into a build live in the private `plan/` repo at
`plan/build/flummeri-servers.json`, offered on the Servers screen:

```json
{ "servers": [ { "name": "Home", "url": "http://192.0.2.10:8096" } ] }
```

At build time `AndroidServerConfig` copies it into the APK's assets, and
writes an Android network security config that allows plain HTTP to any
host, since a server the user adds is usually plain HTTP too (decision
0006). In the Editor the app reads the file straight from `plan/`. Without
it the app builds and runs, offering no built-in servers.

## Layout

```
app/Assets/Flummeri/
  Core/            Flummeri.Core: pure C# 9, no UnityEngine (noEngineReferences)
    Jellyfin/      HTTP seam, auth header, client, DTOs, Quick Connect flow
    Library/       models, item queries, the paging library browser
    Formats/       3D/VR format: filename detection, resolver (decision 0002)
    Session/       saved session and device id, over the Storage/ seam
    Servers/       the bundled server list
    Playback/      the video player interface, its snapshot, eye layout
  Platform/        Flummeri.Platform: UnityWebRequest transport, PlayerPrefs
                   store, poster image loader, bundled server list,
                   AndroidVideoPlayer (the Media3 plugin's adapter)
  Rendering/       Flummeri.Rendering: video on OpenXR composition layers
                   (decision 0003): surface swapchains, layer handlers,
                   VideoSurface, the playback stage and dimmer
  UI/              Flummeri.UI: theme, strings, widgets, components, screens,
                   App/ (FlummeriApp starts the app and moves between screens)
  Localization/    UI.en.csv (source), the UI string table, locale, settings
  Scenes/          Main.unity (generated)
  Editor/          build, settings, scene and string tools
  Tests/
    EditMode/      Core tests (NUnit 3): run in Unity and by `npm test`
    PlayMode/      scene smoke test with an optional screenshot
```

`Assets/Plugins/Android/FlummeriVideo.androidlib` is the Android library
that wraps Media3 ExoPlayer; Gradle fetches Media3 at build time.

Still to come: `Cinema/` and `Selection/` (one folder per prototype).

Core targets what Unity 6 compiles: C# 9 on .NET Standard 2.1. So no
file-scoped namespaces, global usings or `required`; records need the
`IsExternalInit` polyfill in `Core/Polyfills/`. Core doesn't use
`ConfigureAwait(false)`, so continuations come back to Unity's main
thread, where the UnityWebRequest transport has to run.

Third-party plugins (a video player, for instance) go under
`Assets/Plugins/` and are wrapped by an adapter in `Platform/`.
