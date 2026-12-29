# PROGRESS — Kadenz

*Read this together with `.claude/CLAUDE.md`. A fresh session must be able to continue from this file alone.*

## Status

- **Slices 1 and 2 are built (2026-12-26)**, including a walkable engineering deck. All human checkpoints are pending. Best guesses for the owner to confirm: `docs/OPEN_QUESTIONS.md`.
- **Engineers' ship rebuilt (2026-12-28)** from the owner's sketch, see "Airship layout" below. Next: the owner tries it (navigation with the lower rear gondolas, throwing, size).
- **Cargo and propellers added (2026-12-28)** on the owner's request, see "Cargo and propellers" below.
- **Slice 3 is planned, not started (2026-12-29):** `docs/slice-3-run-and-upgrades.md` (run, charge, upgrades, destinations, triggered propellers) is a draft waiting for the owner's approval. Do not build it before that.
- **Slice 0:** treated as done by the owner (2026-12-26); the two-person playtest is still to come.
- **Active WP:** none. Slice 0 is complete (WP0–WP8 done). First human feedback round (2026-11-28) applied, see "Feedback round 1", plus the requested crew room toys (vending machine, carrying, drinking, throwing, catching). Waiting for the next playtest.
- **History and reasons:** `docs/design/DECISION_LOG.md` records every request, decision and lesson learned (planning and implementation).
- **Branch:** `slice-2` (branched from `slice-1`, from `slice-0`; pushed to `origin`)
- **Mode:** the human asked (2026-11-27) to finish slice 0 **without further human intervention**. The three human checkpoints (after WP3, WP5, WP6) are therefore *deferred*: each one below records what was self-tested, and the "Human review" section lists what a human should still try. Look and feel needs a human; nothing here claims it feels good.

## Work packages

