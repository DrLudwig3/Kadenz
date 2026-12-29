# Slice 3 — Run and Upgrades (Spec)

*Status: **draft, 2026-12-29, waiting for the owner's approval; nothing is built.** Goal: **a roguelike run: the crew collects charge during a mission, turns it into upgrades that last until the ship is lost, and picks the next, harder destination in the crew room.** Gate question: does the crew talk about where the charge goes and which upgrade to take? Requires slice 2 with cargo and propellers.*

The roadmap planned the engineering space as phase 3; that was already built in slice 2. This slice takes the run and the rewards from phase 5 instead.

## 1. Decisions

"Owner" = said by the owner. "Proposed" = suggested by Claude, open until the owner approves this spec.

### The run

| Topic | Decision | Status |
|---|---|---|
| Structure | Roguelike. Upgrades last for the whole run; the run ends when the ship is lost | Owner |
| Between missions | The crew chooses where to go next. Difficulty rises whichever way it goes | Owner |
| When upgrades are chosen | During missions only; between missions everyone is in the crew room | Owner |
| Lost with the ship | Upgrades, stored charge, sequences. The next launch starts a fresh run | Upgrades: owner. Rest: proposed |
| Carried to the next mission | Upgrades, charge (also overfilled), open choices, hull points, tokens in guns and propellers | Proposed |
| Hull between missions | Damage stays, with a small repair after each mission, so a safer route can be worth it | Proposed |
| Not carried over | Loose tokens, small batteries that were not delivered, the pilot's energy (back to its start value) | Proposed |
| End of a run | Endless until the ship is lost. The planned boss comes later | Proposed |

### Charge and batteries

| Topic | Decision | Status |
|---|---|---|
| Two big batteries | **Pilot battery, yellow. Engineer battery, blue.** A full one gives its side a choice | Owner |
| Small batteries | Glow **half blue, half yellow**: they fit either big battery. Whoever carries one decides where it goes | Owner |
| Sources in one colour | Fill only the battery of that colour, e.g. a yellow glowing power station on the ground | Owner |
| Several sources | More will follow; each fills one battery directly or drops small ones | Owner |
| Where the big batteries stand | On opposite sides of the machine room, so choosing = where you carry it | Proposed |
| Word | **Charge**, because "energy" already pays for the pilot's heavy attacks | Proposed |

### Choosing

| Topic | Decision | Status |
|---|---|---|
| Choice | 1 of 3; the mission goes on meanwhile | Owner |
| Who picks for whom | **Crossed: the pilot picks an engineers' upgrade, the engineers pick a pilot's upgrade** | Owner's idea ("or something like that"), still to confirm |
| Engineers | Three stands at the machine room, each with a preview and a lever. Pulling one takes that upgrade | Owner |
| Pilot | A UI element that looks like part of the cockpit, in the pilot's yellow: a gauge fed by a glass pipe with glowing yellow liquid | Owner |
| Pilot's input | D-pad left / up / right or keys `1` `2` `3`. Free today, usable while flying and firing | Proposed |
| Time limit | None. Waiting costs enough: the upgrade is not working yet | Proposed |
| **Split information** | Each side sees only its own three options, and only *that* the other battery is full. They have to tell each other | Owner leans this way |

### Rarity

| Topic | Decision | Status |
|---|---|---|
| Levels | Common, uncommon, rare, epic: four levels **of the same upgrade** | Owner |
| Getting them | A full battery offers common. Letting it fill again raises the rarity | Owner, as an add-on after the basic choice |
| Options while waiting | The same three improve in place; they are not drawn again. The crew knows what it waits for, and waiting is no way to get other options | Proposed |
| Value | One uncommon is worth slightly more than two commons, and so on. The price: flying without the upgrade, and losing the charge if the ship is lost | Proposed |

### Propellers

| Topic | Decision | Status |
|---|---|---|
| Two kinds | **Constant:** tokens in it give a bonus, order does not matter (built). **Triggered:** fires its sequence on an event, e.g. every 10 enemies destroyed | Owner |
| Changing the kind | Both start constant. An engineers' upgrade turns one into a triggered one; its constant bonus is gone, which is the trade-off | Proposed |

