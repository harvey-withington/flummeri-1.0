---
name: run-app
description: Run Flummeri Player for Jellyfin (in the Unity Editor or on the Quest 3) or its landing page, and capture a screenshot to see a change rendered. Use when asked to run, preview or screenshot the app or website, or to confirm a UI change works for real.
---

# Run and screenshot Flummeri Player for Jellyfin

A visual check means: produce a PNG, then Read it and actually look at it.
A flat screenshot can confirm layout, text and state. It can't confirm
scale, comfort, stereo depth or 180/360 projection: those need Harvey in the
headset, so say so rather than calling them done.

## The app

### On the Quest 3 (tested 2026-12-12)

Build in batch mode (about 6 minutes cold), then install over USB.
Batch mode fails if an Editor already has `app/` open; don't close one you
didn't start, ask instead.

**Don't launch the app yourself.** Someone is usually wearing the headset,
and launching takes the focus away from whatever they're doing (it cancels
text they're typing in another app). Install, say it's ready, and let them
start it; read the log after they have.

```powershell
$ed = "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe"
& $ed -batchmode -buildTarget Android -projectPath app `
  -executeMethod Flummeri.Editor.QuestBuild.Development -logFile $env:TEMP\flummeri-build.log | Out-Null
adb install -r app\Builds\Android\flummeri.apk
# They start the app in the headset; then:
adb logcat -d -s Unity:*        # look for XR_SESSION_STATE_FOCUSED and no exceptions
```

- **When the headset isn't plugged in** (Harvey testing from elsewhere),
  publish instead of installing: `npm run publish-apk` builds the APK and
  copies it by `scp` to the private destination in
  `plan/build/flummeri-installers.json`, numbered by branch and date, plus
  `flummeri-latest.apk`, and he installs it himself (`-- --skip-build` if
  the APK is already current). Publish after every significant change, and
  log it as `plan/CLAUDE.md` says.
- `QuestBuild.Development` reapplies `QuestProjectSetup.Apply` first (Android,
  IL2CPP, ARM64, Vulkan, OpenXR with the Meta Quest features), so settings
  can't drift. Both are also on the Editor's **FLUMMERI** menu.
- winget's `adb` is on PATH only in shells started after it was installed;
  otherwise use the full path under
  `%LOCALAPPDATA%\Microsoft\WinGet\Packages\Google.PlatformTools_*\platform-tools\`.
- When nobody is wearing the headset, the session drops from FOCUSED to IDLE
  after a few seconds. That's the proximity sensor, not a crash.

### In the Editor (tested 2026-12-12)

The PlayMode smoke test loads `Main` signed out, asserts the server list,
and saves what the head camera sees when `FLUMMERI_CAPTURE_DIR` is set.
In the Editor, no XR loader runs, so the camera sits at the origin and the
panel is placed in front of it.

```powershell
$env:FLUMMERI_CAPTURE_DIR = "$env:TEMP\flummeri-capture"   # must exist
unity test app --mode PlayMode -o $env:TEMP\playmode.xml
# then Read $env:TEMP\flummeri-capture\main-scene.png
```

Screens past sign-in need a session. For now, check those in the headset.

Still to work out: an in-headset capture method that gives a usable
single-eye PNG.

Never close a Unity Editor or stop an app you did not start: Harvey may have
his own session open.

## The website

```bash
node scripts/serve-website.mjs 5181     # background; 5180 may be the user's own
for i in $(seq 1 30); do curl -sf http://localhost:5181/ >/dev/null && break; sleep 1; done
```

## Screenshot with headless Edge

```bash
S="$SCRATCHPAD"    # any writable dir; use the session scratchpad
"/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" \
  --headless=new --disable-gpu --no-first-run --no-default-browser-check \
  --user-data-dir="$S\\edge-profile-$RANDOM" \
  --window-size=1440,900 --hide-scrollbars --virtual-time-budget=5000 \
  --screenshot="$S\\page.png" \
  "http://localhost:5181/"
```

Gotchas:

- Pass Windows-style paths (`C:\...`) to `--screenshot` and `--user-data-dir`;
  a `/c/...` path exits 0 and writes nothing.
- Use a fresh `--user-data-dir` every run. A lingering headless instance on a
  reused profile absorbs the launch: exit 0, no file.
- `--virtual-time-budget` lets fonts and fetches settle first.
- The capture follows the system theme; tokens must cover light and dark.
- Headless Edge will not go narrower than about 500 CSS px. For a phone
  layout, screenshot a wrapper page holding a 390px-wide iframe.

## Stop what you started

Kill by port, and only your own ports:

```bash
pid=$(netstat -ano | grep LISTENING | grep ":5181 " | awk '{print $NF}' | head -1)
[ -n "$pid" ] && taskkill //PID $pid //T //F
```
