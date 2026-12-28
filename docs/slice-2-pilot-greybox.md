# Slice 2 — Pilot Greybox (Spec)

*Status: **built 2026-12-26**, all three human checkpoints pending. Differences: section 6. Phase 2 of the roadmap. Goal: **the pilot flies a ship in a top-down field and fires abilities that come from token sequences; the engineer edits those sequences over the network, in a debug panel instead of the later 3D space.** Gate question: does flying and firing feel good? Requires slice 1 (`slice-1-sequence-core.md`).*

## 1. Decisions for This Slice

| Topic | Decision | Status |
|---|---|---|
| Players | **Networked from the start**: pilot and engineer on two machines, launched from the crew room. A solo start (local host, panel in the same window) exists for quick testing | Owner, 2026-12-26 |
| **Network model** | **Only partial state is shared** (section 3). The pilot's machine simulates the combat; the host owns the loadout | Partial state: owner, 2026-12-26. Who owns what: proposed |
| Field | Vertically scrolling, endless, fixed top-down camera; the ship moves freely inside the visible area | Concept C1 (shmup), pilot locked to the field |
| **Aiming** | **Always straight ahead.** The ship does not turn. Each effect has its own firing direction, so single abilities can deviate (the broadsides do) | Owner, 2026-12-26 |
| Trigger inputs | Left mouse / right trigger, right mouse / left trigger, Space / South button | Concept §7; pad buttons proposed |
| Slots | 3, shared by active and passive triggers | Concept §8 |
| Not enough energy | Activations are paid in firing order; one that cannot be paid fizzles visibly, the others still fire. The trigger's cooldown starts anyway | Proposed |
| Collisions | Circle checks in Core (swept for fast shots), no Unity physics | Proposed: deterministic, testable, runs on whichever machine the pilot uses |
| Damage | Hits cost hull points. Token corruption by damage is slice 3 | Roadmap |

## 2. Goal & Acceptance Criteria

