// Builds the Quest APK and keeps a copy on a test machine, stamped with the
// date and a sequence number, for testers who install it by hand.
//
//   npm run publish-apk [-- --skip-build] [-- --keep 6]
//
// main's builds are flummeri-<date>-<n>.apk; any other branch's are
// flummeri-<branch>-<date>-<n>.apk (prototype/black-hole →
// flummeri-prototype-black-hole-2026-12-22-001.apk), each with its own
// numbering. Only the newest few of that kind are kept. flummeri-latest.apk
// is always the build published last, whatever its branch.
//
// The destination is private, so it lives outside this repo: in
// plan/build/flummeri-installers.json ({ "host": "user@machine", "folder":
// "installers/flummeri" }) or the FLUMMERI_PUBLISH_HOST and
// FLUMMERI_PUBLISH_FOLDER environment variables. The far side is Windows
// with OpenSSH; the listing and the copies run in its PowerShell.
//
// Prints one JSON line describing the build, for the build log.

import { execFileSync } from "node:child_process";
import { createHash } from "node:crypto";
import { existsSync, readFileSync, statSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";

const root = join(import.meta.dirname, "..");
const app = join(root, "app");
const apk = join(app, "Builds", "Android", "flummeri.apk");

const args = process.argv.slice(2);
const skipBuild = args.includes("--skip-build");
const keepAt = args.indexOf("--keep");
const keep = keepAt >= 0 ? Number(args[keepAt + 1]) : 6;
if (!(keep >= 1)) fail("--keep needs a number of builds, 1 or more.");

function fail(message) {
  console.error(message);
  process.exit(2);
}

function destination() {
  const file = join(root, "plan", "build", "flummeri-installers.json");
  const saved = existsSync(file) ? JSON.parse(readFileSync(file, "utf8")) : {};
  const host = process.env.FLUMMERI_PUBLISH_HOST ?? saved.host;
  const folder = process.env.FLUMMERI_PUBLISH_FOLDER ?? saved.folder;
  if (!host || !folder) fail(`No publish destination: add ${file} or set FLUMMERI_PUBLISH_HOST and FLUMMERI_PUBLISH_FOLDER.`);
  return { host, folder };
}

const git = (...a) => execFileSync("git", a, { cwd: root, encoding: "utf8" }).trim();

function build() {
  const version = readFileSync(join(app, "ProjectSettings", "ProjectVersion.txt"), "utf8").match(/m_EditorVersion: (\S+)/)[1];
  const unity = `C:\\Program Files\\Unity\\Hub\\Editor\\${version}\\Editor\\Unity.exe`;
  if (!existsSync(unity)) fail(`No Unity ${version} at ${unity}.`);
  const log = join(tmpdir(), "flummeri-build.log");
  console.error(`Building the Quest APK with Unity ${version} (log: ${log}). The first build after a branch switch takes a while.`);
  try {
    execFileSync(unity, ["-batchmode", "-buildTarget", "Android", "-projectPath", app,
      "-executeMethod", "Flummeri.Editor.QuestBuild.Development", "-logFile", log], { stdio: "ignore" });
  } catch {
    fail(`The build failed (is the Editor open on app/?). See ${log}.`);
  }
}

const current = git("branch", "--show-current");
if (!current) fail("Check out a branch first: a detached HEAD has no name to publish a build under.");
const branch = current === "main" ? "" : current.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
const prefix = branch ? `flummeri-${branch}` : "flummeri";
const { host, folder } = destination();

if (!skipBuild) build();
if (!existsSync(apk)) fail(`No build at ${apk}.`);

const ssh = (script) =>
  execFileSync("ssh", ["-o", "BatchMode=yes", host, `powershell -NoProfile -Command "${script}"`], { encoding: "utf8" });

// The builds of this kind already there, oldest first. The date right after
// the prefix keeps main's builds apart from a branch's.
const pattern = new RegExp(`^${prefix}-(\\d{4}-\\d{2}-\\d{2})-(\\d{3,})\\.apk$`);
const sequence = (name) => Number(name.match(pattern)[2]);
const builds = ssh(`New-Item -ItemType Directory -Force '${folder}' | Out-Null; Get-ChildItem '${folder}' -Name`)
  .split(/\r?\n/)
  .map((s) => s.trim())
  .filter((s) => pattern.test(s))
  .sort((a, b) => sequence(a) - sequence(b));

const seq = builds.length ? sequence(builds.at(-1)) + 1 : 1;
const date = new Date().toLocaleDateString("en-CA"); // YYYY-MM-DD, local time
const name = `${prefix}-${date}-${String(seq).padStart(3, "0")}.apk`;

execFileSync("scp", ["-q", "-o", "BatchMode=yes", apk, `${host}:${folder}/${name}`], { stdio: "inherit" });
const all = [...builds, name];
const removed = all.slice(0, Math.max(0, all.length - keep));
ssh([`Copy-Item '${folder}/${name}' '${folder}/flummeri-latest.apk' -Force`,
  ...removed.map((f) => `Remove-Item '${folder}/${f}'`)].join("; "));

console.log(JSON.stringify({
  build: seq,
  name,
  branch: current,
  commit: git("rev-parse", "--short", "HEAD"),
  uncommitted: git("status", "--porcelain", "--", "app/Assets/Flummeri", "app/Packages", "scripts") !== "",
  date,
  bytes: statSync(apk).size,
  sha256: createHash("sha256").update(readFileSync(apk)).digest("hex"),
  path: `${folder}/${name}`,
  kept: all.slice(removed.length),
  removed,
}));
