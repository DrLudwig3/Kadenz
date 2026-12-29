# Parking Lot & Working Agreements

*Living doc. Small detail questions go here until they become relevant. Add new items as you find them; don't interrupt the human with them.*

## Working agreements

1. **Detail questions don't interrupt the current focus.** Write them here and raise them only when they become relevant or block the work in progress.
2. Decisions made without asking go into `PROGRESS.md` under "Assumptions".
3. Agent-driven development: small commits per work package, human checkpoints for feel and look.

## Parking lot

| Topic | Note / current thinking | Relevant when |
|---|---|---|
| Map table: how the mission is chosen | Preferred (most fun): everyone picks a preference, one is chosen by weighted random; needs a clear on-screen display and a good transition into play mode. Simpler fallback: everyone can select, no vote/draw. Decision pending; slice 3 plans the simple version. | Map table becomes interactable (after slice 0) |
| Mission length and number of missions per run | Planned: a run lasts until the ship is lost (`slice-3-run-and-upgrades.md`). Mission length stays 180 s for now; a boss as the end is open | Run structure / vertical slice |
| Reward types and drafting rules | Planned: ship upgrades, 1 of 3, during missions (`slice-3-run-and-upgrades.md`). New abilities, tokens and triggers as rewards are still open | Vertical slice |
| Pipe post: where it earns its place | Ideas: reward/token delivery to engineering, consumables to the cockpit, token recycling | After the engineering space exists |
| Steam lobby/relay vs. Unity Relay/Lobby | Open | Online hardening |
| Git LFS | Plain Git for slice 0; set up before the first real art commit | First art import |
| Dash/bump numbers | Starting values in the spec; tune at the first human checkpoint | WP3 / WP5 |
| Voice chat / quick comms | Open | First online playtest |
| Crew art details | Face style, outfit variants, player colour accents | Character art |
| Unity 6.5 LTS status | Pinned to 6000.5.10f1 (installed on the dev machine). LTS status not checked by the agent; pinned version stays either way | WP0 (resolved: pinned) |
| Extras during a mission | They help on the engineering deck. Keeping extras in the hub would need additive or per-client scenes | Mission structure / 3+ player playtests |
| Crash detection time | A crashed client is detected after Unity Transport's ~30 s timeout. Could lower `DisconnectTimeoutMS` / heartbeat, at the risk of drops on hitches | Online hardening |
| Client-side feel of bumps | Host decides bumps from its (slightly delayed) view of client positions; on high latency hits may look off on the client. Options: lag compensation, client prediction of knockback | First online (non-LAN) playtest |
| Pilot zone next to the lift | Bumping the pilot towards the lift cannot eject them (the lift blocks knockback). Fine as cover, or move the zone off the lift | Layout pass / checkpoint feedback |
| Fall-out sequence in other scenes | `FallSequence` (Core) + `CrewPlayer` fall RPC + `CrewRoom.HasFallenOut`/`RespawnPosition`. The engineering scene needs its own respawn anchor and fall check (same pattern) | Engineering scene |
| Dash-ready dot for other players | Only the local player sees their own dot. Showing everyone's readiness needs it replicated | Playtest feedback |
| Stool kicks on clients | The host decides hits from its view of client positions, so a client briefly stops at a stool before it flies (one round trip). Options: let dashing players pass through props, or client-side prediction | First online (non-LAN) playtest |
| Cans: catch timing online, aim assist, drink effect | Hits and catches are decided by the host on its view of the can, and the catch press reaches it half a round trip late, while the client sees the can late too. Fine on LAN; online the window may need to open "in the past" (host keeps a short hit grace) or be client-predicted. Others do not see someone's catch attempt (disc is local). Open: soft aim assist towards players, and whether drinking does anything fun | First online playtest / WP9 (teacup throw is the same mechanic) |
| Unreachable items | Items are "lost" only when they fall below the room. Items stuck somewhere nobody can reach are not detected yet; protected items (tokens) will need that | Tokens / engineering scene |
| More kickable props | Only stools are physics props. Crates/teacups could reuse `DashableProp` (network object + rigidbody under `Props`) | Layout pass / WP9 teacup |
| Firing direction sockets | The ship always fires forward. Owner's idea: sockets on the engineer's side that define sideways shots; alternatively only certain abilities change the direction | Engineering space (slice 3) |
| Real HUD/UI | IMGUI placeholders for host/join, HUD, mission stub; legacy TextMesh labels. Replace with UI Toolkit/uGUI + proper fonts | Menus / lobby UI |

