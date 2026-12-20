// Copies the Quest build to the machine testers install from, over scp.
//
// The destination is private, so it lives outside this repo: in
// plan/build/flummeri-installers.json ({ "host": "user@machine", "folder":
// "installers/flummeri" }) or the FLUMMERI_PUBLISH_HOST and
// FLUMMERI_PUBLISH_FOLDER environment variables. The remote machine is
// Windows with OpenSSH, so the listing and copy run in its PowerShell.
//
// Each build is kept as flummeri-<branch>-<date>-<n>.apk, and
// flummeri-latest.apk is always the most recent one.

import { execFileSync } from "node:child_process";
import { existsSync, readFileSync, statSync } from "node:fs";
import { join } from "node:path";

const root = join(import.meta.dirname, "..");
const apk = join(root, "app", "Builds", "Android", "flummeri.apk");

function destination() {
  const file = join(root, "plan", "build", "flummeri-installers.json");
  const saved = existsSync(file) ? JSON.parse(readFileSync(file, "utf8")) : {};
  const host = process.env.FLUMMERI_PUBLISH_HOST ?? saved.host;
  const folder = process.env.FLUMMERI_PUBLISH_FOLDER ?? saved.folder;
  if (!host || !folder) {
    throw new Error(`No publish destination: add ${file} or set FLUMMERI_PUBLISH_HOST and FLUMMERI_PUBLISH_FOLDER.`);
  }
  return { host, folder };
}

const git = (...args) => execFileSync("git", args, { cwd: root, encoding: "utf8" }).trim();
const ssh = (host, script) =>
  execFileSync("ssh", ["-o", "BatchMode=yes", host, `powershell -NoProfile -Command "${script}"`], { encoding: "utf8" });

if (!existsSync(apk)) throw new Error(`No build at ${apk}: build the Quest APK first.`);
const builtAt = statSync(apk).mtime;
const committedAt = new Date(git("log", "-1", "--format=%cI"));
if (builtAt < committedAt) {
  console.warn(`Warning: the APK (${builtAt.toLocaleString()}) is older than the last commit (${committedAt.toLocaleString()}).`);
}

const { host, folder } = destination();
const branch = git("rev-parse", "--abbrev-ref", "HEAD").split("/").pop();
const date = new Date().toLocaleDateString("en-CA"); // YYYY-MM-DD, local time
const prefix = `flummeri-${branch}-${date}-`;

ssh(host, `New-Item -ItemType Directory -Force '${folder}' | Out-Null`);
const taken = ssh(host, `Get-ChildItem '${folder}' -Name`)
  .split(/\r?\n/)
  .filter((name) => name.startsWith(prefix))
  .map((name) => Number.parseInt(name.slice(prefix.length), 10))
  .filter(Number.isFinite);
const name = `${prefix}${String(Math.max(0, ...taken) + 1).padStart(3, "0")}.apk`;

console.log(`Copying ${apk} to ${host}:${folder}/${name}`);
execFileSync("scp", ["-q", "-o", "BatchMode=yes", apk, `${host}:${folder}/${name}`], { stdio: "inherit" });
ssh(host, `Copy-Item '${folder}/${name}' '${folder}/flummeri-latest.apk' -Force`);
console.log(`Published ${name} (also as flummeri-latest.apk).`);
