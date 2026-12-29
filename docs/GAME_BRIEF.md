# Kadenz — Game Brief (for the implementing agent)

*Working title. This brief gives context; the binding spec is the active slice's file (see `.claude/CLAUDE.md`).*

## The idea in one paragraph

A cooperative 2+ player online roguelike set on a Victorian steampunk airship. The **pilot** flies the ship in a top-down field and fires abilities; the **engineers** build, in real time, the **token sequences** behind those abilities. Every ability is tied to a short sequence of tokens (like stratagem inputs in Helldivers 2). A **master sequence** is scanned for *all* abilities hidden inside it, and tokens can overlap, so one trigger can fire several abilities at once. Building dense, overlapping sequences is the craft. The pilot wants to fire while the engineer is rebuilding exactly that sequence: communication under pressure is the co-op game.

Not needed for slice 0, but good to know: tokens are physical objects the engineer carries and snaps into slots; there is no build phase between fights; the pilot cannot walk during a mission.

## Run structure (target, not slice 0)

1. **Crew room (hub):** neutral shared space. Everyone spawns here, can walk, dash, bump each other and (later) pick up and throw props. A map table (later) is where the next mission is chosen.
2. **Launch:** two role zones, **engineer** at the engineering hatch and **pilot** at the cockpit lift. Players walk in and out freely. When both zones are occupied by two different players, a short visible countdown runs; if both are still in place at the end, both are transferred to their play areas.
3. **Mission:** the pilot flies in the top-down field, engineers build on bridges over a ground that mirrors the pilot's view.
4. **Back to the crew room:** choose the next, harder destination. Upgrades are chosen during missions and last until the ship is lost, which ends the run (planned: `slice-3-run-and-upgrades.md`). A boss may come later.

## Tone and style

- Playful party co-op, friendly chaos. Reference feel: Overcooked, Moving Out, House Flipper.
- Stylised low-poly, Victorian steampunk zeppelin, warm golden-hour palette, muted environment so gameplay-relevant colours pop. Characters are humans, chunky and toy-like.
- Camera in the hub: fixed 3/4 top-down (about 55°), roofless cutaway room.
- **For slice 0 use placeholders only** (primitives, capsules). Art comes later and replaces them via prefab variants.

## Crew room layout (greybox, slice 0)

Floor about 12 × 8 m, low walls. Left: a hatch block with the **engineer zone** (about 2 × 2 m) in front. Right: a lift cylinder with the **pilot zone** (about 2 × 2 m). Centre/back: a large **map table** (non-interactive prop for now, with an empty `Interactable` and the anchor `Anchor_Interact_MapTable`). A few crates and stools as obstacles.

## Design principles to respect

- **Chaos is a feature** (dash, bump, later throw), but it must be readable and never block progress.
- **Readability above all:** players must always be able to see who is in which zone and what is about to happen.
- **Host decides** everything that matters for fairness (zone occupancy, bump outcomes, launch).
- Small, testable rules in plain C# (`Kadenz.Core`), thin engine and network layers around them.

## Out of scope for slice 0

Menus, lobby UI, combat, sequence engine, final art, audio, character customisation, rebinding, mission selection, throwing (stretch only).
