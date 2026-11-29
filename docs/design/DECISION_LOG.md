# Kadenz — Decision Log & Discussion Summary

*Chronological summary of the planning discussions with Claude (21.–28.11.2026). The concept itself (`spielkonzept-kadenz.md`, as of 10.07.2026) predates this log. Each entry: what was decided, and why.*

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

All documents and this summary exported for the Git repo.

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
| `docs/PARKING_LOT.md` | Parked questions and working agreements |
| `docs/SETUP_CHECKLIST.md` | One-time setup for the human |
| `CLAUDE.md`, `PROGRESS.md` | Agent instructions and live status |
| Whiteboard on claude.ai | Visual overview: https://claude.ai/artifact/WZC1p1q2FenRXQNcWpDFy7 |