## 2. Goal & Acceptance Criteria

1. **Batteries:** two big batteries at the machine room show their charge as glowing liquid. A small battery can be delivered to either; a full battery (epic) refuses more. Everyone sees both levels.
2. **Colours:** blue and yellow glow mean engineer and pilot charge and nothing else (section 5). Charge is always glowing liquid in glass, so the shape tells it apart as well.
3. **Engineers' choice:** when the blue battery is full, the three stands light up. Coming close shows what an upgrade does; pulling its lever takes it and closes the other two. If two players pull at once, the host accepts the first.
4. **Pilot's choice:** when the yellow battery is full, three cards flip up beside the cockpit gauge. One press takes one, without letting go of steering or firing. Cards show a symbol and about three words.
5. **Split information:** the engineers' screen never shows the pilot's options and the other way round. Both see that the other has an open choice, and what was taken in the end.
6. **Upgrades** from section 4 work on both sides at once, are visible on the ship where section 4 says so, and never appear when they could do nothing.
7. **Rarity:** a second, third and fourth filling improves the same three options. The level is readable without colour.
8. **Run:** the state of section 1 survives the return to the crew room and the next launch, also when players swap roles in between. When the ship is lost, everything resets and the crew sees how far it got.
9. **Destinations:** the map table offers three, each with its danger and its power sources. One is preselected, so launching never gets stuck. Every next mission is harder than the last, on every route.
10. **Power stations** glow yellow on the ground, visible to pilot and engineers. Flying over one draws its charge into the yellow battery, once; then it is dark on every machine.
11. **The engineers' own source** fills the blue battery without the pilot's help.
12. **Triggered propeller:** shows a counter, fires its sequence when it is full and starts again. A self-feeding chain stops (test).
13. **Network:** all of it works with the pilot as host and as client. If a mission ends because the pilot disconnects, the run survives on the host with the state from before that mission. If the host leaves, the run is gone.
14. Rules are in Core and EditMode-tested, network tests cover delivery, both choices, carry-over and reset; numbers are in ScriptableObjects; console clean; Windows build succeeds.

**Out of scope:** boss, story, shops, unlocks between runs, saving a run, new abilities or tokens as rewards, enemies in the engineers' view, enterable deckhouse, final art, audio, menus, lobby/relay.

## 3. How Charge Works

- A small battery = 1 charge. A power station = 1 charge.
- **Price of a level:** 3 charge for the first three levels bought on a battery, 4 for the next three, then 5, then 6 (stays there). It counts **levels, not choices**: one uncommon raises the price as much as two commons, so waiting is no way around the rising price.
- Taking an upgrade spends all filled levels. Charge beyond the last full level stays.
- A battery holds at most four levels. From empty, the first epic costs 3 + 3 + 3 + 4 = 13 charge.

**Pace (calculated, not played):** a 180 s mission has about 8 catchable crates. If all are caught and delivered, six missions give about 48 charge; with about 5 more per mission from other sources it is about 78, or 39 per battery. That buys about 9 levels each, so **up to 18 levels in a very good six-mission run**, less if crates are missed or batteries lost. An epic takes more than one mission's crates, so it is a plan across missions.

## 4. Upgrades (first pool, all numbers tunable)

All are stackable unless noted. The columns are common / uncommon / rare / epic.

### For the engineers (picked by the pilot, yellow battery)

