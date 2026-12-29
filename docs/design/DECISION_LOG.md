# Kadenz — Decision Log & Discussion Summary

*Chronological summary of the planning discussions with Claude (21.–28.11.2026) and of the implementation of slice 0 with Claude Code in this repository (27.–29.11.2026). The concept itself (`spielkonzept-kadenz.md`, as of 10.07.2026) predates this log. Each entry: what was decided, and why.*

---

## 21.11.2026 — From concept to implementation plan

**Starting point:** the core mechanic (token sequences, overlap, library rules, energy, triggers/slots) was well defined; everything around it (run structure, combat, engineer room UI, netcode, onboarding, art, production) was missing. Claude drafted an overarching Unity plan with guiding principles:
- De-risk the mechanic first, build the shell later.
- Sequence engine as pure C# without Unity dependencies (testable, reusable by linter and later a generator).
- Data-driven content, host-authoritative command model, vertical slice before content, readability as a feature.

**Decisions:**
| Decision | Reason |
|---|---|
| **Building happens live during combat**, no in-between build phase (resolves C1) | The pilot/engineer conflict under pressure is the core co-op experience |
| **At least 2 players** (1 pilot, 1 engineer); later several engineers with extra duties | Start small; keep roles generic so N engineers is not a rewrite |
| **Online multiplayer, PC first** | Target audience and scope |
| **Slot snapping** as the building mechanic (resolves C4 for now) | Simpler than Factorio-style layout; fits real-time pressure |
| **Views:** pilot top-down; engineer 3D, roughly top-down, walking on bridges over outdoor areas | Engineer gets a physical space; ground visible between bridges |
| **Ground under the bridges mirrors the pilot's view** | Connects the two roles visually ("one world, two cameras"; terrain deterministic from seed + time, cheap to sync) |
| Netcode: discussed Photon (the user had used it before). PUN 2 is maintenance-only; Fusion 2 is Photon's current Unity SDK. Initial lean: Fusion 2 | Familiarity — later revised (27.11.) |

**Run structure discussion:**
| Decision | Reason |
|---|---|
| **Neutral crew room** as the shared starting point (hub), not the engineering room | If the default space were the engineering room, the pilot would feel elevated; a neutral room gives both roles equal value |
| **Players goof around in the crew room:** dash into each other, bump, pick up and throw things | Chaos and clumsy physical interaction are a core part of the fun (references: Overcooked, House Flipper, Moving Out) |
| **Tokens are physical objects** the engineer carries and snaps into slots | Was the original intention; puts the chaos into the core loop. Risk: may slow building, to test |
| **Pipe post** (pneumatic tube transport between rooms) as an idea | Steampunk flavour; use not yet defined (candidates: reward delivery, items to the cockpit, recycling) |
| **Pilot is locked to the top-down field** during missions (no walking as a 3D character) | Clear role separation |
| **No building outside missions** | Building needs the engineering space, which isn't reachable from the crew room |
| **Roles first come, first served** | The race for roles is part of the chaos; co-op tone means people usually agree |
| Bumping only happens in the crew room with 2 players, still important | Feel-good interaction; with several engineers bumping becomes a mechanic in missions too |

Whiteboard created on claude.ai ("Kadenz — Implementation Plan") with locked-in decisions, engineer world, roadmap, netcode table, run flow and open questions.

## 27.11.2026 — Slice 0, art direction, tech stack

**Goal set by the user:** a plan that can be implemented largely unsupervised by Claude Code in Unity. First step: get in-game with two players, not the menu flow.

**Slice 0 defined:** networked crew room (also future lobby/hub). Two players spawn, walk around; two role positions (engineer at the hatch/doors, pilot at the cockpit lift). When both are occupied, the game starts.

**Art direction:** Victorian steampunk zeppelin, stylised hand-painted low-poly, warm golden-hour palette, muted environment so gameplay colours (tokens, interactive objects) pop. Prompt kit written for image generation and later 3D asset generation (`docs/ART_BIBLE_AND_PROMPTS.md`).

