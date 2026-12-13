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

## Servers and plain HTTP

The Jellyfin server is LAN / Tailscale only, on plain HTTP, and its address
is private. So the server list lives in the private `plan/` repo at
`plan/build/flummeri-servers.json`:

```json
{ "servers": [ { "name": "Home", "url": "http://192.0.2.10:8096" } ] }
```

At build time `AndroidServerConfig` copies it into the APK's assets, and
writes an Android network security config that allows cleartext to those
hosts only. In the Editor the app reads the file straight from `plan/`.
Without it the app builds and runs, offering no servers.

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
                   VideoSurface, the screen's window through whatever
                   surrounds it, the playback stage and dimmer
  Cinema/          Flummeri.Cinema: environments round a flat film, one
                   folder each (BlackHole/), Shared/ parts (the glass
                   ship, meshes, noise), and
                   their unlit shaders in Resources/
  UI/              Flummeri.UI: theme, strings, widgets, components, screens,
                   App/ (FlummeriApp starts the app and moves between screens)
  Localization/    UI.en.csv (source), the UI string table, locale, settings
  Scenes/          Main.unity (generated)
  Editor/          build, settings, scene and string tools
  Tests/
    EditMode/      Core tests (NUnit 3): run in Unity and by `npm test`
    PlayMode/      scene and environment smoke tests with optional screenshots
```

`Assets/Plugins/Android/FlummeriVideo.androidlib` is the Android library
that wraps Media3 ExoPlayer; Gradle fetches Media3 at build time.

Still to come: `Selection/` (one folder per prototype).

An environment is drawn in the eye buffer, over the compositor layer the
film plays on, so the film shows only through the transparent window
`ScreenWindow` cuts where the screen is. Draw environments opaque (alpha 1)
and before the window (render queue below Transparent-200).

Core targets what Unity 6 compiles: C# 9 on .NET Standard 2.1. So no
file-scoped namespaces, global usings or `required`; records need the
`IsExternalInit` polyfill in `Core/Polyfills/`. Core doesn't use
`ConfigureAwait(false)`, so continuations come back to Unity's main
thread, where the UnityWebRequest transport has to run.

Third-party plugins (a video player, for instance) go under
`Assets/Plugins/` and are wrapped by an adapter in `Platform/`.
