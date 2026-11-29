# Kadenz — Unity Implementation Plan (Draft v0.5)

*Companion to `spielkonzept-kadenz.md`. Status: 27.11.2026. Visual version: Whiteboard "Kadenz — Implementation Plan" on claude.ai. First slice: `docs/slice-0-crew-room.md`. Art: `docs/ART_BIBLE_AND_PROMPTS.md`. Decision history: `DECISION_LOG.md`.*

---

## 0. Decisions Locked In

- **Building happens live during combat** (resolves C1). No build phase; building is only possible in the engineering space during missions. A tunable "build lock" / token corruption rate stays available as a balancing lever.
- **Players:** minimum 2 (1 pilot + 1 engineer). Later: several engineers with additional duties (post-MVP; keep roles/commands generic).
- **Online multiplayer**, **PC first**.
- **Netcode: Netcode for GameObjects (NGO)** (27.11.2026), direct IP first, Unity Relay/Lobby or Steam transport later. Photon Fusion 2 stays a possible switch, so keep networking behind a thin set of own components.
- **Unity 6.5, Personal licence**, running on the user's machine and piloted by Claude Code (Editor tool bridge + tests). Pin the exact editor version; check whether 6.5 is an LTS release.
- **Repo:** GitHub. No Git LFS yet: set it up before the first real art assets are committed.
- **Building = slot snapping** (resolves C4). **Tokens are physical objects** the engineer carries and snaps into slots (carry, dash, bump, throw).
- **Views:** pilot top-down, **locked to the top-down outside field** (no walking during a mission). Engineer 3D, roughly top-down, walking on bridges / outdoor platforms. The ground between the bridges mirrors what the pilot sees.
- **Roles are first come, first served.** Role zones in the crew room are free to enter and leave at any time; when both zones are occupied by two different players, a short visible countdown runs and, if both are still in place, both are transferred to their play areas. Cooperative tone: people discuss the split; the chaos is part of the fun.
- **Crew are humans**; style is stylised low-poly Victorian steampunk zeppelin (see art bible).
- **Slice 0 includes dash, bump and gamepad support.**

## 1. Run Structure

**Core idea:** a neutral **crew room** is the shared starting point, so neither role is the "default". Both the pilot and the engineer are something you walk off to do.

Flow (loop):
1. **Crew room (hub):** all players spawn here, walk around, goof around (dash, bump, pick up, throw), and pick the next mission together at the map table (later).
2. **Launch:** players race for the role zones (cockpit lift = pilot, hatch = engineer). When both are occupied, a short visible timer runs, then everyone is transferred to their play area. Diegetic transitions (seat, hatch, elevator) instead of menus.
3. **Mission:** live play. Pilot flies and fires; engineers build.
4. **Back to the crew room:** debrief, rewards (new sequences/tokens/triggers/slots), pick the next mission.
5. A boss ends the run.

Notes:
- With 1 pilot + 1 engineer, bumping only happens in the crew room. It still matters as a feel-good interaction (including bumping someone out of a role zone), and other bump-able hazards can be added later. With several engineers, shoving someone off a slot during combat becomes a mechanic.
- Pipe post (steampunk item transport between rooms) is an idea without a defined use yet. Candidate uses: reward/token delivery from the crew room to engineering, items sent to the pilot's cockpit, token disposal/recycling.
- Reference games for the feel: Overcooked, House Flipper, Moving Out, Lethal Company, Deep Rock Galactic's hub, Helldivers 2's ship.

## 2. Engineer World: One World, Two Cameras

- The pilot's terrain is the ground under the engineer's bridges. Both views render the same world with different cameras.
- Terrain/scroll is deterministic from seed + time: almost free to sync. Only dynamic things (enemies, projectiles, effects) travel as game state.
- The engineer carries tokens to slots, so walking time is a built-in cost. Enemies, shots and hits can appear below as shadows/lights.
- Tech to prototype early: shared character controller, token carrying, slot interaction, camera, shared world rendering, performance of two cameras.

## 3. Netcode Stack

Decision: **Netcode for GameObjects**. Reasons: free and first-party, aimed at small co-op, direct-IP connection with no account (easy for unattended local testing), official multi-client test helpers. Trade-offs accepted: fewer prediction/lag-compensation tools than Fusion, and lobby/relay has to be added (Unity Relay + Lobby or Steam transport).

