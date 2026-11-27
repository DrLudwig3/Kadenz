# PROGRESS — Kadenz slice 0

*Read this together with `.claude/CLAUDE.md`. A fresh session must be able to continue from this file alone.*

## Status

- **Active WP:** WP2 (NGO bootstrap)
- **Branch:** `slice-0` (pushed to `origin`)
- **Mode:** the human asked (2026-11-27) to finish slice 0 **without further human intervention**. The three human checkpoints (after WP3, WP5, WP6) are therefore *deferred*: at each one, this file records what was self-tested, and the "Human review" section at the end lists what the human should try. Look and feel still needs a human.

## Work packages

| WP | State | Notes |
|---|---|---|
| WP0 Project skeleton | done | Unity 6000.5.10f1, URP template. Packages: NGO 2.14.0, Transport 6.5.0, Input System 1.20.0, Test Framework 1.7.0, ProBuilder 6.1.4, Multiplayer Play Mode 2.0.2, Pipeline 1.0.1 (editor bridge). asmdefs, `KadenzControls.inputactions`, `HubTuning.asset`, smoke EditMode test green. |
| WP1 Core | done | `RoleSlots`, `HubFlow`, `DashState`, `BumpResolver`, `Knockback`, `ZoneArea`, `Vec2`; 48 EditMode tests green. |
| WP2 NGO bootstrap | in progress | |
| WP3 Player controller | todo | checkpoint 1 (deferred) |
| WP4 Greybox + zones | todo | |
| WP5 Bump | todo | checkpoint 2 (deferred) |
| WP6 Flow through network | todo | checkpoint 3 (deferred) |
| WP7 Net test + build | todo | |
| WP8 Hand-off | todo | |

## How Claude drives the Editor

- `unity` CLI (>= 1.1.0) + `com.unity.pipeline`. Always run from the repo root or pass `--project-path`.
- `unity command editor set_auto_tick --enabled true` keeps the Editor working while unfocused (persisted).
- Recompile: `unity command script recompile`, poll `unity command script recompile_status`; then `unity command console status`.
- Tests: `unity command test run --mode editor --filter Kadenz.Tests.EditMode --filter-type assembly`.
- Asset/scene building lives in `Assets/Kadenz/Editor` (menu `Kadenz/...`), run through `unity command script eval`.
- A command that hangs usually means a modal dialog in the Editor.

## Assumptions (decided without asking)

- The template's tutorial assets (`Assets/TutorialInfo`, `Readme.asset`) were removed (contained a PNG; no binaries allowed).
- Multiplayer Play Mode package installed (optional per spec) for two-player testing inside the Editor.
- Dash cooldown is measured from the dash start.
- Zone occupancy is decided on the host by checking each player's centre against the zone square (`ZoneArea`) every tick, instead of physics trigger callbacks. Same effect as a trigger volume on the host's copy, but deterministic and not dependent on physics sync of owner-moved transforms.
- A player who waits inside an already occupied zone takes it over when the occupant leaves (entry order).
- If the crew pair changes during the countdown (e.g. occupant leaves and a waiting player takes over in the same moment), the countdown restarts for the new pair.
- A staggered player cannot be bumped again until the stagger ends (no stun-lock). Only targets ahead of the dash (dot >= 0) are hit. Knockback direction = normalised sum of dash direction and contact direction.
- Knockback speed decays linearly to 0 over the stagger; default impulse 9 m/s × 0.5 s = 2.25 m travel, enough to leave a 2 m zone from its centre.
- A launched crew member disconnecting during the mission returns everyone to the crew room. Others disconnecting do not affect the mission.

## Known issues

- none yet

## Next steps

- WP1: `RoleSlots`, `HubFlow`, `DashState`, `BumpResolver` with EditMode tests.
