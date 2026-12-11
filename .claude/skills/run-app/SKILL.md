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

<!-- Fill in during the first spike, once app/ holds the Unity project, and
test every command here before relying on it:

- In the Editor: a PlayMode test (or an Editor menu item run with
  -executeMethod) that loads a scene with the XR rig replaced by a fixed
  camera, renders it to a RenderTexture and writes a PNG. Runs in batch mode
  without -nographics.
- On the headset: `npm run build && npm run deploy`, launch the app with
  `adb shell am start`, then take a capture with `adb` and pull it. Confirm
  which capture method gives a usable single-eye image on Quest 3.

Never close a Unity Editor or stop an app you did not start: Harvey may have
his own session open. -->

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