**Decisions:**
| Decision | Reason |
|---|---|
| **Netcode for GameObjects** instead of Fusion 2 | For unattended agent work: free, first-party, direct IP, no account/App ID needed, official multi-client test tools. Fusion stays a possible later switch (networking behind a thin own layer) |
| **Unity runs on the user's machine, Claude Code pilots it** | Editor open with an MCP bridge for scenes/prefabs; tests via bridge or command line |
| **Unity 6.5, Personal licence** | User's choice; pin the exact editor version |
| **GitHub repo, no Git LFS yet** | Slice 0 has no binary art; set up LFS before the first art commit |
| **Crew are humans** | User's choice; art prompts for human characters added (chunky, ~3 heads tall, shared base body, swappable outfits) |
| **Dash, bump and gamepad support are part of slice 0** | The physical chaos is core and must be tested early |
| **Role zones are free to enter and leave**; when both are occupied a short visible countdown runs, then both players are transferred to their play areas | User clarification; nobody is locked in place. A bump out of a zone cancels the countdown |
| **Map table** in the crew room for choosing the next mission (later) | Built as a non-interactive prop with a prepared `Interactable` in slice 0 |
| **Map table mission choice:** preferred = everyone votes, weighted random pick (most fun, needs good display); fallback = everyone can select | Parked until relevant |
| Up to 4 players in the crew room, only 2 role zones | Prepared for later multi-engineer play; extras wander |

**Working agreement (from the user):** detail questions must not interrupt the current design focus. Write them down (parking lot) until they become relevant.

**Agent workflow:** small commits per work package, `PROGRESS.md` kept current, decide small details yourself and log them, three human checkpoints for feel and look (after movement/dash, after bump, after the full flow).

## 28.11.2026 — Export

All documents and this summary exported for the Git repo (imported into the repo on 29.11.2026, see below).

---

# Implementation of slice 0 with Claude Code (27.–29.11.2026)

*From here on the log covers the implementation sessions in this repository (Claude Code driving the Unity Editor). The day-to-day state is in `PROGRESS.md`; this part records what was asked, what was decided and why, and what was learned. Values quoted are the ones in `HubTuning.asset` at the time of writing.*

## 27.11.2026 — Project setup and editor bridge