1. The ship moves with keyboard and gamepad (both at once, hot-plug), stays inside the field and always faces forward.
2. Pressing a trigger scans its master sequence and fires **every** contained ability in order. Holding the button repeats as soon as the cooldown ends.
3. Each starter ability has a distinct, readable placeholder effect (section 4).
4. Energy: capped store, spent per activation, refilled by Generate energy. Fizzled activations are clearly visible.
5. Passive triggers: "enemy destroyed" and "per 100 damage dealt". Chains run through an event queue with a depth limit; a test proves that a self-feeding chain stops.
6. Enemies: a drifter (flies straight), a shooter (keeps distance, fires slow shots) and a rammer (heads for the ship). Waves come from a seed, so the same seed gives the same spawns.
7. The ship has hull points and brief invulnerability after a hit. At zero the run ends: a crew returns to the crew room, a solo run restarts with one key.
8. **Debug panel (the engineer's screen for now):** edit the master sequence of each slot while flying, swap triggers between slots, load presets, toggle endless energy and invulnerability. Changes reach the pilot over the network and apply at the next activation. The panel also shows cooldowns, energy, hull, what just fired and when the ship is hit. In solo mode, typing in the panel does not steer the ship.
9. HUD: per slot the tokens and cooldown, energy, hull. On firing, the matched tokens light up, so it is visible *why* something fired.
10. **Network:** launching from the crew room brings pilot and engineer into `Mission_Pilot` with the right screens, whichever of them is the host, and back afterwards. If either disconnects, the rest return to the crew room. Flying and firing stay immediate for a pilot who is a client, also with 150 ms simulated latency. Slice 0's tests still pass. `Mission_Pilot` also starts directly with Play in the Editor (solo).
11. All gameplay values are in a `PilotTuning` asset; Core rules are EditMode-tested; a PlayMode test flies, fires and destroys an enemy; a network test changes the loadout on the engineer's side and sees the pilot fire it, with the pilot as host and as client; console clean; the Windows build succeeds.

**Out of scope:** 3D engineer space, terrain and enemies in the engineer's view, token carrying, corruption, sockets, several engineers at once, lobby/relay, reconnecting into a running mission, bosses, rewards, final art, audio, menus.

## 3. Architecture

- `Core/Pilot/`: `ShipState`, `EnergyStore`, `ProjectileSet`, `EnemySet`, `WaveSpawner` (seeded), `AbilityResolver` (activation → effect), `TriggerQueue` (passive chains), `PilotSim` (one `Tick(dt, input)` for everything).
- `Pilot/` (**new asmdef `Kadenz.Pilot`**): scene, input, camera, pooled views for ship/enemies/shots, HUD, debug panel. Views read the simulation and never decide anything.
- `Content/`: ability effect values and wave settings next to the slice 1 library.
- Input: new action map `Pilot` in `KadenzControls`; the crew room map stays as it is.
- `Net/`: `MissionLink`, the only place that sends mission state.
- `PlayModeStartScene` currently sends game scenes to `Boot`; `Mission_Pilot` needs an exception.
- The scene is generated by an editor builder like the crew room, with placeholder primitives.

### What travels over the network

| Direction | Data | How |
|---|---|---|
| Engineer → host → pilot | Loadout: triggers and master sequence per slot, with a revision number | Edit request; host validates and replicates the result |
| Pilot → everyone | Terrain: seed once, scroll position | Rarely; each machine builds the same terrain from it |
| Pilot → everyone | Activation: slot, loadout revision, which matches fired or fizzled | Event |
| Pilot → everyone | Hits on the ship: damage, position | Event; slice 3 turns these into token corruption |
| Pilot → everyone | Hull, energy, cooldowns, run ended | On change |

Enemies, shots and ship movement are **not** sent; they exist only on the pilot's machine. The revision number makes the engineer see the sequence that really fired, even after changing it a moment later. Activation is decided on the pilot's machine, so an edit that arrives after the shot counts for the next one.

**Why this is enough:** in a co-op game nobody needs protecting from the pilot's machine, and the pilot gets zero input delay without prediction. **The price:** if the pilot drops out, the combat state is gone and the mission ends. Slice 3 will probably add a coarse, purely visual feed of enemy positions, so they can appear under the bridges.

## 4. Placeholder Effects (starting values, all tunable)

| Ability | Effect |
|---|---|
| Basic shot | One shot, 10 damage |
| Strong shot | One larger, slower shot, 25 damage |
| Broadside A / B | Three-shot fan to the left / right side, 10 damage each |
| Shield | Absorbs the next hit, lasts 3 s, does not stack |
| Generate energy | +1 energy (store: start 3, maximum 10) |
| Bomb | Slow shell, area explosion, 80 damage; costs 1 energy |
| Attack upgrade | +25 % damage for the attack ending directly before `U`, in the same activation |
| Shield upgrade | The shield it contains lasts twice as long |

Upgrades must be known before the shots leave, so the resolver first collects all activations, applies the upgrades, then fires.

**Starting loadout:** left = `RALAL`, right = `RHXAHL`, third slot = passive "per 100 damage" with `RGL`. A preset swaps the third slot for an active `LSR` on Space, to feel the cost of giving up an active ability.

## 5. Work Packages (in order)

| WP | Task | Done when |
|---|---|---|
| S2-WP1 | Scene, camera, scrolling field, ship movement, `PilotTuning`, solo start | Acceptance 1 → **Checkpoint 1: flying** |
| S2-WP2 | Triggers → matcher → effects, shots, a practice target | Acceptance 2–3 |
| S2-WP3 | Energy, HUD, matched-token highlight | Acceptance 4, 9 |
| S2-WP4 | `MissionLink`, launch from the crew room and return, debug panel with live editing and presets, network test | Acceptance 8, 10 → **Checkpoint 2: firing and rebuilding, two players** |
| S2-WP5 | Enemies, seeded waves, hull, restart | Acceptance 6–7 |
| S2-WP6 | Passive triggers with chain limit | Acceptance 5 |
| S2-WP7 | PlayMode test, build, README, performance check with many shots | Acceptance 11 → **Checkpoint 3: a full run** |

**Human checkpoints:** (1) speed and acceleration. (2) Can you tell what fired and why? Does a denser sequence feel stronger? (3) The gate: do you want another run?

## 6. Built Differently

The owner's goal was extended while implementing: the engineer gets a **walkable deck** instead of a debug panel.

- **Engineering deck** (redesigned 2026-12-28 from the owner's sketch, replacing three parallel bridges): a hull-shaped main deck with a deckhouse and crates, and four gun gondolas, one per slot, with a trigger lever each. The fourth is out of order until an upgrade exists. Tokens are carried, thrown and caught like cans. All players except the pilot are there.
- **Cargo and propellers** (added 2026-12-28): crates the pilot catches become batteries on the stern deck; two propellers take tokens for constant bonuses.
- **Token loss:** hits throw tokens out of the guns (planned for slice 3).
- **No loadout presets.** Endless energy and invincibility are in the Cheat Console on the pilot's machine.
- **No revision number:** the activation report carries the sequence itself.
- **Starting loadout:** left click `LAL` instead of `RALAL`, so the engineer has something to improve.
- **Passive chains:** no event queue; the cooldown and dropping events during it limit them (tested).
- **Solo start** is a button in the crew room; Play still starts from `Boot`.
- **Mission length:** 180 s, then the ship arrives.
- **Not measured:** performance with very many shots.

## 7. Open Points (do not block)

- All numbers: decided by playing.
- Ship silhouette: placeholder shape now; the look exploration in `ART_BIBLE_AND_PROMPTS.md` continues separately.
- Checkpoint 2 with two people is already a first look at slice 3's live conflict.
- Sideways shots through sockets on the engineer's side: parked in `PARKING_LOT.md`.
