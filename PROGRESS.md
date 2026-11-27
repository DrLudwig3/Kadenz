# PROGRESS — Kadenz slice 0

*Read this together with `.claude/CLAUDE.md`. A fresh session must be able to continue from this file alone.*

## Status

- **Active WP:** WP7 (network integration test + release build)
- **Branch:** `slice-0` (pushed to `origin`)
- **Mode:** the human asked (2026-11-27) to finish slice 0 **without further human intervention**. The three human checkpoints (after WP3, WP5, WP6) are therefore *deferred*: each one below records what was self-tested, and the "Human review" section lists what a human should still try. Look and feel needs a human; nothing here claims it feels good.

## Work packages

| WP | State | Notes |
|---|---|---|
| WP0 Project skeleton | done | Unity 6000.5.10f1, URP template. Packages: NGO 2.14.0, Transport 6.5.0, Input System 1.20.0, Test Framework 1.7.0, ProBuilder 6.1.4, Multiplayer Play Mode 2.0.2, Pipeline 1.0.1 (editor bridge). asmdefs, `KadenzControls.inputactions`, `HubTuning.asset`, smoke EditMode test. |
| WP1 Core | done | `RoleSlots`, `HubFlow`, `DashState`, `BumpResolver` (swept), `Knockback`, `ZoneArea`, `ZoneTracker`, `Vec2`, all EditMode-tested. |
| WP2 NGO bootstrap | done | `Boot` scene + `Bootstrapper` → persistent `PF_NetworkManager` (`ConnectionController`, IMGUI `ConnectionUI`, `CrewHud`). Host spawns `PF_CrewSession`, loads `Hub_CrewRoom`. Editor host + dev build client see each other walk. |
| WP3 Player controller | done (checkpoint 1 deferred) | `PlayerMotor` (CharacterController, accel, dash, knockback), `PlayerInputReader`, fixed 55° camera, cooldown bar over the head + HUD bar. |
| WP4 Greybox + zones | done | Greybox built by `ContentBuilder` (primitives), `RoleZone` visuals (colour/frame/label/countdown), `CrewRoom`, map table with empty `Interactable` + `Anchor_Interact_MapTable`, `Spawn_01..04`. |
| WP5 Bump | done (checkpoint 2 deferred) | Host-side `BumpReferee` (swept check), owner applies `KnockbackRpc`, replicated stagger wobble, soft push between players. |
| WP6 Flow through network | done (checkpoint 3 deferred) | `CrewSession` runs `RoleSlots`/`HubFlow`/`ZoneTracker` on the host, replicates state, loads `Mission_Stub` and returns; disconnect/rejoin handled. |
| WP7 Net test + build | in progress | `BuildScript` exists (release + dev). |
| WP8 Hand-off | todo | |

## Self-test log (Editor host + development build client, driven through the Pipeline)

Inputs came from a virtual gamepad on each side; the client build was driven through the Pipeline runtime server.

- **Checkpoint 1 (WP3):** walking and dash with gamepad stick/south; dash refused during cooldown (readiness 0.67) and allowed after; host and client see each other's movement. Keyboard (WASD/Space/E), gamepad (stick/South/West), both at once and gamepad hot-plug are covered by `InputBindingTests` (Input System test fixture), not by a real keyboard in play.
- **Checkpoint 2 (WP5):** host dashed into client → client knocked 2.26 m along the dash (planned 2.25 m), stagger replicated. Host dash into client standing in the pilot zone → client knocked out, host reported the pilot zone free (acceptance 7). Found and fixed: at low frame rates a dash could skip past a target (now swept).
- **Checkpoint 3 (WP6):** both zones occupied → countdown 2 s → `Mission_Stub` on both with correct roles → back after 6 s with free zones; Interact in the mission returns early; walking out of a zone during the countdown cancels it; client quitting during the countdown cancels it and frees the zone; a new client joins again and gets slot P2. Found and fixed: shared input map was disabled by a remote player's reader; stale positions after the return could briefly count as zone occupancy; quitting a client now shuts NGO down cleanly first so the host notices immediately.

## How Claude drives the Editor

