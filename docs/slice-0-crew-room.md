# Slice 0 — Networked Crew Room (Spec)

*First implementable slice of Kadenz. Goal: **two players in one networked room who can walk, dash and bump each other, both stand in their role zones, and the game "starts".** No combat, no sequences, no menus. Everything else builds on this.*

---

## 1. Decisions for This Slice

- **Netcode: Netcode for GameObjects (NGO)** with Unity Transport, direct IP connection for now. Lobby/relay comes later. Keep networking code behind a thin set of own components (spawn, request/response messages, replicated state) rather than scattering NGO calls through game logic, so a later switch (e.g. Photon Fusion 2) stays possible.
- **Unity 6.5, Personal licence.** Pin the exact editor version; don't auto-upgrade.
- **Repo:** GitHub. **No Git LFS for now**: no binary art assets in slice 0.
- **Unity runs on the human's machine; Claude Code pilots it** (Editor open, MCP bridge into the Editor, plus command-line tests).
- **Dash, bump and gamepad support are part of slice 0.** Throwing/pick-up is a stretch goal.
- **Crew are humans** (placeholder capsules for now).
- **Role zones are free to enter and leave:** players walk in and out as they like; nobody is locked in place. The game only starts when both zones are occupied at the same time.
- **Up to 4 players** can be in the crew room (spawn points `Spawn_01..04`); only two role zones exist, extra players just wander. Launch needs exactly the two zone occupants; extras stay in the hub or follow later (out of scope).
- **Map table (future):** the crew room will later contain an interactable map table to choose the next mission. In slice 0 it is a **non-interactive greybox prop**, built so it can become interactable without rework (see `Interactable` below). The stub mission is fixed.

## 2. Goal & Definition of Done

Two players (host + client) join the same session, spawn in the crew room, walk and dash around, and can bump each other. There are two role zones: **Engineer** (at the hatch) and **Pilot** (at the cockpit lift). When both zones are occupied by two different players, a short visible countdown (2 s) runs; if both are still in their zones when it ends, both are transferred to their play areas (stub mission scene showing who is pilot and who is engineer); afterwards the game returns to the crew room.

