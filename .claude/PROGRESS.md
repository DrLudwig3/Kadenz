# PROGRESS — Slice 0 (networked crew room)

*Keep this file current. A new session must be able to continue from here alone.*

**Current WP:** WP0 (not started)
**Branch:** `slice-0`
**Last updated:** —

## Work packages

| WP | Task | Status | Notes |
|---|---|---|---|
| WP0 | Project skeleton, packages, asmdefs, CLAUDE.md conventions, editor bridge | not started | |
| WP1 | Core: RoleSlots, HubFlow, DashState, BumpResolver + EditMode tests | not started | |
| WP2 | NGO bootstrap, host/join debug UI, spawning, movement sync | not started | |
| WP3 | Player controller: move, dash, keyboard + gamepad, camera | not started | **Checkpoint 1 (human review)** |
| WP4 | Crew room greybox, RoleZones, map table prop + empty Interactable | not started | |
| WP5 | Bump: host-resolved knockback, stagger, bump out of zone | not started | **Checkpoint 2 (human review)** |
| WP6 | Network wiring of zones/flow, countdown UI, stub mission, return, disconnects | not started | **Checkpoint 3 (human review)** |
| WP7 | 2-client network integration test, Windows build script | not started | |
| WP8 | Hand-off README, conventions for art swap, known issues | not started | |

Status values: not started / in progress / done / blocked.

## Acceptance criteria (from the spec)

| # | Criterion | Status |
|---|---|---|
| 1 | Host + client join, see each other, smooth movement | |
| 2 | Keyboard + gamepad, fixed camera, hot-plug | |
| 3 | Dash with cooldown feedback | |
| 4 | Bump knockback, host-decided | |
| 5 | Zones: occupancy rules and visuals | |
| 6 | Countdown start/cancel rules | |
| 7 | Bump out of zone frees it and cancels countdown | |
| 8 | Launch to stub mission with correct roles, return | |
| 9 | Disconnect frees zone, cancels countdown, rejoin works | |
| 10 | Automated tests pass (EditMode + 2-client) | |
| 11 | Standalone build works | |

## Assumptions (decided without asking)

*(none yet — add each small decision here with a one-line reason)*

## Known issues / problems

*(none yet)*

## Checkpoint log

*(date, WP, what the human should look at, human feedback)*

## Next steps

1. Start WP0.