| Upgrade | Levels | Notes |
|---|---|---|
| Repair the fourth gondola | 4 / 5 / 6 / 8 sockets | Once. The concept calls extra slots very rare, so it gets a low draw weight |
| Longer loading chamber | +1 on one gun / +1 on two / +1 on all / +2 on all | Shortest guns first, 8 is the maximum. Gone when all are full. Visible as a longer niche |
| Extra propeller socket | +1 on one / +1 on both / both and +25 % bonus / both and +60 % bonus | Once. 4 sockets is the maximum of the current engine |
| Better bearings | Constant propeller bonuses +20 / +45 / +75 / +110 % | |
| Triggered propeller: destroyed enemies | Fires every 14 / 10 / 7 / 5 enemies | One propeller per upgrade, left first. Gone when both are converted |
| Triggered propeller: hits taken | Every 3 / 2 / 1 hits / 1 hit and a 2 s shield | As above |
| Triggered propeller: caught crates | Every crate, sequence fires 1 / 2 / 3 / 4 times | As above |
| Token clamps | Every 3rd / 4th / 5th / 7th hit knocks a token out | Today every 2nd. A better level replaces a worse one |
| Light boots | Walking speed +6 / +13 / +21 / +30 % | |
| Dash springs | Dash cooldown −10 / −22 / −35 / −50 % | A better level replaces a worse one |

### For the pilot (picked by the engineers, blue battery)

| Upgrade | Levels | Notes |
|---|---|---|
| Reinforced hull | +2 / +5 / +8 / +12 hull points, also repairs as many | Start: 10 |
| Emergency repair | 3 / 7 / all / all and +2 maximum | Only offered when damaged |
| Faster ship | +5 / +11 / +18 / +26 % speed | |
| Heavier ammunition | +8 / +18 / +30 / +45 % damage | |
| Quick loading | Trigger cooldowns −5 / −11 / −18 / −26 % | Multiplies, so it never reaches zero |
| Bigger energy store | Maximum +2 / +5 / +8 / +12, start energy +1 / +2 / +4 / +6 | |
| Thicker shield | Shields last +1 / +2.5 / +4 / +6 s | |
| Cargo magnet | Catches crates and stations from +0.5 / +1.1 / +1.8 / +2.6 m further away | |
| Second wind | +0.3 / +0.7 / +1.1 / +1.6 s safe after a hit | |

That is 19. Options are drawn without duplicates within one choice, from the host's seeded random numbers.

**Triggered propellers in detail:** the sequence is scanned like in a gun, costs energy and can fizzle. After firing it ignores events for a short time, the same rule that already stops self-feeding passive triggers. Hits can still knock tokens out.

## 5. Colours and Signs

| Colour | Means | Used for |
|---|---|---|
| **Yellow glow** | Pilot charge | Pilot battery, cockpit gauge, pipe and cards, power stations |
| **Blue glow** | Engineer charge | Engineer battery, the three stands, the engineers' own source |
| **Half blue, half yellow** | Fits either | Small batteries, the pilot's crates, the landing ring on the stern |

What has to move out of the way:

- **`G` token and the pilot's energy bar: from yellow to turquoise**, which the batteries no longer use. The bar matters most: it would sit next to the yellow gauge and mean something else.
- **The pilot's own shots: from yellow to cream.**
- `S` token and shield stay blue: they are opaque or a bubble, never liquid in glass, and mostly far from the blue battery. Check at checkpoint 1.
- **Rarity has no colour**, because the usual blue and gold would clash. It is shown by rings on the gauge, one to four rivets and a richer frame.

**Because the choice is crossed, each side needs a sign for whom it chooses:** the pilot's cards show a small wrench ("for the engineers"), the stands a small ship ("for the pilot").

**Cockpit gauge:** a glass pipe comes in from the edge of the screen and feeds a round gauge. When charge arrives, a surge runs through the pipe, so the pilot sees a delivery land. One ring per level. The cards sit beside it, outside the area where shots have to be read.

## 6. Run and Destinations

- **Map table:** three destinations, drawn after each mission. Anyone can change the selection with Interact; the current one is visible to all. This is the simple version from `PARKING_LOT.md`; the weighted draw stays parked.
- **A destination has:** a name, danger (1–3), number of crates, number of power stations.
- **Difficulty** counts steps. The first mission starts at its danger − 1; every further one adds its danger to the last mission's difficulty. So even the easiest route is one step harder, and a dangerous one stays felt for the rest of the run.
- **Per step:** enemy health +12 %, time between enemies −6 %. More danger offers more power.
- **After a mission:** +3 hull points, not above the maximum.
- **After a loss:** the result shows completed missions and taken upgrades, then the crew room with a fresh run.

