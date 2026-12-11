---
name: conventions
description: Flummeri Player for Jellyfin's contributor conventions - Unity architecture rules, in-headset UI contract, tests and checks, licensing of reference code, and commit message format. Use before changing code in this repo or writing a commit message.
---

# Flummeri Player for Jellyfin conventions

Read this before changing code. The README says what the app is; this says
how changes are made so they fit. The general rules (strict types, localized
strings, design tokens, no native dialogs, ID-keyed state, ~300-line
components, errors shown to the user) come from the global coding
conventions, which are written for web apps; this file says how they apply
in C# and Unity, and holds what is specific to Flummeri.

## Architecture

The project layout is in `app/README.md`. Assembly definitions enforce it:

- `Flummeri.Core` is pure C# with `noEngineReferences: true`. Jellyfin API
  models and flows, library queries, 3D/VR format detection and playback
  reporting live here, and are unit-tested. It never touches UnityEngine.
- Core talks to the outside world through interfaces (HTTP, key-value
  storage, clock, video player) that `Flummeri.Platform` implements with
  Unity APIs or plugins. A new video plugin is a new adapter, not a change
  to Core or UI.
- `Flummeri.UI`, `Cinema` and `Selection` depend on Core and Platform, never
  the other way round. Views stay thin: logic goes in plain C# presenters
  that tests can drive without a scene.
- Selection prototypes are independent of each other so any one can be
  dropped without touching the rest.
- The video format is a value, not a flag soup: projection (flat, 180°,
  360°) × stereo layout (mono, SBS, OU). Resolve it in one place, in this
  order: the item's saved override, the filename convention, the library
  default, the server's `Video3DFormat`, then 2D.

## C# and Unity

- Nullable reference types on in every assembly (`csc.rsp`:
  `-nullable:enable`). No `object` or `dynamic` standing in for a real type;
  JSON is deserialised into typed records.
- Private fields `_camelCase`; serialized fields are `[SerializeField]
  private`, not public. One public type per file.
- Async work uses `async`/`await` with a `CancellationToken` tied to the
  owning object's lifetime. Never block the main thread: a dropped frame in
  the headset is felt, not just seen.
- No `MonoBehaviour` over ~300 lines; split it by responsibility.
- An exception the user should know about ends in the UI (toast or inline
  state, see `docs/UI-CONVENTIONS.md`), not only in `Debug.LogError`.
- Mutable state (downloads, drafts, overrides, selection) is keyed by
  Jellyfin item id, never by list index.

## Jellyfin and secrets

- Every request carries the `Authorization: MediaBrowser Client="FLUMMERI",
  Device=..., DeviceId=..., Version=..., Token=...` header, built in one
  place in Core.
- Log in with Quick Connect, username/password as the fallback. Never use or
  create admin credentials.
- Tokens are stored on the device only, never logged and never committed.
  Server hosts and accounts live in `plan/`, not in this repo.
- Check the server version (`/System/Info/Public`) and work from that
  version's OpenAPI spec rather than from memory.

## Reference code and licences

This repo is MIT. Hotaru (MPL-2.0) and quest-jellyfin-3d (no licence) are
read-only references: learn from their structure and API use, never copy
files or chunks from them. MIT / Apache-2.0 sources (prism-vr, JellyQuest,
questkit) may be adapted with a row in `THIRD-PARTY-NOTICES.md`.

## In-headset UI

`docs/UI-CONVENTIONS.md` is the contract: theme tokens, shared components,
input mapping and comfort rules. Update it in the same change as any shared
component or pattern.

## Tests and checks

Run before calling a change done:

```
npm run check
npm test
```

- Core logic gets EditMode tests (NUnit 3, in `app/Assets/Flummeri/Tests/
  EditMode/`). `npm test` runs them with plain `dotnet` through the
  projects in `dotnet/`, which compile the same files; Unity runs them too.
  Keep them free of UnityEngine so both work. Format detection is tested
  with synthetic names built from the tokens the real libraries use, never
  real titles (the repo is public).
- Core is C# 9 on .NET Standard 2.1, what Unity 6 compiles; `npm run
  check` builds it that way with warnings as errors.
- Shared UI components get a PlayMode smoke test that renders real data and
  asserts the text a user relies on.
- A UI or rendering change is not done until it has been seen: use the
  `run-app` skill. Anything about comfort, scale, stereo or 180/360
  projection is not done until Harvey has tried it in the headset.

## Commit messages

One line: a conventional-commit prefix (`feat`, `fix`, `refactor`, `docs`,
`test`, `chore`, `ci`), then the changes as brief clauses separated by
` / `, no body.

```
feat: Quick Connect login / poster grid sorted by date added
fix: 180° SBS no longer swaps eyes
```

## Documentation

- `README.md` is for people who run or contribute to the app.
- `docs/decisions/` holds decision records; write one when a choice shapes
  the architecture or rules out an alternative (the video player plugin, the
  UI framework, the XR SDK) for a reason a later reader would otherwise have
  to rediscover.
- Requirements and next steps live on the BRUV card. Planning notes and
  TODOs live in `plan/`, never in this repo.
