# Flummeri Player for Jellyfin

FLUMMERI is a native **Unity + OpenXR** Jellyfin client for **Meta Quest 3**:
full 3D (SBS / OU) and 180° / 360° VR playback, immersive cinema environments
of our own design, and playful 3D ways to pick a film, on top of poster-led
browsing that matches the best Quest Jellyfin apps. (A Jellyfin VR player
with a superior gelatin-based dessert motif: flummery is an old jelly pudding.)

Before changing code here, read the project conventions in
`.claude/skills/conventions/SKILL.md` (or invoke the `conventions` skill):
architecture rules, the in-headset UI contract in `docs/UI-CONVENTIONS.md`,
the checks to run and the commit message format.

- Requirements live on the FLUMMERI project on BRUV. Its ids, how Harvey
  works and the server details are in `plan/CLAUDE.md` (private), imported
  below; nothing about working here relies on one machine's Claude memory.
  `plan/` is a private scratchpad (its own repo, ignored here): nothing
  there is a requirement until it is on a card.
- The Unity project is `app/`. `npm run dev | build | check | test` are the
  entry points once wired (see `app/README.md`).
- Harvey makes the design decisions on the cinema and the selection
  interfaces, and tries prototypes in the headset. Discuss before building
  much.
- Server details (hosts, users) are in `plan/`, never in this repo. Never
  commit a token or password, and never use or create Jellyfin admin
  credentials. Don't change the server's configuration without asking.
- To see a change rendered, use the `run-app` skill.

@plan/CLAUDE.md