| Example | Danger | Crates | Power stations | Character |
|---|---|---|---|---|
| Quiet fields | 1 | 7 | 1 | Safe, little power |
| Freight route | 2 | 11 | 1 | Much to carry, free choice of battery |
| Power district | 2 | 6 | 5 | Fills yellow, so mostly the engineers' ship grows |
| Storm front | 3 | 11 | 5 | Everything, if you survive |

## 7. Architecture

- **`Core/Run/`** (pure C#): `ChargeBattery` (levels, price), `UpgradeDefinition`, `UpgradePool` (draws options, knows what is still useful), `RunState` (everything section 1 carries over), `Destination`, `Difficulty`.
- **`Content/`:** `UpgradeLibrary` (pool with four values each) and `RunTuning` (prices, repair, difficulty, destinations).
- **`Net/`:** a `RunLink` that lives as long as the session. **The host owns the run:** charge, options, choices, destination. It replaces `MissionLink.Batteries`.
- **`PilotSim`** gets the pilot's upgrades as ship values at the start and whenever they change; it stays on the pilot's machine.
- **Loadout:** longer chambers and the repaired gondola only change the number of open sockets, which is already replicated and displayed. The propeller kind is new there.

| Direction | Data | How |
|---|---|---|
| Host → everyone | Charge, levels, upgrades taken, destination, difficulty | On change |
| Host → everyone | Options of both sides. Each screen shows only its own; this is a display rule, not protection against cheating | On change |
| Engineer / pilot → host | Delivery to a battery, choice taken, destination selected | Request, host validates |
| Pilot → host → everyone | Power station drained | Event |

Power stations come from the terrain seed, so their positions need no traffic.

## 8. Work Packages (in order)

| WP | Task | Done when |
|---|---|---|
| S3-WP1 | Colours of section 5; two big batteries, two-colour small batteries, delivery to either, prices | Acceptance 1–2 |
| S3-WP2 | Upgrade pool and effects on both sides, common level; all four values already in the data | Acceptance 6 without triggered propellers |
| S3-WP3 | The three stands, the cockpit gauge and cards, split information | Acceptance 3–5 → **Checkpoint 1: choosing** |
| S3-WP4 | Overfilling and rarity | Acceptance 7 |
| S3-WP5 | Run state, carry-over, map table, destinations, difficulty, end of a run | Acceptance 8–9 → **Checkpoint 2: three missions in a row** |
| S3-WP6 | Power stations and the engineers' own source | Acceptance 10–11 |
| S3-WP7 | Triggered propellers | Acceptance 12 |
| S3-WP8 | Bot runs with upgrades for balance, network tests, build, README | Acceptance 13–14 → **Checkpoint 3: a full run** |

**Human checkpoints:** (1) Can the pilot choose while flying? Do both sides describe their options to each other? Is it clear for whom you choose? (2) Does the route matter? Do upgrades feel like progress? (3) The gate question.

## 9. Open Points for the Owner

| # | Question | If not decided |
|---|---|---|
| 1 | Is the choice crossed? Uncrossed is easier to explain, but gives each side a reason to fill only its own battery | Crossed |
| 2 | What is the engineers' own source? (a) A generator with a crank: steady work for a free moment, with a pause between charges so it cannot be farmed. (b) Blue sparks that jump over the deck after a hit: livelier, but rewards being hit | (a), 1 charge every 45 s at most |
| 3 | Do hull damage and sequences carry over between missions? | Yes, with a small repair |
| 4 | Do small batteries also appear without the pilot, e.g. in the wind or from destroyed enemies? | Later, once the two batteries work |
| 5 | Should repairing the fourth gondola be a normal upgrade or something special? | Normal, but rarely offered |
| 6 | What ends a run besides losing the ship? | Nothing yet, boss later |

None of the numbers has been played. The greybox from slice 2 has not been tried by a human either, so its feedback may change this spec.