| Option | Strength | Catch |
|---|---|---|
| **Netcode for GameObjects (chosen)** | Free, first-party, small co-op focus, no account needed locally | Fewer prediction tools; lobby/relay still to add |
| Photon Fusion 2 | Current Unity SDK (PUN 2 is maintenance-only), managed cloud, familiar | Per-CCU pricing, closed source, needs a Photon App ID |
| Mirror / FishNet + Steam transport | Free, open source, Steam relay | More wiring on your side |

Requirements regardless of stack: host-authoritative simulation; physics-based bumping/throwing is costly over the network, so keep throwables few and small and let the host decide outcomes. The crew room (movement, dash, bump) is the first thing put online.

## 4. Technical Architecture

```
Kadenz.Core     pure C#: tokens, sequences, matcher (Aho-Corasick), linter, triggers/slots, energy; hub rules (RoleSlots, HubFlow, BumpResolver)
Kadenz.Sim      run state, ship state, effects, damage/corruption, command layer
Kadenz.Unity    scenes: hub, engineering, cockpit/combat; shared character controller; net adapter; menus/save
Kadenz.Editor   linter window, sequence simulator, library visualiser
Kadenz.Tests    EditMode tests for Core, PlayMode smoke tests
```

Notes:
- Matching: master sequences are short, so naive scanning works at first; Aho-Corasick is a drop-in when the library grows. Output must include which tokens belong to which activation (for "what fires" highlighting).
- The linter runs as an editor window, as a unit test in CI, and later as the runtime pool filter and dynamic-generator validator.
- Chain reactions from passive triggers need an event queue with a chain depth limit.
- Run state serialisable from the start (reconnects, debugging). Telemetry hooks from the first playtest build.

## 5. Roadmap

| Phase | Content | Exit / gate |
|---|---|---|
| 0 Foundations | Unity 6.5, URP, NGO, repo, Editor bridge | Project compiles, tests run |
| **Slice 0 (now)** | Networked crew room: walk, dash, bump, role zones, countdown, stub mission (see `docs/slice-0-crew-room.md`) | Acceptance criteria 1–11 |
| 1 Sequence core | Matcher with positions, linter, triggers/slots, editor "type & see matches" tool | Unit-tested; paper/editor playtest of dense interleaving |
| 2 Pilot greybox | Ship, 3 slots, enemies, energy; debug panel replaces the engineer | Flying feels good |
| **3 Live 2-player (gate)** | Engineering space with bridges, slot snapping, token carrying, live corruption experiments | Two people play a 5-min mission; judge the live conflict, engineer workload, preview trust |
| 4 Online hardening | Lobby/relay, reconnect, host-authoritative commands for building | Playable over the internet |
| **5 Vertical slice (gate)** | One full run: 3 missions + boss, rewards, tutorial v0, ~10 abilities | Strangers finish a run unaided |
| 6 Content + meta | Tokens, abilities, enemies, bosses, unlocks, balancing via linter + telemetry | |
| 7 Polish + launch | Art, audio, accessibility (color-blind tokens), localisation, playtests, Steam | |
| Later | Extra engineers with additional duties; pipe post uses; dynamic mapping (C6) | |

Gates = stop and judge the fun before going on.

## 6. Risks

| Risk | Mitigation |
|---|---|
| Live building overwhelms the engineer or feels pointless | Tunable build lock, corruption rate and passive automation; test in Phase 3 first |
| Physical token carrying makes building too slow or clumsy | Test carrying vs. cursor in Phase 3; tune carry/travel distances |
| Pilot cannot read the effects of the engineer's changes | Preview config (B5), activation highlighting, short activation log |
| Networked physics (bump/throw) feels bad or costs too much | Few small throwables, host-authoritative, hub as the first netcode test |
| NGO lacks prediction tools for the pilot's fast movement | Pilot movement is low-frequency enough for a co-op game; revisit (Fusion) after the first online playtest |
| 3D engineer world is costly (art, camera, two views) | Greybox bridges first; stylised low-detail terrain shared with pilot view |
| Onboarding too hard (matching + overlap + two roles) | Tutorial in the vertical slice, cold pair-playtests with new players |
| Scope creep (extra engineers, pipe post, dynamic mapping, D1–D4) | Parked until after the vertical slice |
| Agent-driven development drifts without feel checks | Human checkpoints with screen recordings after movement, bump and full flow |
| Binary art assets bloat the Git history | Set up Git LFS (or an alternative) before the first real art commit |

## 7. Open Questions

Kept in `docs/PARKING_LOT.md` until they become relevant.