| Decision / event | Reason |
|---|---|
| Unity project created in the repo root from the **Universal 3D (URP) template**, Unity **6000.5.10f1**, product name `Kadenz`, Force Text + Visible Meta Files on | As the setup checklist asks; the exact version is pinned in `ProjectSettings/ProjectVersion.txt` |
| Template tutorial assets (`Assets/TutorialInfo`, `Readme.asset`) removed | They contain a PNG; no binary assets without Git LFS |
| Git: `main` with the initial commit, all work on branch **`slice-0`**; the user allowed Claude to **push** without asking | Working agreement |
| **Editor bridge = Unity's `unity` CLI + `com.unity.pipeline`** instead of an MCP bridge | It was what was installed; it can build scenes/prefabs, run C# in the Editor, run tests, take screenshots and drive a development player. Added to the allowed packages in `.claude/CLAUDE.md` |
| The `unity` CLI had to be updated from 1.0.0-beta.6 to 1.1.0 (with the user's OK); the Editor needed one restart to load the package; a "URP Material upgrade" dialog blocked every command and was closed (= cancel) | Findings during setup: an open modal dialog blocks the bridge completely |
| The user asked to **finish slice 0 without further human intervention** | So the three human checkpoints (after WP3, WP5, WP6) were deferred: Claude self-tested each and wrote down what a human still has to check (`PROGRESS.md`, "Human review") |

**WP0–WP8 (27./28.11.)** were implemented in order (see `PROGRESS.md` for each WP). Main technical choices, all logged as assumptions in `PROGRESS.md`:
- An extra **`Boot` scene** holds the debug Host/Join panel and creates the persistent network manager (avoids duplicate NetworkManagers when returning to the crew room).
- All game rules are **pure C# in `Kadenz.Core`** with injected time (`RoleSlots`, `HubFlow`, `DashState`, `BumpResolver`, `ZoneTracker`, later `FallSequence`, `Dispenser`, `ThrowCatch`, `ThrowArc`) and EditMode tests.
- **Movement is owner-authoritative, outcomes are host-decided:** the host validates dashes (0.15 s tolerance), decides bumps (swept check), zone occupancy (centre-in-square check every frame, not physics triggers) and the launch.
- Greybox, prefabs, materials and scenes are **generated by `Kadenz.Editor.ContentBuilder`** (menu `Kadenz/Build/Everything`), never hand-edited YAML. Running it again overwrites manual scene changes, so it must be retired once real art/level work starts.
- **Network integration tests** use NGO's `NetcodeIntegrationTest` with a host and two clients in one process (registries keyed by `NetworkManager` to make that possible).
- The Pipeline **runtime server is only in development builds**, so Claude can drive a second player (a dev build) for two-instance tests; release builds do not contain it.
- Placeholder UI: IMGUI for HUD/debug, legacy `TextMesh` labels (no TextMeshPro, no font assets).

**Bugs found by the self-tests and fixed:** the shared input map was disabled by a remote player's input reader (host lost input when a client joined); at low frame rates a dash could skip past a target (bump check made swept); stale positions after returning from the mission briefly counted as zone occupancy (countdown flash); a client quitting normally was noticed only after ~30 s (now shuts NGO down cleanly first); the "Play always starts from Boot" setting hijacked the test runner (now only redirects game scenes).

**Known limits accepted for slice 0:** a crashed (not quitting) client is detected after Unity Transport's ~30 s timeout; the pilot zone next to the lift cannot be bumped empty towards the lift; all connected players (also players 3–4) load the mission scene and see "You are watching".

## 28.11.2026 — Feedback round 1 (first human playtest)

The user asked how to test by hand (answer: Editor as host + `Builds\Windows\Kadenz.exe -kadenz-join 127.0.0.1`, now in `README.md`) and then gave feedback:

| Feedback | Decision / change |
|---|---|
| Walk speed okay, acceleration too slow | `Acceleration` 40 → 80 |
| Dash length okay, cooldown too long and too prominent: −40 %, show a dot over the player while it is available instead of a progress bar | `DashCooldown` 1.5 → 0.9 s; cooldown bars removed; a small white dot over your own head while the dash is ready (only you see your own dot) |
| Camera angle fine | Unchanged (fixed, 55°) |
| Bump wobble too wild and undirected; the player should tilt into the bumped direction, then wiggle | Body leans ~32° into the knockback direction (replicated), holds briefly, then a damped wiggle back upright |
| Make the small cylinders (stools) react to dashes: more interaction, more fun | Stools became host-simulated physics props (`DashableProp` + NGO `NetworkRigidbody`): a dash kicks them with lift and tumble, walking into them slides them |
| Bug: possible to dash out of the room and fall slowly | Cause: Unity's cylinder primitive has a capsule collider, a dash slid up onto a stool and over the 0.6 m wall; no real gravity. Fix: flat convex stool colliders, invisible 3 m bounds + lid, real gravity |
| Falling out should be detected; shrink, fade, respawn at an elevator in under 2 s; add an elevator and a balcony | Balcony without railing behind the north wall, elevator bottom left. Host detects the fall, owner plays `FallSequence` (shrink, fade to black, respawn, pop; measured ~1.3 s). Others see shrink and pop. The fade is kept although the crew room camera is fixed, because a following camera will need it (`FallFadeTime` 0 turns it off) |

## 28.11.2026 — Vending machine and endless cans

**Request:** a vending machine that spawns a small can on interaction; cans can later be picked up, drunk or thrown, and kicked by dashing while on the floor. Goal: more interaction and an infinite supply of objects to toy around with.

| Decision | Reason |
|---|---|
| Red machine on the east wall; Interact (E / X) drops a can out of the slot | Plan approved by the user |
| Endless supply with a **0.6 s cooldown** and a **cap of 12 live cans** (the oldest is despawned; later: never a carried one) | Endless supply must stay bounded for the scene and network traffic. Rules in `Core/Dispenser` |
| Cans are network objects spawned at runtime and simulated on the host, like the stools | Same pattern as the stools, consistent positions for everyone |
| Cans sit on a new **`SmallProp` layer that ignores players**; walking nudges them, dashing kicks them | A can is lower than the character controller's step height, so players would climb it and jitter |
| Cans were made bigger after the first test | They were hard to see from the camera |

## 28.11.2026 — Unity plugins review and Cheat Console

**Request:** check the owner's Unity plugins collection for anything useful.

| Package | Verdict | Reason |
|---|---|---|
| **Cheat Console** | **Adopted** | `[Cheat]` methods become buttons in an Editor window during play; saves time in playtests |
| Flow Sequencer | Not now | Built for cutscenes/scripted sequences; parts use the old input system and uGUI; timed game rules are deliberately plain testable C#. Maybe later for mission intros or launch cutscenes |
| Hex Grid | No | Nothing in the game uses a hex grid |

Decisions: installed via **git URL pinned to the tag `cheat-console-0.2.0`** (a `file:` path to the owner's drive would break the project on other machines; any machine needs GitHub access to the plugins repo). Added to the allowed packages. **Only cheats that are used regularly** (user's rule): Launch (P1 + P2), Return to room, Reset players, Reset props — explicitly **no** balcony push, **no** zero dash cooldown, **no** "spawn 10 cans". Cheats run on the host only.

## 28.11.2026 — Carrying, drinking, prompts, lost items, HUD

**Requests:** the "E" prompt should appear only in interaction range, only for that player, and match the input device; players can pick up, drop and use cans (use removes the can and possibly spawns a quickly despawning trash physics object). Follow-up: **Interact and Drop must be separate buttons.** Then: the Drink/Drop prompts belong in the screen UI at the bottom left, together with the item currently in hand.

| Decision | Reason |
|---|---|
| Controls: **Interact E / West** picks up or uses the machine, **Use F / North** drinks, **Drop G / East** drops, (later) **Throw Q / right shoulder** | User asked for separate pick-up and drop buttons |
| One floating prompt over the thing Interact would use (nearest wins), shown only on the owner's instance | User request |
| Button labels follow the device used last: keyboard keys, Xbox (X/Y/B), PlayStation (Square/Triangle/Circle); back to keyboard when a pad is unplugged | User request; PlayStation names checked with virtual pads only |
| While carrying, a **HUD box bottom left** shows "In hand: Can" and the buttons | User request (first version showed them at the player's feet) |
| Drinking despawns the can and tosses a crushed can (`PF_Trash`) over the shoulder; it shrinks away after ~2.5 s | User's suggestion |
| Getting bumped, falling out, disconnecting or a scene change drops the carried can | Simplest consistent rule; keeps bumps meaningful |
| The carried can is drawn at the carrier's local hand on every instance | No visible network lag on the hand |
| **Lost items** follow a per-item setting: Disappear (cans, trash), RespawnAtOrigin after 5 s (stools), RespawnAtElevator (for items that must never be lost, e.g. tokens later) | Agreed with the user |

**Bug reported by the user:** a stool knocked off the balcony stayed visible below the floor for the 5 s wait. Fix: it is moved far out of sight immediately and returns to its start after 5 s.

**Process lesson:** Claude recompiled and rebuilt scenes while the user was in Play mode, which broke the running session (thousands of console errors, port 7777 left in use until an Editor restart). New rule: **check `editor status` for Play mode before recompiling, building or changing Play mode**; the user tests in the same Editor. Tests then used port 7778.

## 28.11.2026 — Throwing, hits, catching, aiming

**Request 1:** throw the carried can with the Throw button. The can flies along the thrower's facing in a flat arc (`ThrowSpeed` 7 m/s forward, `ThrowLift` 2 m/s up, tumbling; ~4 m). The client sends its facing with the request, because the host's copy of the rotation lags behind.

**Request 2 (user's design question):** thrown cans should stagger players they hit. Should there also be a **catch**, e.g. pressing a button with empty hands in a time window (probably the Throw button)? And holding Throw should show a direction indicator.

| Decision | Reason |
|---|---|
| **Yes to catching, on the Throw button with empty hands**: press opens a **0.4 s window** (brass disc flashes at your feet), a can passing within **0.75 m** lands in your hand | Recommended by Claude and matches the user's proposal; adds a skill counterplay to being hit |
| A missed catch can be retried only after **0.7 s**; a successful one allows the next immediately | Mashing the button must not keep the window open |
| A hit = knockback **6 m/s** along the flight for the stagger time, the hit player drops what they carry, the can bounces back | Same feel as a dash bump |
| A staggered player is not hit again; the thrower is immune to their own can for **0.3 s** | No stun-lock; no self-hit on release (a can bouncing back later can hit the thrower) |
| The host tracks each flight (`Core.ThrowCatch`) until the can is slower than 2 m/s or 1.5 s old; contact is a host-side distance check | Cans ignore the player layer physically (see vending machine), so contact cannot come from physics |
| **Hold Throw to aim:** movement slowed to 35 %, owner-only preview with dots along the predicted flight (`Core.ThrowArc`, includes the rigidbody's damping) and a landing marker that stops at the first wall/table; release throws | User request; live check: the can landed ~0.1 m from the marker |
| Catch attempts are not shown to other players; catch timing over the internet is parked | Fine on LAN; online the window may need lag compensation (parking lot) |

## 30.11.2026 — Vending machine lobs cans (solo catch practice)

**Request:** to test catching without a second player, the vending machine should throw its cans so they can be caught. That a missed can then staggers the user is accepted ("a little weird, but whatever"). A target to throw at is not needed: the second (dummy) player serves.

| Decision | Reason |
|---|---|
| Every can is **lobbed at the user's head** (`VendingLobTime` 0.9 s, `VendingLobTargetHeight` 1.3 m): press Throw with empty hands to catch, otherwise it hits and staggers like a thrown can | Same rules as player throws, so it practises the real catch; `VendingLobTime` 0 restores the old drop-out |
| The start velocity is solved exactly for gravity plus the can's damping (`Core.ThrowArc.StartSpeed`) | The can arrives where the user stands, whatever the tuning |
| A lob touches nobody on its way up; it does not count as landed for being slow before its planned end | The user stands ~0.4 m from the slot, so a rising can would "hit" at once; a lob is slow at its top |
| The lob tumbles around the slot's axis, not randomly | A random tumble rubbed the can on the machine's face and it fell short |

Measured with the Editor as the only host: hit at 0.83 s; catch pressed at 0.55 s → can in hand at 0.83 s.

**Lessons:** PlayMode network tests run host and clients in **one physics scene**; the clients' kinematic copies of a prop can shove the host's slow prop (the lob tests switch can-on-can contacts off). Tests that press a button after a fixed delay are flaky on frame hitches; press on a game condition instead (fixed in the existing catch test). Saving `HubTuning.asset` showed ~30 fields had never been serialized (the game ran on code defaults; values unchanged).

## 29.11.2026 — Design docs imported, this record

The design export from the separate planning conversation (concept, implementation plan, decision log, art bible, docs index) was added under `docs/` and `docs/design/`. Files the export also contained in an older state (`CLAUDE.md`, `PROGRESS.md`, `docs/PARKING_LOT.md`, `.gitignore`) were **not** overwritten, because the repository versions are newer. The implementation part of this log was written from the session history at the user's request.

## 26.12.2026 — Slices 1 and 2 prepared

| Decision | Reason |
|---|---|
| Slice 0 is treated as done; its two-person playtest follows soon (owner) | It does not block the sequence engine |
| Specs drafted for slice 1 (sequence core) and slice 2 (pilot greybox); **not yet approved** | The owner asked to prepare phase 2, which fires abilities through the phase 1 engine |
| Starter library uses `R H A L L` / `L L A H R` instead of the concept's `R A L L` / `L L A R` | The concept's version contains `R A L`, against its own infix rule |

**Owner's answers (same day):**

| Decision | Reason |
|---|---|
| An ability fires **once per occurrence** (resolves C2) | Rewards dense building |
| The ship **always fires forward**; single abilities may change that, or later sockets on the engineer's side | Owner's choice; sockets are parked |
| **Networking always works**, so slice 2 is networked; sharing **partial state** is enough (loadout to the pilot; terrain and hits to the engineer) | Owner's choice. Proposed consequence: the pilot's machine simulates the combat, which avoids input delay and prediction; if the pilot drops out, the mission ends |

## 26.12.2026 — Slices 1 and 2 implemented

**Request:** implement the pilot shooter and the walkable engineering area, everything networked; no questions, best guesses, open questions in a file (`docs/OPEN_QUESTIONS.md`).

| Decision | Reason |
|---|---|
| One mission scene, two cameras separated by layers; the ground is the same for both | "One world, two cameras" from the plan |
| The pilot's machine simulates the combat; `MissionLink` is the only place that shares mission data | Owner's partial-state idea; no input delay for a pilot who is a client |
| Tokens reuse the can code (carry, throw, catch, drop on bump) | One mechanic, already tuned in the crew room |
| Everyone except the pilot walks the deck | Better than watching; costs nothing extra |
| The stub mission was removed | Replaced by the real one |

**Bug found:** NGO carries runtime-spawned objects over a scene change; the slice 0 code assumed they were destroyed. Loose cans and tokens are now despawned explicitly.

**Tested with** a delay of 75 ms each way (small UDP proxy between Editor and build; NGO's `DebugSimulator` no longer does anything).

## 28.12.2026 — Engineers' ship layout

| Decision | Reason |
|---|---|
| **Main ship with four gondolas** instead of three parallel bridges (owner's sketch) | One gondola = one trigger slot; the ship can grow visibly |
| The main hull is **much larger than the gondolas**; the camera follows the engineer and never shows the whole ship; the deckhouse could be entered later | Owner's request |
| **Throwing across the gap must pay off:** crates in the middle, bridges at the far ends of the gondolas, tokens stop where they land | Owner's request |
| Rear gondolas hang **lower**, so no gun blocks another | Owner's idea of using height; higher is out of throwing range |
| **All four gondolas exist from the start, one is out of order;** a new slot = repairing it | A missing gondola always looked broken, so it now is |
| Gondolas are **guns, not engines;** the niche is the loading chamber, tokens are ammunition; narrow iron catwalk without railing | Owner: function was unclear, and they felt too big |
| **Pilot catches crates; a battery lands on the round stern deck** and is carried to the machine room, as currency for later upgrades | Owner: gives both seats a shared goal. Direct upgrades would be too strong, rare tokens were rejected |
| **Two propellers beside the stern take several tokens each** and work without a trigger | Owner; what they do is a placeholder, their use will change |

## 29.12.2026 — Run and upgrades planned (slice 3)

**Request:** write down the ideas about batteries, upgrades, the run and the propellers. Result: `docs/slice-3-run-and-upgrades.md`, a draft; nothing is built.

| Decision | Reason |
|---|---|
| **Roguelike run:** upgrades last until the ship is lost; the crew picks the next, harder destination | Owner. Replaces Claude's proposal that upgrades last one mission |
| **Two big batteries**, pilot yellow and engineers blue, instead of points and prices or one shared battery | Owner: gives a choice of where the charge goes, and needs no shop |
| **Small batteries glow in both colours**, other sources in one | Owner: it felt odd that both sides use the same resource; now the colour says what fits where |
| **Engineers choose at three stands with levers, the pilot on a cockpit panel** | Owner. Rejected: three crates flying past for the pilot, because the charge is already on board |
| **Each side sees only its own options** | Owner leans this way: split information is part of the fun. Replaces a shared board |
| **Overfilling raises the rarity** of the same upgrades | Owner, as an add-on after the basic choice |
| **Two kinds of propeller:** constant bonus, or a sequence fired by an event | Owner: both are passive, but one is still set off by something |
| Proposed, not confirmed: each side picks for the other; charge as the word; same three options improve while waiting; `G` and the energy bar turn turquoise | See the spec, sections 1 and 9 |

## Lessons learned (technical)

- **Unity primitives:** the cylinder primitive's collider is a capsule; use flat convex colliders for anything players can run into.
- **Low walls need invisible bounds:** visible walls stay low for the camera, invisible tall walls + a lid keep players and props inside.
- **Small props vs. character controllers:** anything lower than the step height gets climbed; put such props on a layer that ignores players and push them by script.
- **Host-decided contact with lag:** the host sees clients slightly late. Dash hits on stools pause one round trip on a client; throws need the client's facing; catches may need lag compensation online.
- **Float precision:** the damped flight formula cancels badly in float for small damping; `ThrowArc` computes in double.
- **NGO tests share one physics scene:** client copies of a loose item push the host's item around. Switch their colliders off every frame when a test measures where something lands.
- **Testing:** PlayMode tests over the bridge must run asynchronously (`--async-tests` + `test status`); NGO tests in one process need per-`NetworkManager` registries; a "start from Boot" play hook must not redirect the test runner.
- **Editor bridge:** a modal dialog blocks every command (check `editor status`); the bridge needs `unity` CLI ≥ 1.1.0; never recompile or rebuild while the user is playing; builds can clear `preloadedAssets` in `ProjectSettings.asset` (revert, don't commit).
- **Shell:** large C# edits go through script files, not shell heredocs (quoting breaks).

---

## Where things live

| Document | Content |
|---|---|
| `docs/design/spielkonzept-kadenz.md` | Original game concept (German): core mechanic, rules, rationale, open questions, future ideas |
| `docs/design/implementation-plan-unity.md` | Overall Unity plan: decisions, run structure, architecture, roadmap, risks |
| `docs/design/DECISION_LOG.md` | This file |
| `docs/GAME_BRIEF.md` | Short English brief for the implementing agent |
| `docs/slice-0-crew-room.md` | Binding spec for the current slice |
| `docs/ART_BIBLE_AND_PROMPTS.md` | Art direction and image-generation prompts |
| `docs/slice-1-sequence-core.md`, `docs/slice-2-pilot-greybox.md` | Specs of slices 1 and 2, with what was built differently |
| `docs/slice-3-run-and-upgrades.md` | Draft spec of slice 3, waiting for approval |
| `docs/OPEN_QUESTIONS.md` | Best guesses waiting for the owner |
| `docs/PARKING_LOT.md` | Parked questions and working agreements |
| `docs/SETUP_CHECKLIST.md` | One-time setup for the human |
| `.claude/CLAUDE.md`, `PROGRESS.md` | Agent instructions and live status (WPs, assumptions, known issues, test status) |
| `README.md` (repo root) | Hand-off: how to run, controls, tuning, tests, builds, cheats |
| Whiteboard on claude.ai | Visual overview: https://claude.ai/artifact/WZC1p1q2FenRXQNcWpDFy7 |