| WP | State | Notes |
|---|---|---|
| WP0 Project skeleton | done | Unity 6000.5.10f1, URP template. Packages: NGO 2.14.0, Transport 6.5.0, Input System 1.20.0, Test Framework 1.7.0, ProBuilder 6.1.4, Multiplayer Play Mode 2.0.2, Pipeline 1.0.1 (editor bridge), Cheat Console 0.2.0 (owner's package, added later). asmdefs, `KadenzControls.inputactions`, `HubTuning.asset`, smoke EditMode test. |
| WP1 Core | done | `RoleSlots`, `HubFlow`, `DashState`, `BumpResolver` (swept), `Knockback`, `ZoneArea`, `ZoneTracker`, `Vec2`, all EditMode-tested. |
| WP2 NGO bootstrap | done | `Boot` scene + `Bootstrapper` → persistent `PF_NetworkManager` (`ConnectionController`, IMGUI `ConnectionUI`, `CrewHud`). Host spawns `PF_CrewSession`, loads `Hub_CrewRoom`. Editor host + dev build client see each other walk. |
| WP3 Player controller | done (checkpoint 1 deferred) | `PlayerMotor` (CharacterController, accel, dash, knockback), `PlayerInputReader`, fixed 55° camera, dash-ready dot over the head (was a cooldown bar until feedback round 1). |
| WP4 Greybox + zones | done | Greybox built by `ContentBuilder` (primitives), `RoleZone` visuals (colour/frame/label/countdown), `CrewRoom`, map table with empty `Interactable` + `Anchor_Interact_MapTable`, `Spawn_01..04`. |
| WP5 Bump | done (checkpoint 2 deferred) | Host-side `BumpReferee` (swept check), owner applies `KnockbackRpc`, replicated stagger wobble, soft push between players. |
| WP6 Flow through network | done (checkpoint 3 deferred) | `CrewSession` runs `RoleSlots`/`HubFlow`/`ZoneTracker` on the host, replicates state, loads `Mission_Stub` and returns; disconnect/rejoin handled. |
| WP7 Net test + build | done | `CrewRoomNetworkTests` (NGO `NetcodeIntegrationTest`, host + 2 clients, real prefabs and crew room): 5 tests, green 3 runs in a row. Release build (`Builds/Windows`) 0 errors / 0 warnings; release host + dev client smoke-tested. |
| WP8 Hand-off | done | `README.md`: onboarding, controls, tuning, layout, art swap conventions, tests/builds, known issues. |

## Slices 1 and 2 (2026-12-26)

| WP | State | Notes |
|---|---|---|
| S1-WP1 Matcher, S1-WP2 Linter | done | `Core/Sequences`, `SequenceTests` |
| S1-WP3 Library assets | done | `Kadenz.Content`; `AbilityLibrary.asset`, `MissionTuning.asset`; created by `MissionAssets` only when missing, never overwritten |
| S1-WP4 Triggers, loadout | done | `Loadout`, cooldown in `TriggerConfig` |
| S1-WP5 Sequence Lab | done (checkpoint pending) | Menu `Kadenz/Sequence Lab` |
| S2-WP1..3, 5, 6 Pilot | done (checkpoints pending) | `Core/Pilot/PilotSim`; views and HUD in `Kadenz.Pilot` |
| S2-WP4 Network | done | `Net/MissionLink`; engineering deck instead of the debug panel (`Hub/Engineering`) |
| S2-WP7 Tests, build | done | Performance with very many shots not measured |

**How it fits together:** `CrewSession` runs the flow and decides who walks (`IsWalking`). In `Mission_Airship`, `MissionView` picks the camera; on the pilot's machine it runs a `PilotRunner` (= `PilotSim` + `MissionLink`). The deck is a `CrewRoom` without zones plus an `EngineeringDeck`. Solo flight = one player with both roles (`HubFlow.LaunchSolo`).

**Self-tested:**
- Editor host as engineer + dev build as pilot through a proxy with 75 ms each way (round trip ~180 ms): launch through the zones, real key presses to build `LALAL`, the pilot's build fires it, status and ground arrive, return, relaunch with a fresh loadout, pilot quits → crew room. Console clean.
- The other way round (Editor host = pilot, build = engineer), also with two processes: the engineer builds `LALAL` with key presses in the build, the pilot fires it, a hit throws the `X` out of a rack and it lies on the engineer's bridge.
- Solo flight and seat change in the Editor; views checked on screenshots.
- **Not tried:** a human playing it, real mouse and gamepad in the cockpit (bindings are covered by `PilotMap_...`), two real machines, 3–4 players in a real session.

## Airship layout (2026-12-28)

- Built by `Editor/EngineeringDeckBuilder.cs`: `s_hull` (outline), `s_gondolas` (position, height, bridge per slot). `+Z` is the bow.
- The loadout decides what the ship can do: the length of a slot's sequence is its number of open sockets, an empty sequence means the gondola is out of order (`EngineeringDeck.Show`). Both are replicated in `LoadoutState`, so upgrades only have to change the loadout.
- `MissionView` lets the deck camera follow the engineer. `CrewToken` brakes tokens on the host when they land.
- Self-tested: EditMode 147/147, PlayMode 29/29 (new: floor below every place to stand, throws from the railing onto each working gondola, a repaired fourth gondola and an 8-socket gun over the network). A character walked to all crates, levers and sockets with stick input, 48 of 48 points. Two processes (Editor = pilot host, dev build = engineer, direct connection): the engineer built `LALAL` and threw a token across the gap onto the catwalk, requests sent from the client by script, not by key presses.
- **Not tried:** a human playing it; whether the size, the ramps and the throwing work in practice.

## Cargo and propellers (2026-12-28)

- **Cargo:** `PilotSim` lets crates drift down (own random sequence, waves unchanged) and reports `CargoCaught` → `MissionLink.ReportCargoCaught` → host spawns `PF_Battery` above the stern (`CrewSession.HostDropBattery`). Batteries are carried like cans (`CanSupply`), `MachineRoom` takes them in, `MissionLink.Batteries` counts them for the whole session. Nothing spends them yet.
- **Propellers:** rows 4 and 5 of `Loadout` (after the slots), up to 4 sockets each, 3 at the start; same sockets, swapping, spilling and replication as the guns. What the tokens do is only in `PropellerBonus`, so another use replaces that one file and its calls in `PilotSim`.
- Players start and come back between the deckhouse and the stern deck, so the landing place stays free. `LandingBrake` (from `CrewToken`) also brakes batteries.
- Self-tested: tests below; in the Editor a character picked up a battery, delivered it, reached all six propeller sockets and inserted a token, all with controller input. Host and clients run in one process in the network tests; no separate two-process run for this change.
- **Not tried:** a human playing it; how risky catching cargo is; balance with bonuses (the bot numbers in `OPEN_QUESTIONS.md` are without propeller tokens).
- Assumptions: a battery that falls overboard, or is not delivered when the mission ends, is lost. A lost mission does not cost stored batteries.

## Self-test log (Editor host + development build client, driven through the Pipeline)

Inputs came from a virtual gamepad on each side; the client build was driven through the Pipeline runtime server.

- **Checkpoint 1 (WP3):** walking and dash with gamepad stick/south; dash refused during cooldown (readiness 0.67) and allowed after; host and client see each other's movement. Keyboard (WASD/Space/E), gamepad (stick/South/West), both at once and gamepad hot-plug are covered by `InputBindingTests` (Input System test fixture), not by a real keyboard in play.
- **Checkpoint 2 (WP5):** host dashed into client → client knocked 2.26 m along the dash (planned 2.25 m), stagger replicated. Host dash into client standing in the pilot zone → client knocked out, host reported the pilot zone free (acceptance 7). Found and fixed: at low frame rates a dash could skip past a target (now swept).
- **Checkpoint 3 (WP6):** both zones occupied → countdown 2 s → `Mission_Stub` on both with correct roles → back after 6 s with free zones; Interact in the mission returns early; walking out of a zone during the countdown cancels it; client quitting during the countdown cancels it and frees the zone; a new client joins again and gets slot P2. Found and fixed: shared input map was disabled by a remote player's reader; stale positions after the return could briefly count as zone occupancy; quitting a client now shuts NGO down cleanly first so the host notices immediately.

## Feedback round 1 (human playtest, 2026-11-28)

| Feedback | Change |
|---|---|
| Walk speed ok, acceleration too slow | `Acceleration` 40 → 80 |
| Dash length ok, cooldown too long and too prominent | `DashCooldown` 1.5 → 0.9 s (−40 %). Cooldown bar over the head and HUD bar removed; a small white dot over your own head shows "dash ready" |
| Camera fine | unchanged |
| Stagger wobble too wild/undirected | Body now leans ~32° into the knockback direction (replicated), holds briefly, then a damped wiggle back upright (`PlayerVisuals`, cosmetic fields) |
| Small cylinders should react to dashes | Stools are host-simulated physics props (`DashableProp`, NGO `NetworkRigidbody`): dash = kicked away with lift and tumble, walking into them slides them |
| Bug: dash out of the room, slow fall | Cause: the default cylinder collider is a capsule, so a dash slid up onto a stool and over the 0.6 m wall; the motor had no real gravity. Fixed: flat convex stool colliders, invisible 3 m bounds + lid, real gravity |
| Falling out should be detected, shrink, fade, respawn at an elevator (< 2 s); add an elevator and a balcony | New balcony behind the north wall (no railing) and an elevator (bottom left, `Anchor_Respawn_Elevator`). Host detects a player below `FallDepth`; the owner plays `FallSequence`: shrink 0.7 s, fade to black, respawn, fade in and pop (~1.2 s, measured 1.3 s from the edge to fully back). Other players see the shrink/pop |

Self-tested: dashes into all walls/corners and over a stool no longer leave the room; dash into a stool kicks it (host and client poses identical); dash off the balcony → back at the elevator after ~1.3 s; new EditMode `FallSequenceTests` and PlayMode `FallingOffBalcony_RespawnsAtElevator_SeenByOtherClient`.

## Vending machine (2026-11-28, requested after feedback round 1)

Red vending machine on the east wall (north of the lift). Interact (E / X) in front of it drops a can out of the slot. Endless supply with a 0.6 s cooldown and at most 12 live cans (the oldest is despawned). Cans are host-simulated loose props like the stools (`DashableProp` + NGO `NetworkRigidbody`), spawned at runtime (`PF_Can`, `CanSupply` in `CrewSession`). They sit on a new `SmallProp` layer that ignores `Player`. Cans that fall off the balcony are despawned (stools reset instead). Rules: `Core/Dispenser` (EditMode `DispenserTests`). Carrying, drinking and throwing were added afterwards (next section).

Self-tested: host and client each get a can (the can pose is identical on host and client); a dash kicks a can; the cap holds on all instances (PlayMode `VendingMachine_DispensesCan_SeenByClients_AndCapped`); a can kicked off the balcony is removed.

## Vending machine lobs cans (2026-11-30, catch practice without a second player)

Interact at the machine lobs the can at the user's head (`VendingLobTime` 0.9 s aimed at `VendingLobTargetHeight` 1.3 m; contact counts from head height, so it arrives after ~0.8 s). Catch it with Throw (empty hands) or it hits and staggers, as with player throws. `VendingLobTime` 0 = old drop-out. Start velocity from `Core.ThrowArc.StartSpeed` (gravity + damping). A lob touches nobody while rising and does not "land" for being slow before its planned end (`ThrowCatch` lob flights). See `docs/design/DECISION_LOG.md` (30.11.2026).

Self-tested: Editor as the only host, driven through the bridge: hit at 0.83 s; catch pressed at 0.55 s → in hand at 0.83 s, no stagger. EditMode `ThrowArcTests.StartSpeed_*`, `ThrowCatchTests.Lob_*`; PlayMode `VendingMachine_LobbedCan_CaughtWithThrow_EndsUpInHand`, `VendingMachine_LobbedCan_NotCaught_StaggersTheUser`. Not tried by hand with a real key press.

## Cheat Console (2026-11-28)

The owner's package `com.jonasfoerster.cheatconsole` is installed via git URL pinned to `cheat-console-0.2.0` (from `github.com/DrLudwig3/unity-plugins`; Unity needs access to that repo). `Kadenz.Net/CrewCheats` adds four host-only cheats: Launch (P1 + P2), Return to room, Reset players, Reset props. As the owner asked, only cheats used regularly; no balcony push, no zero cooldown, no can spam. Tested with Editor host + dev client: launch → mission → return, props reset (cans cleared, stool back home), players reset.

## Carrying cans and button prompts (2026-11-28)

- Prompts: one floating "[button] action" hint over the thing Interact would use (nearest loose can within `PickupRange`, or an interactable with a prompt text within `InteractRange`; the nearer wins) Each instance drives it for its own player only. While carrying, the HUD shows "In hand: Can" with "[Use] Drink [Drop] Drop" at the bottom left (owner's request: in the screen UI, not at the player). The button text comes from the device used last (`PlayerInputReader.ButtonLabel`): keyboard E/F/G, Xbox X/Y/B, PlayStation Square/Triangle/Circle; falls back to the keyboard after a pad is unplugged.
- Controls (owner asked for separate pick-up and drop buttons): Interact E / West picks up, new Use F / North drinks, new Drop G / East drops. Throw Q / right shoulder throws the carried can along the thrower's facing (sent with the request, the host's copy of the rotation lags) at `ThrowSpeed` 10.5 m/s forward + `ThrowLift` 2 m/s up, tumbling. Hold Throw to aim (move input x `AimMoveFactor` 0.35, owner-only preview `ThrowAimIndicator`: 10 dots along the predicted flight using `Core.ThrowArc` with the can's rigidbody damping, landing marker, stops at the first wall/table via linecast), release to throw. Thrown cans: the host tracks each flight (`Core.ThrowCatch`, used by `CanSupply`) until it is slower than 2 m/s or 1.5 s old. Cans pass through players physically, so contact is a host check: within `ThrowHitRadius` 0.5 m (floor distance) and between ankle and head height. Contact with an open catch and empty hands = catch (`CatchRadius` 0.75 m); otherwise hit = knockback `ThrowHitImpulse` 6 m/s along the flight for `StaggerDuration`, the can bounces back. Rules: staggered players are not hit again, the thrower is immune for 0.3 s, catch window 0.4 s after pressing Throw with empty hands, retry after 0.7 s unless the catch succeeded. Catch disc flashes locally only. Assumption (owner asked "should there be a catch?"): yes, on the Throw button, as proposed.
- Host decides pickup (range + tolerance), drop (uses the carrier's reported hand position if close to the host's view), drink (can despawns, `PF_Trash` tossed over the shoulder, despawned after `TrashLifetime`, shrinks on every instance). Bumped, falling out, disconnecting or a scene change drops / clears the carried can. The cap never evicts a carried can.
- The carried can is drawn at the carrier's local hand on every instance (no network lag on the hand); its collider is off while carried.
- Lost props (owner's request): `DashableProp.WhenLost` = Disappear (cans, trash), RespawnAtElevator (must never be lost, e.g. later tokens), RespawnAtOrigin (stools: frozen out of sight, back at the start after `PropRespawnDelay` 5 s).

Self-tested (throwing): PlayMode `Can_Thrown_FliesAlongFacing_SeenByEveryone`, `ThrownCan_HitsPlayer_StaggersThem_SeenByEveryone`, `ThrownCan_CaughtWithEmptyHands_EndsUpInHand` (3 runs in a row); live aim check in Play mode with real Input System key events (the can landed ~0.1 m from the marker). Hits and catches have not been tried by hand with two players.

Self-tested: prompts per range and device (virtual Xbox/DualShock/DualSense layouts), carry/drop/drink/trash lifecycle on host + 2 clients (PlayMode `Can_PickUpDropAndDrink_SeenByEveryone_TrashDisappears`), the client's prompt only on the client (Editor host + dev client), stool overboard back home after 5 s, can overboard removed.

## Feedback round 2 (2026-12-25)

| Feedback | Change |
|---|---|
| Dash-ready dot looks like a light on the head | Moved above the name tag (`PlayerHeight` + 1.35 m) |
| Throwing with keyboard and mouse is weird, the mouse should set the direction | While Throw is held from the keyboard the body faces the cursor at once (`PointerAim`, `PlayerMotor.Face`); gamepad aiming is unchanged. The mouse sets the direction only, not the distance |
| Throw about 50 % farther | `ThrowSpeed` 7 -> 10.5 m/s (landing marker 4.3 -> 6.2 m from the player) |
| Flyout on a successful catch | "Catch!" rises over the catcher, seen by everyone (`Flyout`, `CrewPlayer.CaughtRpc`) |

| Flying can offered "E pick up"; unclear when a can can be caught; show the controls generously, not as a list | A flying can cannot be picked up (host rule too) and gives no prompt. While a catch press would work, the can sparkles (`CatchSparkle`, generated star mesh) and the Catch key glows. `ControlsBar` draws all controls as keycaps / pad buttons at the bottom, lit only while usable; the zone summary moved to the top |

How the catch hint works: the host publishes each flight (`CanFlight`: start, velocity, network time; a new path after a bounce) and the owner computes the exact contact moment with `Core.CatchTiming`, using the same zone and window as the host. Measuring the velocity from the replicated movement was tried first and was wrong on clients (interpolation starts late and slow). The hint starts 0.05 s (`CatchHintMargin`) inside the window; on the host it lasts ~0.38 s for a lob. It assumes the player stands still and gets shorter with latency.

Self-tested in Play mode with virtual keyboard and mouse: lob caught with Q (flyout, no stagger); aim at the cursor, release, the can lands on the marker's line. The release is now read from the held state, after one bridge-driven run missed the release event.

## Toolbox tiles (2026-12-25)

`toolbox/` holds the owner's Toolbox tiles (see README "Toolbox tiles"). By the owner's choice there are no separate Unity/Claude tiles and no build tiles (builds are made in Unity). Self-tested: 2 and 4 local players connected; client joined an Editor host; both test tiles green (88/88, 13/13); tests refuse to run in Play mode. The Play tiles ask in a warning popup before starting a build older than the code (Cancel, OK and the no-popup case tested).

## How Claude drives the Editor

- **The user plays in the same Editor.** Check `unity command editor status` (playMode) before recompiling, rebuilding content, building or starting/stopping Play mode. If port 7777 is stuck after a broken session, test on 7778.
- `unity` CLI (>= 1.1.0) + `com.unity.pipeline`. Always run from the repo root or pass `--project-path`.
- `unity command editor set_auto_tick --enabled true` keeps the Editor working while unfocused (persisted).
- Recompile: `unity command script recompile`, poll `unity command script recompile_status`; then `unity command console status`.
- Tests: `unity command test run --mode editor --filter Kadenz.Tests.EditMode --filter-type assembly`.
- Content: `unity command script eval 'return Kadenz.Editor.ContentBuilder.BuildAll();'` regenerates materials, prefabs, scenes, build list (menu `Kadenz/Build/Everything`).
- Builds: `Kadenz.Editor.BuildScript.BuildAndReport(true|false)` (dev | release) via `script eval`.
- Two-player run: Play mode (starts from `Boot`), `StartHost(7777)` via eval, then `Builds/WindowsDev/Kadenz.exe -kadenz-join 127.0.0.1`. The dev build carries the Pipeline runtime server: drive it with `unity command script eval --runtime Kadenz.exe` (reflection only; game assemblies are not referenced there).
- A command that hangs usually means a modal dialog in the Editor.
- Domain reload on entering Play mode is off since 2026-12-25 (`EditorSettings`: `DisableDomainReload`; scene reload stays on): Play mode is ready in ~1.4 s instead of ~9.8 s. Statics are reset in `ResetStatics` methods. If something odd survives between Play sessions, turn it off under Project Settings > Editor to compare.

## Assumptions (decided without asking)

- The template's tutorial assets (`Assets/TutorialInfo`, `Readme.asset`) and `SampleScene` stay out of the build list; tutorial assets were removed (contained a PNG; no binaries allowed).
- Multiplayer Play Mode package installed (optional per spec); not needed for the automated tests, which use a dev build instead.
- Extra scene `Boot` (build index 0) holds the debug host/join UI and creates the persistent network manager; this avoids duplicate NetworkManagers when returning to the crew room.
- Dash cooldown is measured from the dash start. The host accepts a dash up to 0.15 s early (`DashValidationTolerance`) to absorb jitter; a rejected dash is cancelled on the owner.
- Zone occupancy is decided on the host by checking each player's centre against the zone square (`ZoneArea`) every frame, instead of physics trigger callbacks. Same effect as a trigger volume on the host's copy, but deterministic and independent of physics sync of owner-moved transforms.
- A player who waits inside an already occupied zone takes it over when the occupant leaves (entry order).
- If the crew pair changes during the countdown, the countdown restarts for the new pair.
- A staggered player cannot be bumped again until the stagger ends (no stun-lock). Only targets ahead of the dash are hit. Knockback direction = normalised sum of dash direction and contact direction. Knockback speed decays linearly to 0 over the stagger (default 9 m/s × 0.5 s = 2.25 m).
- The vending machine lobs every can at whoever used it (no separate "throw" mode); a missed can staggers them like any thrown can (accepted by the owner for catch practice).
- The vending machine itself does nothing but spawn cans: the host spawns, despawns and simulates them. Cans are left behind when the crew launches (the scene reloads).
- Only the local player sees their dash-ready dot (others' readiness is not replicated).
- Props (stools) are physics objects simulated on the host only; the host decides stool hits the same way as bumps. Stools that fall out go back to their start position.
- Falling out is decided by the host (player centre more than `FallDepth` below the room floor, or far outside the room). The fade to black is shown only to the player who fell; everyone else sees the shrink and the pop at the elevator. No air control while airborne.
- Players do not collide with each other (layer `Player` ignores itself); walking into someone gives a soft push apart (`SoftPushStrength`) instead of a hard block.
- A launched crew member disconnecting during the mission returns everyone to the crew room. Others disconnecting do not affect the mission.
- The whole session (all players, including extras) loads the mission scene; extras help on the engineering deck.
- Only the launched crew can end the mission early (button at the top left).
- Max 4 players (`HubTuning.MaxPlayers`); a 5th connection is refused with a reason.
- `CrewRoom.Active` (scene registry) and the per-NetworkManager session/player registries are the only static access points (no `Find` at runtime).
- Session/player registries are keyed by `NetworkManager` (`CrewSession.For`, `CrewPlayer.AllFor`), so host and clients can run in one process for integration tests; `Current`/`All` are conveniences for the single-session game.
- Pressing Play in a game scene starts from `Boot`; other scenes (e.g. the test runner's) are not redirected.
- Placeholder labels use legacy `TextMesh` with the built-in font and IMGUI for HUD/debug UI (no TextMeshPro, no binary font assets).
- Pipeline runtime server is enabled for **development** builds only (`ENABLE_RUNTIME_PIPELINE_DEV`), for automated tests. Release builds do not contain it.

## Known issues

- An abrupt client crash (no clean quit) is only noticed by the host after Unity Transport's disconnect timeout (~30 s default). The room recovers afterwards (tested).
- If a client dies while a scene load is in progress, the host waits for it (NGO behaviour) until the disconnect is detected, then returns to the crew room.
- Bumping a pilot-zone occupant straight towards the cockpit lift does not eject them: the lift blocks the knockback.
- On a client, a dash into a stool stops at the stool for one round trip before the host kicks it.
- The template's `Assets/InputSystem_Actions.inputactions` is registered as the Input System's project-wide asset (preloaded); unused by the game.
- `Packages/manifest.json` has NGO under `testables`, so the Test Runner also lists NGO's own tests.

## Test status (last run)

- EditMode: 151/151 passed (`Kadenz.Tests.EditMode`), last run 2026-12-28.
- PlayMode: 31/31 passed (`Kadenz.Tests.PlayMode`), last run 2026-12-28. `ThrownCan_CaughtWithEmptyHands_EndsUpInHand` was flaky on frame hitches (fixed delay before the catch press); it now presses when the can is close.
- Console clean (0 errors, 0 warnings). Release and development Windows builds succeed with 0 errors/warnings.

## Acceptance criteria (spec §2) — how each was checked

1. Host + second instance join, see each other — manual two-instance runs (Editor host + build client, release host + dev client) + PlayMode `PlayersSpawn_WithDistinctSlots_OnEveryInstance`. *Smoothness: human.*
2. Keyboard + gamepad, fixed camera, both at once, hot-plug — `InputBindingTests`; gamepad driven in play. *Real keyboard/gamepad in hand: human.*
3. Dash ≈3× for 0.2 s, cooldown (now 0.9 s after feedback), visible feedback — `DashStateTests`; in play (refused during cooldown); dash-ready dot over the head.
4. Bump: knockback, ~0.5 s stagger, host decides, soft push — `BumpResolverTests`, manual (2.26 m knockback), PlayMode dash test.
5. Zones: one per zone, one zone per player, free on leave, visuals — `RoleSlotsTests`, `ZoneTrackerTests`, manual + screenshots.
6. Countdown 2 s, visible, cancels on leave/bump/disconnect — `HubFlowTests`, PlayMode tests, manual.
7. Bump out of zone frees it and cancels — `BumpOutOfZoneTests`, PlayMode `DashIntoZoneOccupant_...`, manual.
8. Launch → stub mission with roles → return, zones free — manual (timer and Interact) + `HubFlowTests.FullCycle_...`.
9. Disconnect frees zone and cancels; room keeps working; rejoin — PlayMode `ClientDisconnect_...`, manual quit + rejoin.
10. Automated tests — see above.
11. Standalone build — `BuildScript` release build, 0 errors.

## Next steps

- Owner plays the mission (alone with **Fly alone**, then with a second person) and answers `docs/OPEN_QUESTIONS.md`.
- Owner reads `docs/slice-3-run-and-upgrades.md` and answers its section 9. After approval: branch `slice-3` from `slice-2`, start with S3-WP1.
- Left from the old slice 3 plan and not in the new spec: enemies in the engineers' view, corruption variants, tuning the workload.
- Second playtest: feedback round 1 (lean look, dot, stools, balcony fall) and the cans (vending machine lob + catch practice, prompts, HUD, throw/aim, hits, catch). Feed tuning feedback into `HubTuning.asset`.
- Stretch WP9 (teacup throw) is largely covered by the can throw; a teacup would reuse `DashableProp` + `CanSupply`'s carry/throw path.

## Human review (deferred checkpoints)

The agent cannot judge feel or look. Please play 5 minutes with two instances (see README "10-minute onboarding"), ideally two people with a gamepad each, and check:

- **Checkpoint 1 (movement/dash):** walk speed and acceleration, turn speed, dash length and cooldown, whether the dash-ready dot is readable, camera angle/framing. Tuning: `MoveSpeed`, `Acceleration`, `TurnSpeedDegrees`, `DashSpeedMultiplier`, `DashDuration`, `DashCooldown`.
- **Checkpoint 2 (bump):** knockback distance and stagger length, whether hits feel fair (host decides; on the client there is network delay), soft push when walking into someone. Tuning: `BumpImpulse`, `StaggerDuration`, `BumpRadius`, `SoftPushStrength`.
- **Checkpoint 3 (flow):** zone readability (who holds which role), countdown length and visibility, the transition to the stub mission and back, disconnect/rejoin from a second machine on the LAN. Tuning: `CountdownSeconds`, `MissionStubSeconds`, `ZoneSize` (then rebuild content).
