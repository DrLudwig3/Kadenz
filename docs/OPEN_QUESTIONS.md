# Open Questions (for the owner)

*Decided by best guess while implementing slices 1 and 2 on 2026-12-26. Each works as described; change your mind freely. "Where" says what to touch. Numbers live in `Assets/Kadenz/Settings/MissionTuning.asset` and `AbilityLibrary.asset`.*

## Worth deciding after the first playtest

| # | Question | Current guess | Where |
|---|---|---|---|
| 1 | Should damage knock tokens out of the racks? | Yes: every **second** unshielded hit throws one random token onto the bridge in front of its rack. At one per hit, the racks were empty after about ten hits | `HitsPerLostToken` (0 = off) |
| 2 | Should engineers see enemies and shots below the bridges? | No, only the ground, the hits (screen shake, lost token) and the status bars. A rough, visual-only position feed would be the next step | New data in `MissionLink` |
| 3 | How does a mission end? | Survive 180 s = destination reached; hull 0 = ship lost. After 5 s everyone goes back to the crew room. No reward yet | `MissionSeconds`, `ResultSeconds` |
| 4 | Does the loadout carry over to the next mission? | No, every mission starts with the same loadout | `StartLoadout`, `MissionLink.HostStart` |
| 5 | Where do tokens come from? | Endless crates: `L R H A` on the left, `S G X U` on the right, so building means walking. Any crate takes any token back | `ContentBuilder.BuildDeck` |
| 6 | How many sockets per rack? | 8 for every trigger. The concept wants short sequences for frequent triggers; for now only the cooldown (base + per token) does that job | `Loadout.SocketCount`, trigger cooldowns |
| 7 | What do players 3 and 4 do? | They walk the engineering deck and help, instead of only watching | `CrewSession.IsWalking` |
| 8 | Can engineers rewire triggers mid-flight? | Yes, freely, with the lever left of each rack. A trigger can only be in one slot. The slot's running cooldown stays | `TriggerSwitch` |
| 9 | What happens to a sequence with no ability in it? | The trigger does nothing and has no cooldown | `PilotSim.Fire` |
| 10 | Sideways shots through sockets on the engineer's side? | Not built. The ship fires forward; only the two broadsides fire sideways | `PARKING_LOT.md` |

## Rules picked where the concept was silent

| Topic | Guess |
|---|---|
| Not enough energy | Matches are paid in firing order. One that cannot be paid fizzles, the others fire. The cooldown starts anyway |
| Energy made and used in one sequence | Counts at once if it comes first (`RGL` before a bomb pays for it) |
| Passive triggers during their cooldown | The event is lost, not saved up. This is also what stops self-feeding chains |
| "Per 100 damage" | Overkill does not count |
| Shield | Absorbs one hit, then it is gone; firing it again only refreshes the time |
| Attack upgrade `A L U` | +25 % for the attack that ends directly before `U`, nothing else in the sequence |
| Pilot disconnects or closes the game | Mission ends for everyone, because the combat only exists on the pilot's machine |
| Falling off the deck | Same as in the crew room: shrink, fade, back on the right platform. A token that falls is gone |

## Balance

A simple bot (follows enemies, dodges shots, loses no tokens) flew 20 missions per loadout with the current numbers. It only shows that the numbers are not absurd, not that they are fun.

| Left click | Right click | Per 100 damage | Missions survived |
|---|---|---|---|
| `LAL` (start) | `RHXAHL` | `RGL` | 5 of 20 |
| `LALALAL` | `RHXAHL` | `RGL` | 20 of 20 |
| `RALALU` | `RHXAHLAL` | `RGLSR` | 20 of 20 |
| nothing that fires | | | 0 of 20 (lost after about 29 s) |

If building feels too rewarding, raise enemy health or lower `SpawnIntervalEnd`.