- `unity` CLI (>= 1.1.0) + `com.unity.pipeline`. Always run from the repo root or pass `--project-path`.
- `unity command editor set_auto_tick --enabled true` keeps the Editor working while unfocused (persisted).
- Recompile: `unity command script recompile`, poll `unity command script recompile_status`; then `unity command console status`.
- Tests: `unity command test run --mode editor --filter Kadenz.Tests.EditMode --filter-type assembly`.
- Content: `unity command script eval 'return Kadenz.Editor.ContentBuilder.BuildAll();'` regenerates materials, prefabs, scenes, build list (menu `Kadenz/Build/Everything`).
- Builds: `Kadenz.Editor.BuildScript.BuildAndReport(true|false)` (dev | release) via `script eval`.
- Two-player run: Play mode (starts from `Boot`), `StartHost(7777)` via eval, then `Builds/WindowsDev/Kadenz.exe -kadenz-join 127.0.0.1`. The dev build carries the Pipeline runtime server: drive it with `unity command script eval --runtime Kadenz.exe` (reflection only; game assemblies are not referenced there).
- A command that hangs usually means a modal dialog in the Editor.

## Assumptions (decided without asking)

- The template's tutorial assets (`Assets/TutorialInfo`, `Readme.asset`) and `SampleScene` stay out of the build list; tutorial assets were removed (contained a PNG; no binaries allowed).
- Multiplayer Play Mode package installed (optional per spec); not needed for the automated tests, which use a dev build instead.
- Extra scene `Boot` (build index 0) holds the debug host/join UI and creates the persistent network manager; this avoids duplicate NetworkManagers when returning to the crew room.
- Dash cooldown is measured from the dash start. The host accepts a dash up to 0.15 s early (`DashValidationTolerance`) to absorb jitter; a rejected dash is cancelled on the owner.
- Zone occupancy is decided on the host by checking each player's centre against the zone square (`ZoneArea`) every frame, instead of physics trigger callbacks. Same effect as a trigger volume on the host's copy, but deterministic and independent of physics sync of owner-moved transforms.
- A player who waits inside an already occupied zone takes it over when the occupant leaves (entry order).
- If the crew pair changes during the countdown, the countdown restarts for the new pair.
- A staggered player cannot be bumped again until the stagger ends (no stun-lock). Only targets ahead of the dash are hit. Knockback direction = normalised sum of dash direction and contact direction. Knockback speed decays linearly to 0 over the stagger (default 9 m/s × 0.5 s = 2.25 m).
- Players do not collide with each other (layer `Player` ignores itself); walking into someone gives a soft push apart (`SoftPushStrength`) instead of a hard block.
- A launched crew member disconnecting during the mission returns everyone to the crew room. Others disconnecting do not affect the mission.
- The whole session (all players, including extras) loads the stub mission scene; extras see "You are watching". Keeping extras in the hub needs additive/per-client scenes and is out of scope.
- Only the launched crew can end the stub mission early (Interact: E / gamepad X).
- Max 4 players (`HubTuning.MaxPlayers`); a 5th connection is refused with a reason.
- `CrewRoom.Active`, `CrewSession.Current` and `CrewPlayer.All` are static scene/session registries (no `Find` at runtime). They are the only static access points.
- Placeholder labels use legacy `TextMesh` with the built-in font and IMGUI for HUD/debug UI (no TextMeshPro, no binary font assets).
- Pipeline runtime server is enabled for **development** builds only (`ENABLE_RUNTIME_PIPELINE_DEV`), for automated tests. Release builds do not contain it.

## Known issues

- An abrupt client crash (no clean quit) is only noticed by the host after Unity Transport's disconnect timeout (~30 s default). The room recovers afterwards (tested).
- The host only notices a client after its scene load finishes; while a dead client delays a scene load, the host waits (NGO behaviour) until the disconnect is detected.

## Next steps

- WP7: PlayMode network integration test with 2 clients (NGO `NetcodeIntegrationTest`), release build without errors.
- WP8: README hand-off.

## Human review (deferred checkpoints)

To be filled in WP8.
