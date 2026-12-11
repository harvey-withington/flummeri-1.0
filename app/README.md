# app

The Unity project. So far it holds only `Assets/Flummeri/Core` (the pure C#
core: Jellyfin client, library queries, 3D/VR format detection) and its
EditMode tests. These build and pass with plain `dotnet` today (see
`dotnet/` and `npm test`). The rest of the Unity project is created in the
first spike, as below; this file then becomes a short guide to the layout.

## Create the project

The Editor is **Unity 6.7 LTS (6000.7.0f1)**; see
`docs/decisions/0001-unity-openxr-quest3.md`. Still open: Unity's **OpenXR
Meta** package (`com.unity.xr.meta-openxr`, vendor-neutral) or the **Meta XR
SDK** on top of OpenXR.

Tooling on a fresh machine (Windows):

```powershell
winget install Unity.UnityHub          # Hub 4 (MSIX), then sign in and activate a Personal licence
irm https://unity.com/install.ps1 | iex   # the `unity` CLI; set UNITY_CLI_SKIP_SETUP=1 first to skip its AI-agent skills
unity install 6000.7.0f1 -m android --cm --accept-eula --set-default
winget install Google.PlatformTools    # adb on PATH
```

1. Create the project in place, around the existing `Assets/Flummeri/`
   (the Hub's New Project wants an empty folder, the command line doesn't):
   `Unity.exe -batchmode -quit -createProject app`, then switch it to URP.
2. Check the Editor has Android Build Support with OpenJDK, SDK and NDK
   (installed by the command above).
3. Packages: OpenXR Plugin + the Meta feature chosen above, XR Composition
   Layers, XR Interaction Toolkit, Input System, Localization, TextMeshPro,
   Test Framework, and `com.unity.nuget.newtonsoft-json` (Core reads JSON
   with it; `Core/link.xml` keeps IL2CPP from stripping the DTOs).
4. Player settings for Android: IL2CPP, ARM64 only, Vulkan, OpenXR with the
   Meta Quest feature group, Quest 3 as the target device.
5. **Cleartext HTTP:** the Jellyfin server is LAN / Tailscale only and plain
   HTTP. Allow it for those hosts only, with an Android
   `network_security_config.xml` (in `Assets/Plugins/Android/`), not a blanket
   "allow HTTP everywhere".
6. Add the other assemblies below, each with a `csc.rsp` holding
   `-nullable:enable`, as Core's has.
7. Add an Editor `BuildScript.BuildQuest` and `scripts/unity.mjs`, then add
   the Unity side to the root `package.json` scripts (the `//` note there
   lists them) and the `run-app` skill.
8. Start the `UI` string table, the `FlummeriTheme` tokens, `ConfirmDialog`
   and toasts on day one; see `docs/UI-CONVENTIONS.md`.

## Layout

```
app/Assets/Flummeri/
  Core/            Flummeri.Core: pure C# 9, no UnityEngine (noEngineReferences)
    Jellyfin/      HTTP seam, auth header, client, DTOs, Quick Connect flow
    Library/       models, item queries: sorting, filtering, paging
    Formats/       3D/VR format: filename detection, resolver (decision 0002)
    Playback/      playback state and Jellyfin reporting (start/progress/stop)
  Platform/        Flummeri.Platform: Unity-side adapters for Core's interfaces
                   (UnityWebRequest transport, storage, image cache, video player)
  Rendering/       stereo and 180/360 projection
  UI/              Flummeri.UI: views, presenters, shared components, Theme
  Cinema/          environments, seating, film-reactive lighting
  Selection/       the 3D film-picking prototypes, one folder each
  Localization/    string tables
  Scenes/
  Editor/          build script and editor tools
  Tests/
    EditMode/      Core tests (NUnit 3): run in Unity and by `npm test`
    PlayMode/      UI and integration smoke tests
```

Core targets what Unity 6 compiles: C# 9 on .NET Standard 2.1. So no
file-scoped namespaces, global usings or `required`; records need the
`IsExternalInit` polyfill in `Core/Polyfills/`. Core doesn't use
`ConfigureAwait(false)`, so continuations come back to Unity's main
thread, where the UnityWebRequest transport has to run.

Third-party plugins (a video player, for instance) go under
`Assets/Plugins/` and are wrapped by an adapter in `Platform/`.