**Acceptance criteria (all must pass):**
1. Host starts a session; a second instance joins (localhost/LAN). Both see each other, movement is smooth.
2. Movement with keyboard (WASD + dash key) and gamepad (left stick + dash button); fixed 3/4 top-down camera; both devices work at the same time on one machine for testing and can be hot-plugged.
3. **Dash:** short burst of speed in the movement direction (starting values: about 3× speed for 0.2 s, 1.5 s cooldown), visible cooldown feedback.
4. **Bump:** a dashing player who hits another player knocks them back (impulse, short stagger about 0.5 s, no damage). The host decides the outcome so both screens agree. Normal walking into someone only pushes softly (no knockback).
5. **Zones:** a zone counts as occupied while a player stands inside it. Each zone holds at most one player (first come, first served; a second player entering an occupied zone is not counted for the role). A player is in at most one zone. Walking out frees the zone immediately. Zones show clearly whether they are free or occupied and by whom (colour/outline, name tag).
6. **Countdown:** when both zones are occupied by two different players, a visible 2 s countdown starts for both (on the zones and on screen). It cancels immediately if either player leaves their zone, is bumped out of it, or disconnects.
7. **Bump interaction:** a bump that pushes someone out of a zone frees it and cancels a running countdown, so bumping can be used to grab or disrupt a role.
8. **Launch:** when the countdown ends with both zones still occupied, both players load the stub mission scene with the correct roles; after a key press/timer they return to the crew room and zones are free again.
9. A player disconnecting frees their zone and cancels a running countdown; the room keeps working. Joining again works.
10. Automated tests pass: zone/role/flow state machine and bump rules (EditMode) and a network integration test with 2 clients (NGO's test helpers).
11. Project builds a standalone player for the development machine's OS without errors.

**Stretch (after 1–11):** pick up and throw one prop (teacup).
**Out of scope:** menus/lobby UI, final art, audio, combat, sequence engine, character customisation, rebinding, mission selection (map table interaction).

## 3. Architecture

```
Assets/Kadenz/
  Core/        (asmdef, no UnityEngine) RoleSlots, HubFlow state machine, BumpResolver, DashState
  Net/         NGO bootstrap, spawning, replicated state wrappers, request/response messages
  Hub/         crew room scene, RoleZone triggers, Interactable base, player controller, camera, input
  MissionStub/ placeholder mission scene
  Editor/      build script, editor tooling
  Tests/       EditMode + PlayMode tests
```

- **Core (pure C#, tested):** `RoleSlots` (Pilot/Engineer occupancy from "player X is inside zone Y" reports), `HubFlow` (Idle → Counting → Launching → InMission → Returning), `DashState` (cooldown, active window), `BumpResolver` (who bumps whom, direction, strength, stagger duration). Timers injected so tests are deterministic.
- **Net (NGO):** the host is the authority for zone occupancy, flow and bump outcomes. Zone enter/exit is detected on the host from player positions (trigger volumes on the host's copy), so clients cannot claim a zone they are not standing in. Dash is a client request validated by the host (cooldown); bump results are computed by the host and replicated. Replicated with `NetworkVariable`s. Player movement uses an owner-authoritative `NetworkTransform` for now (low stakes); knockback arrives as a host-sent result. Connection by IP and port via Unity Transport.
- **Hub:** `RoleZone` trigger volumes (role, anchor, visuals), `PlayerController` (kinematic character controller; applies host-sent knockback), fixed camera rig.
- **Interactable (prepared, unused in slice 0):** a small base component/interface for usable things (named interaction anchor, "interact" request routed to the host, host-side handler). The map table gets `Anchor_Interact_MapTable` and the component with no behaviour yet, so later mission selection, pipe-post terminals and prop pick-up reuse one mechanism. The Input action map reserves `Interact`.
- **Input:** new Input System, one action map (Move, Dash, reserved Interact/Throw), keyboard and gamepad schemes.
- **Tuning:** all gameplay numbers in a `HubTuning` ScriptableObject.
- Scene flow: NGO scene management, host-driven switch (additive loading optional).

## 4. Greybox Scene

Primitive/ProBuilder shapes with final footprints (art replaces them via prefab variants later): floor 12 × 8 m, four low walls (camera-friendly), hatch block on the left with a clearly marked zone (about 2 × 2 m) in front, lift cylinder on the right with a clearly marked zone (about 2 × 2 m), map table block in the centre/back (large enough that several players can stand around it), a few crates and stools as obstacles. Named anchors (`Anchor_Zone_Engineer`, `Anchor_Zone_Pilot`, `Anchor_Interact_MapTable`, `Spawn_01..04`). Zones change colour/outline when occupied and show the countdown. Placeholder capsule players with distinguishable colours, a name tag, a dash trail and a stagger wobble. Characters are about 1.2–1.4 m tall (chunky proportions later), so size doors and zones accordingly.

## 5. Work Packages (in order)

| WP | Task | Done when |
|---|---|---|
| WP0 | Project skeleton: verify Unity 6.5 project (URP), packages (NGO, Unity Transport, Input System, Test Framework, ProBuilder), assembly definitions, `.gitignore`/`.gitattributes` in place, force-text serialization + visible meta files, Input Actions asset, `HubTuning` asset, editor bridge verified | Project opens, compiles, an empty EditMode test runs |
| WP1 | `Core`: `RoleSlots`, `HubFlow`, `DashState`, `BumpResolver` + EditMode tests (enter/leave zones, one-player-per-zone, one-zone-per-player, countdown start/cancel, disconnect, dash cooldown, bump direction, bump out of zone) | Tests green |
| WP2 | NGO bootstrap: host/join debug UI (IP + port), player prefab spawn, movement sync | Two instances see each other walk (acceptance 1) |
| WP3 | Player controller with input: move, dash, gamepad + keyboard, camera | Acceptance 2–3 → **Checkpoint 1** |
| WP4 | Crew room greybox scene (including map table prop and empty `Interactable`), `RoleZone` volumes and visuals | Zones visible, host detects who stands inside (acceptance 5) |
| WP5 | Bump: host-resolved knockback, stagger, bump out of zone | Acceptance 4, 7 → **Checkpoint 2** |
| WP6 | Wire `RoleSlots`/`HubFlow` through the network, countdown UI, stub mission scene and return, disconnect handling | Acceptance 6, 8–9 → **Checkpoint 3** |
| WP7 | Network integration test with 2 clients, build script | Acceptance 10–11 |
| WP8 | Hand-off: README, anchor/prefab conventions for art swap, known issues | A human can onboard in 10 minutes |

Stretch WP9: pick up and throw one prop.

**Human checkpoints:** stop after WP3, WP5 and WP6, explain how to run the build and what to look at, wait for feedback.

## 6. Working Notes

- **Editor bridge:** create scenes, prefabs and components through the MCP bridge, never by hand-writing YAML.
- **Tests from the command line** only when the project is closed in the Editor (Unity locks the project); otherwise run them through the bridge.
- **Two-player runs:** Editor as host and a standalone build as client, or Multiplayer Play Mode (Unity 6.3+, Windows/macOS).
- **Feel and look** cannot be judged by the agent; that is what the checkpoints are for.

## 7. Open Points (do not block on these)

- Dash/bump/countdown numbers: starting values, tuned at the checkpoints.
- Join flow: debug host/join buttons only; lobby/relay later.
- Everything else small: decide, log in `PROGRESS.md` → Assumptions, or park in `docs/PARKING_LOT.md`.
