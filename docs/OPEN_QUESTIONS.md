# Open Questions (for the owner)

*Decided by best guess while implementing slices 1 and 2 on 2026-12-26. Each works as described; change your mind freely. "Where" says what to touch. Numbers live in `Assets/Kadenz/Settings/MissionTuning.asset` and `AbilityLibrary.asset`.*

## Slice 3 (planned, not built)

The run, charge, upgrades and triggered propellers are written down in `slice-3-run-and-upgrades.md`; its section 9 lists what the owner still has to decide, first of all whether each side picks upgrades for the other. The spec answers 4, 11, 15 and 16 below; the "current guess" there is what the game does today.

## Worth deciding after the first playtest

| # | Question | Current guess | Where |
|---|---|---|---|
| 1 | Should damage knock tokens out of the guns? | Yes: every **second** unshielded hit throws one random token onto the catwalk in front of its gun. At one per hit, the guns were empty after about ten hits | `HitsPerLostToken` (0 = off) |
| 2 | Should engineers see enemies and shots below the ship? | No, only the ground, the hits (screen shake, lost token) and the status bars. A rough, visual-only position feed would be the next step | New data in `MissionLink` |
| 3 | How does a mission end? | Survive 180 s = destination reached; hull 0 = ship lost. After 5 s everyone goes back to the crew room. No reward yet | `MissionSeconds`, `ResultSeconds` |
| 4 | Does the loadout carry over to the next mission? | No, every mission starts with the same loadout | `StartLoadout`, `MissionLink.HostStart` |
| 5 | Where do tokens come from? | Endless crates: `L R H A` on the left of the deckhouse, `S G X U` on the right, so building means walking or throwing. Any crate takes any token back | `ContentBuilder.BuildDeck` |
| 6 | How many sockets per gun? | 6 at the start, up to 8 through an upgrade, the same for every trigger. The concept wants short sequences for frequent triggers; for now only the cooldown (base + per token) does that job | `Sockets` per slot in `StartLoadout`; `Loadout.MaxSockets` |
| 7 | What do players 3 and 4 do? | They walk the engineering deck and help, instead of only watching | `CrewSession.IsWalking` |
| 8 | Can engineers rewire triggers mid-flight? | Yes, freely, with the lever at the front of each gun. A trigger can only be in one slot. The slot's running cooldown stays | `TriggerSwitch` |
| 9 | What happens to a sequence with no ability in it? | The trigger does nothing and has no cooldown | `PilotSim.Fire` |
| 10 | Sideways shots through sockets on the engineer's side? | Not built. The ship fires forward; only the two broadsides fire sideways | `PARKING_LOT.md` |
| 11 | How does an upgrade add a slot or sockets? | Prepared, not built: slot 4 is a gondola that is out of order until it is repaired; more sockets = a longer opening in the gun. When you get them and what they cost is open | `StartLoadout` (length and `Sockets`) |
| 12 | Are gondolas at different heights easy enough to navigate? | Rear pair 1.2 m lower, reached by a ramp, so it fires below the front pair. Higher would not work: throws would not reach | `RearFloor` in `EngineeringDeckBuilder` |
| 13 | Can the deckhouse be entered? | No, but it is large enough (4.4 × 9 m) and has a door | `BuildBoilerHouse` |
| 14 | Should all throws reach? | From the railing in the middle, every socket of the nearer guns is in reach (about 5 m). Longer diagonals fall into the gap | `ThrowSpeed`, gondola positions |
| 15 | What do batteries buy, and when? | Nothing yet: they are only counted in the machine room and stay stored between missions. Obvious uses: repair the fourth gondola, longer loading chambers, more propeller sockets | `MissionLink.Batteries`, `MachineRoom` |
| 16 | What are the propellers for in the end? | For now each token is a small constant bonus (speed, damage, shield, energy). The owner wants to use them differently later | `PropellerBonus`, `Propellers` and `StartPropellers` in `MissionTuning` |
| 17 | Can a battery get lost? | Yes: overboard, or when the mission ends before it is delivered | `_whenLost` on `PF_Battery` |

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
