# Slice 1 — Sequence Core (Spec)

*Status: **built 2026-12-26**, human checkpoint pending. Differences: section 6. Phase 1 of the roadmap. Goal: **the token/sequence rules exist as tested plain C#, and a human can type a sequence in the Editor and see exactly what fires.** Concept: `design/spielkonzept-kadenz.md` (sections 2–6 and 8). Followed by `slice-2-pilot-greybox.md`, which uses this engine.*

## 1. Decisions for This Slice

| Topic | Decision | Source |
|---|---|---|
| Matching | Contiguous substrings only; tokens are not consumed; overlap is the point; no rhythm | Concept §2 |
| **Same ability found several times (C2)** | **Fires once per occurrence** | Owner, 2026-12-26 |
| Firing order | By start position, left to right; ties: shorter first, then library order | Proposed |
| Alphabet | Neutral `L`, `R`, `H` (`H` in the guard role); typed `A` attack, `S` shield, `G` energy, `X` heavy attack (energy cost 1), `U` upgrade | Proposed starter set |
| Energy | Slice 1 only *calculates* the cost of an activation (sum of its tokens' cost). The energy store comes in slice 2 | Roadmap |
| Mapping | Static, small hand-built library | Concept C6 |
| Algorithm | Naive scan. Aho-Corasick only when the library makes it necessary | Plan §4 |

## 2. Goal & Acceptance Criteria

1. The matcher returns every occurrence of every library ability in a master sequence, each with ability, start and length, in the order above. Empty master, empty library and patterns longer than the master return nothing.
2. All rows of the table in section 4 pass as tests.
3. The linter reports with severity: containment (error, unless listed as intentional), duplicate sequences (error), typed token on an edge (warning, except upgrades with `U` at the end), `U` anywhere but the end (error), attack without an attack-type token and likewise for the other types (error), unknown token (error).
4. The linter calculates the overlap depth for every ordered pair, including an ability with itself, and the marginal cost (length − overlap depth).
5. The starter library passes the linter without errors or warnings. An EditMode test lints the real asset, so a bad library fails the test run.
6. Triggers and slots: a trigger has a kind (active/passive), a master sequence with a maximum length, and a cooldown of base + per-token × length. A loadout has 3 slots shared by active and passive triggers. A trigger refuses to fire during its cooldown.
7. Editor window `Kadenz/Sequence Lab`: type or click a master sequence and see at once each activation as a bar under the tokens it uses, the total count, energy cost, cooldown and density (activations per token). A second tab shows linter results and the overlap table.
8. Core stays free of UnityEngine; all tests pass; console clean.

**Stretch:** the lab suggests the shortest master sequence containing a chosen set of abilities.
**Out of scope:** effects, energy store, enemies, passive event chains, in-game UI, networking, token carrying, joker token, dynamic mapping, rewards.

## 3. Architecture

- `Core/Sequences/` (namespace `Kadenz.Core.Sequences`): `Token`, `TokenSequence`, `AbilityPattern`, `SequenceLibrary`, `SequenceMatcher`, `Activation`, `LibraryLinter`, `Trigger`, `Loadout`.
- `Content/` (**new asmdef `Kadenz.Content`**, references Core): ScriptableObjects `TokenSet` and `AbilityLibrary`, converted to Core types. Holds data only, no rules. Needed because Core may not reference UnityEngine and slice 2 needs the data at runtime.
- `Editor/SequenceLab/`: the window (UI Toolkit). It only displays results from Core.
- Tokens are compared by id, never by display letter. Core data stays serialisable: slice 2 sends the loadout over the network.

## 4. Starter Library and Expected Results

| Ability | Sequence | Type | Role |
|---|---|---|---|
| Basic shot | `L A L` | Attack | Chains with itself |
| Strong shot | `R A L` | Attack | Chains into Basic, not itself |
| Broadside A | `R H A L L` | Attack | Cycle pair, chains into B with depth 2 |
| Broadside B | `L L A H R` | Attack | Cycle pair, chains back into A with depth 1 |
| Shield | `L S R` | Shield | |
| Generate energy | `R G L` | Energy | |
| Bomb | `R H X A H L` | Attack | Costs 1 energy (`X`) |
| Attack upgrade | `A L U` | Upgrade | Generic, so weak; 1 extra token after Basic or Strong |
| Shield upgrade | `L S R U` | Upgrade | Specific; **intentionally** contains Shield |

The concept's cycle pair (`R A L L` / `L L A R`) is not used as written: `R A L L` contains Strong shot. The guard token `H` fixes that and keeps the depth-2 link.

Checked with a throwaway script (positions start at 0, once per occurrence):

| Master | Activations |
|---|---|
| `LALAL` | Basic@0, Basic@2 |
| `RALAL` | Strong@0, Basic@2 |
| `RHALLAHR` | Broadside A@0, Broadside B@3 |
| `RALALU` | Strong@0, Basic@2, Attack upgrade@3 |
| `LSRU` | Shield@0, Shield upgrade@0 |
| `RALALSRGL` | Strong@0, Basic@2, Shield@4, Energy@6 (9 tokens instead of 12) |
| `LAXL` | nothing |

What an upgrade does to the ability it ends on is an effect and belongs to slice 2; here it is just another activation.

## 5. Work Packages (in order)

| WP | Task | Done when |
|---|---|---|
| S1-WP1 | Tokens, sequences, library, matcher + tests | Acceptance 1–2 |
| S1-WP2 | Linter with overlap table + tests | Acceptance 3–4 |
| S1-WP3 | `Kadenz.Content`, starter library assets, lint test on the real asset | Acceptance 5 |
| S1-WP4 | Triggers, cooldown, loadout + tests | Acceptance 6 |
| S1-WP5 | Sequence Lab window | Acceptance 7 → **Checkpoint** |

**Human checkpoint (after WP5):** build sequences in the lab. Is finding dense overlaps satisfying? Are three-token patterns enough to play with? Is it readable why something fires? Library changes are cheap here and expensive later.

## 6. Built Differently

- No `OncePerAbility` setting: the owner decided for once per occurrence.
- Token ids are the characters themselves, so a sequence is a plain string (also over the network). `.` is an empty socket.
- Instead of a maximum length per trigger, every slot has 8 sockets.
- The lab is IMGUI, not UI Toolkit. Its stretch goal (shortest sequence for a set of abilities) is not built.

## 7. Open Points (do not block)

- Trigger lengths and cooldown numbers: placeholder values, tuned in slice 2.
- Token colours and icons: flat colours in the lab; final colour-blind-safe set comes with the art.
