# Setup Checklist (for the human) — before Claude Code starts slice 0

Do these once. Claude Code takes over from WP0 afterwards.

## 1. Install

- [ ] **Git** and a **GitHub** account. Create an **empty** repo (no README/.gitignore template, so nothing clashes).
- [ ] **Unity Hub** and **Unity 6.5** (Personal licence). In Unity Hub, check whether 6.5 is an LTS release; either way, note the exact version (e.g. `6000.5.xf1`).
- [ ] Build support module for your OS (Windows Build Support (IL2CPP or Mono) on Windows; Mac Build Support on macOS).
- [ ] A C# IDE with Unity integration (Rider, Visual Studio or VS Code + the Unity extension), so scripts get proper project files.
- [ ] **Claude Code** on the same machine (see the official Claude Code docs for installation).
- [ ] A gamepad for testing (Xbox/PlayStation-style controller).

## 2. Create the project

1. Clone the empty repo to a local folder, e.g. `C:\dev\kadenz` or `~/dev/kadenz`.
2. Unity Hub → New project → **Universal 3D** (URP) template → project name `Kadenz` → location: so that `Assets/` ends up **directly in the repo root** (if Hub creates a subfolder, move its contents up one level).
3. Open it once in Unity 6.5, let it import, close it.
4. Copy the files from this starter pack into the repo root: `CLAUDE.md`, `PROGRESS.md`, `.gitignore`, `.gitattributes`, `docs/`.
5. In Unity: Project Settings → Editor → **Asset Serialization: Force Text**, **Version Control: Visible Meta Files** (both usually default).
6. First commit on `main`: "Initial Unity 6.5 URP project + starter docs". Push. Create branch `slice-0`.

## 3. Unity Editor bridge (MCP) — lets Claude Code drive the Editor

Several community packages connect Claude Code to the Unity Editor (e.g. "MCP for Unity" by CoplayDev, `mcp-unity` by CoderGamester, and others). They are not vetted here. Before installing one:

- [ ] Check it is actively maintained, supports Unity 6.x, and has a licence you are fine with.
- [ ] Prefer one that can: create/modify GameObjects, components, prefabs and scenes, read the console, and **run tests**.
- [ ] Install it via Package Manager (git URL) as its README describes, then register it with Claude Code (`claude mcp add ...` as described in its README), from the repo folder.
- [ ] Remember: it runs code with your Editor's privileges. Use it only in this project.
- [ ] Test: open the project, start Claude Code in the repo folder and ask it to list the objects in the open scene. If that works, the bridge is ready.

(Optional: let Claude Code compare the candidates and recommend one before you install, but you do the installation.)

## 4. Claude Code permissions

- Start Claude Code **inside the repo folder**.
- Allow it to edit files in the repo, run git, and run the Unity editor executable from the command line (for tests/builds). It should not need anything outside the repo.

## 5. Kick-off prompt

Paste this into Claude Code to start:

> Read `CLAUDE.md`, `docs/GAME_BRIEF.md`, `docs/slice-0-crew-room.md` and `PROGRESS.md`. Then start WP0 of slice 0 and continue through the work packages in order. Follow the working agreements in `CLAUDE.md`: decide small details yourself and log them in `PROGRESS.md`, park later-relevant questions in `docs/PARKING_LOT.md`, and only stop for blockers or at the human checkpoints after WP3, WP5 and WP6.

To continue in a later session:

> Read `CLAUDE.md` and `PROGRESS.md`, then continue with the current work package.

## 6. At each checkpoint

- Claude Code tells you how to run host + client. Play 5 minutes, ideally with a second person.
- Give feedback in plain words ("dash too short", "bump feels floaty"). Claude Code updates `HubTuning` and logs it.
