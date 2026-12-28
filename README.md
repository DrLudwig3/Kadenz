# Kadenz

Online co-op prototype (Unity 6.5, URP, Netcode for GameObjects). 2–4 players meet in the crew room: they walk, dash and bump each other; when the **Engineer** zone (left, at the hatch) and the **Pilot** zone (right, at the lift) are held by two different players, a 2 s countdown runs and the mission starts: the pilot flies a top-down shooter, everyone else walks the engineering deck and builds the token sequences behind the pilot's triggers. Specs: `docs/slice-*.md`. Status: `PROGRESS.md`. Decisions waiting for the owner: `docs/OPEN_QUESTIONS.md`.

## 10-minute onboarding

1. **Install** Unity **6000.5.10f1** (exactly this version; see `ProjectSettings/ProjectVersion.txt`) with Windows Build Support.
2. **Open** the repo folder in Unity Hub (the repo root *is* the project). Branch: `slice-2`.
3. **Play in the Editor:** open any scene in `Assets/Kadenz/Scenes` and press Play. Play always starts from `Boot`. Click **Host**.
4. **Second player on the same machine:** menu `Kadenz/Build/Windows Player` (or use an existing build), run `Builds/Windows/Kadenz.exe`, click **Join** (address `127.0.0.1`, port `7777`). Or from a shell:
   ```
   Builds\Windows\Kadenz.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -kadenz-join 127.0.0.1
   ```
   Two builds work too: one with `-kadenz-host`, one with `-kadenz-join <ip>`. Optional: `-kadenz-port <port>`.
5. **LAN:** the host must allow UDP 7777 through the firewall; clients join with the host's LAN IP.

### Try the mission alone

Host, then click **Fly alone** at the top left. **Tab** (Select on a gamepad) changes between cockpit and engineering deck; the ship flies on while you build. The button is only there while you are the only player.

### Controls: crew room and engineering deck

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Dash | Space | South (A / Cross) |
| Interact (vending machine, pick up, take / insert / swap a token, change a trigger) | E | West (X / Square) |
| Use (drink the carried can) | F | North (Y / Triangle) |
| Drop (the carried can or token) | G | East (B / Circle) |
| Throw: hold to aim, release to throw; with empty hands: catch | Q | Right shoulder (RB / R1) |

### Controls: pilot

| Action | Keyboard + mouse | Gamepad |
|---|---|---|
| Fly | WASD | Left stick |
| Triggers (hold to repeat) | Left click, right click, Space | RT, LT, South (A / Cross) |
| Change seats (alone only) | Tab | Select |

Keyboard and gamepad work at the same time and gamepads can be plugged in while playing. Only the focused window gets keyboard input. Button prompts ("[E] Pick up") appear only for you, only when something is in range, and show the button of the device you used last (keyboard key, Xbox or PlayStation button). The bottom of the screen shows all controls as drawn keys (or pad buttons, for the device used last); a button is lit only while it does something.

### The mission

- **Pilot:** the ship always fires forward. The three panels at the bottom are the ship's slots: trigger, tokens, what they fire, cooldown. Chips light up when they fire. Survive until the route bar is full.
- **Engineers:** the airship has a large main deck and four gun gondolas, one per slot. Take a token from a crate at the deckhouse (neutral ones and attack on the left, the rest on the right), carry it over a bridge to a gondola and press Interact at a socket: insert, take or swap. Or **throw it across the gap** from the railing (about 5 m) to someone on the catwalk; that is much shorter than the walk. The sign behind a gun shows what the sequence fires; the recipe list is at the top right. The camera follows you.
- **Cargo:** about every 20 s a crate with a turquoise balloon drifts down the pilot's field. Fly over it and a **battery** drops onto the round stern deck. Engineers carry it to the door of the deckhouse (the machine room), where it is counted. Batteries stay stored for the following missions, until the host closes the session; what they buy is not in the game yet.
- **Propellers:** left and right of the stern deck, 3 sockets each, no trigger: every token gives a constant bonus. `L` `R` `H`: +5% ship speed, `A` `X`: +5% damage, `S`: a shield every 20 s, `G`: 1 energy every 15 s, `U`: nothing yet. Order does not matter, bonuses add up.
- **Fourth gondola:** out of order for now. Its loading chamber is boarded up until an upgrade repairs it (not in the game yet; see "Larger ships" below).
- **Overlap:** every ability found in a rack fires, and tokens count for several abilities: `LAL` fires once, `LALAL` twice, `RALALU` fires a strong shot and a boosted basic shot. Gaps split a sequence.
- **Triggers:** the lever at the front end of a gun changes what sets the slot off: a pilot button, "on every kill" or "per 100 damage".
- **Energy:** each `X` costs 1 energy per activation; `RGL` makes 1. What cannot be paid fizzles (dark flash).
- **Hits:** the deck shakes, and every second hit throws a token out of a gun or propeller, next to where it was. Pick it up and put it back. A shield absorbs a hit.
- Tokens can be dropped, thrown and caught like cans, and a bump makes you drop them. Thrown tokens stay about where they land. The bridges and catwalks have no railing.
- **Larger ships (for testing):** in `MissionTuning.asset`, `Pilot > Start Loadout`: `Sockets` (1 to 8) sets how long a loading chamber is, and a fourth entry repairs the fourth gondola. `Start Propellers > Sockets` (0 to 4) does the same for each propeller, `Propellers` holds the bonuses, `Cargo` how often crates come.

### What to look at in the crew room

- Walk/dash: white dot over your head = dash ready (only you see your own dot).
- Bump: dash into someone → they lean hard into the push direction, then wiggle back upright (stagger). Walking into someone only pushes softly.
- Stools: dash into a stool to kick it across the room; walking into one slides it along.
- Vending machine (red, right wall): stand in front of it and press Interact: it lobs a can at your head (~0.8 s). Press Throw with empty hands as it comes down to catch it, or it hits and staggers you (solo catch practice; `VendingLobTime` 0 makes cans just drop out). The supply is endless; at most 12 cans exist at once (the oldest loose can disappears). Cans can be dashed into and nudged by walking through them; players are not blocked by cans.
- Cans: Interact next to a can picks it up, Drop puts it down, Throw tosses it forward in a flat arc (about 6 m), Use drinks it (the can is gone and a crushed can is tossed over your shoulder; it shrinks away after 2.5 s). Getting bumped or falling out makes you drop it.
- Throwing: hold Throw while carrying a can: you slow down and aim with the mouse cursor (keyboard) or the left stick (gamepad), white dots show the flight and a white marker where it lands (or where it hits a wall or table first). Release to throw. Only you see your preview.
- Getting hit: a thrown can that hits another player staggers them (lean and wiggle like a dash bump, about 6 m/s push) and they drop what they carry; the can bounces off. A staggered player is not hit again, and you are not hit by your own throw for 0.3 s.
- Catching: with empty hands, press Throw just before a can reaches you (a brass disc flashes at your feet for 0.4 s, the catch window). A can passing within 0.75 m lands in your hand instead of hitting you, and a "Catch!" text rises over you (everyone sees it). A missed catch can be retried after 0.7 s, so mashing does not work. While pressing Throw would catch the can, it sparkles (a spinning star) and the Catch button at the bottom of the screen glows. A flying can cannot be picked up, only caught.
- Lost items: every prop has a "When lost" setting (`DashableProp`): cans and trash disappear when they fall overboard, stools come back at their start after 5 s, and items that must never be lost (later: tokens) drop back in at the elevator.
- Balcony (top right, through the gap in the back wall) has no railing: walk or get bumped off it and you shrink away, the screen fades to black and you come back at the **Elevator** (bottom left) in under 2 s. The same safety net catches anyone who ends up below the floor anywhere.
- Zones turn the occupant's colour and show their name. With both zones held: "Launch in 2/1" on screen and on the zones. Leave, get bumped out, or disconnect → countdown stops.
- A mission ends when the ship arrives or is lost, when pilot or engineer click **Back to the crew room**, or when one of them disconnects. Zones are free again afterwards.

### Playtest cheats (Editor host)

Window ▸ Analysis ▸ Cheat Console (package `com.jonasfoerster.cheatconsole`). While the Editor is the host:

| Cheat | Does |
|---|---|
| Launch (P1 + P2) | Puts the two lowest-slot players into the engineer and pilot zones; the normal countdown follows (needs 2 players) |
| Return to room | Ends the mission now |
| Reset players | Everyone back to their spawn point |
| Reset props | Stools back to their start, all cans removed |

On the machine that flies there is also a **Pilot** group: endless energy and invincible.

Add more in `Assets/Kadenz/Net/CrewCheats.cs` (`[Cheat]` on a public method). Keep the list to things used regularly.

## Tuning

**Mission:** `Assets/Kadenz/Settings/MissionTuning.asset` (ship, hull, energy, trigger cooldowns, start loadout, propellers, enemies, waves, cargo, mission length, lost tokens) and `AbilityLibrary.asset` (tokens and colours, abilities with sequence and effect). After changing abilities, open **Kadenz ▸ Sequence Lab**: try sequences and see what fires, and check the library against the design rules. A test runs the same check. A new token also needs a crate, so rebuild the content.

**Crew room and walking:** the numbers are in `Assets/Kadenz/Settings/HubTuning.asset` (move speed, acceleration, gravity, dash speed ×/duration/cooldown, bump impulse/stagger/radius, soft push, stool/can kick speed/lift/spin/walk push, lost-prop respawn delay, vending cooldown/max cans/eject speed/lob time and height, pickup range, drop speed, trash toss/lifetime, fall depth and fall/respawn timings, countdown, zone size, max players, interact range). The stagger lean/wiggle look is on the `PlayerVisuals` component of `PF_CrewPlayer` (cosmetic only). Change them in the Inspector; no code changes needed. Zone *visual* size is generated by the content builder, so rebuild content after changing `ZoneSize` (see below).

## Project layout

```
Assets/Kadenz/
  Core/         pure C# rules, no UnityEngine: RoleSlots, HubFlow, ZoneTracker, DashState, BumpResolver, Knockback, FallSequence, Dispenser
    Sequences/  tokens, abilities, SequenceMatcher, LibraryLinter, Loadout
    Pilot/      PilotSim (ship, shots, enemies, energy, triggers, cargo), PropellerBonus, TerrainRow
  Content/      ScriptableObjects: AbilityLibrary, MissionTuning
  Hub/          crew room components: PlayerMotor, PlayerInputReader, PlayerVisuals, RoleZone, CrewRoom, Interactable, InteractionPrompt, VendingMachine, DashableProp, Can, Trash, HubTuning, input actions
    Engineering/  EngineeringDeck, TokenSocket, TokenCrate, TriggerSwitch, TokenFace, Propeller, MachineRoom
  Net/          NGO layer: ConnectionController (+UI), CrewSession (host authority, replicated state, scene flow), MissionLink (all mission data), CrewPlayer, CrewCan, CrewToken, CrewBattery, LandingBrake, BumpReferee, CanSupply, CrewHud, CrewCheats
  Pilot/        MissionView (cameras, seats), PilotRunner, FieldView, TerrainView, MissionHud, PilotInputReader
  Editor/       ContentBuilder + MissionContentBuilder (greybox/prefabs/scenes), MissionAssets, SequenceLab, BuildScript, PlayModeStartScene
  Prefabs/      PF_CrewPlayer, PF_CrewSession, PF_NetworkManager, PF_Can, PF_Trash, PF_Token, PF_Battery
  Scenes/       Boot, Hub_CrewRoom, Mission_Airship
  Settings/     HubTuning, MissionTuning, AbilityLibrary, NetworkPrefabs
  Tests/        EditMode (rules, input bindings), PlayMode (NGO host + 2 clients)
```

Architecture in one paragraph: the host runs the Core rules (`RoleSlots`, `HubFlow`, `ZoneTracker`, bump resolution) inside `CrewSession` and replicates the results with `NetworkVariable`s. Each player moves their own capsule (owner-authoritative `NetworkTransform`); dashes are requests the host validates; knockback and teleports are host → owner RPCs. NGO calls stay in `Kadenz.Net`; `Kadenz.Hub` knows nothing about networking.

In a mission the **pilot's machine runs the combat** and shares only what others need, all through `MissionLink`: the host owns and replicates the loadout; the pilot reports the distance flown, hull, energy, kills, every slot that fired and every hit. The ground is built on each machine from a shared seed. Enemies and shots are not sent. So flying and firing never wait for the network, but if the pilot leaves, the mission ends.

## Art swap conventions

- **Never edit generated content by hand and rebuild at the same time.** `Kadenz/Build/Everything` (`ContentBuilder.BuildAll`) regenerates materials, the three prefabs, the three scenes and the build list. It was used to create the greybox. Once art work starts, stop running it (or only run the parts you need) and edit scenes/prefabs normally.
- Logic and visuals are separate: every visual lives under a `Visual` child (player: `Visual/Wobble/SM_CrewBody`, name tag, trail, `DashReadyDot`; zones: `Visual/SM_ZoneFloor`, edges, label). Make **prefab variants** of `PF_CrewPlayer` and replace the children under `Visual`; keep the components on the root. Update the `PlayerVisuals` references if you rename children.
- Greybox meshes are named `SM_*` and sit under `Greybox` in `Hub_CrewRoom`; replace them freely (keep colliders on walls/props).
- Anchors: `Anchor_Zone_Engineer`, `Anchor_Zone_Pilot`, `Anchor_Interact_MapTable`, `Anchor_Interact_VendingMachine` (plus its `DispensePoint`), `Anchor_Respawn_Elevator`; spawn points `Spawn_01..04`.
- Stools live under `Props` as `Prop_Stool_*` (network object + rigidbody + `DashableProp` on the root, collider and `Visual` as children). The visible walls are low; invisible `Bound_*` colliders (3 m high plus a lid) keep players and props inside. The north bound has a gap onto the balcony on purpose.
- A carried can sits on `PF_CrewPlayer/Visual/Wobble/HoldPoint`. Interactables get their prompt from `Interactable._promptText`/`_promptPoint` (empty text = no prompt, e.g. the map table). The prompt object `Prompt_Target` lives under `CrewRoom`; what you carry and its buttons are in the HUD (bottom left, `CrewHud`).
- Cans (`PF_Can`) and trash (`PF_Trash`) are spawned at runtime on the `SmallProp` layer, which does not collide with `Player` (cans are below the step height; players would climb them). Swap the can look under `PF_Can/Visual`. Gameplay reads these, so keep the names and positions meaningful.
- The zone area is a `ZoneSize` square around the `Zone_*` object, not its mesh; move the `Zone_*` object to move the zone.
- No binary assets are committed yet (Git LFS is not set up). Set up LFS before the first FBX/PNG/audio commit.

## Tests and builds

With the Editor open (Unity CLI + `com.unity.pipeline`, see `.claude/CLAUDE.md`):

```
unity command test run --mode editor   --filter Kadenz.Tests.EditMode --filter-type assembly
unity command test run --mode playmode --filter Kadenz.Tests.PlayMode --filter-type assembly --async-tests true
unity command script eval 'return Kadenz.Editor.BuildScript.BuildAndReport(false);'   # release build → Builds/Windows
```

Or in the Editor: Window → General → Test Runner; menu `Kadenz/Build/...`.

With the Editor closed (replace `<UnityExe>`):

```
<UnityExe> -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml -logFile -
<UnityExe> -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults TestResults/playmode.xml -logFile -
<UnityExe> -batchmode -nographics -projectPath . -executeMethod Kadenz.Editor.BuildScript.BuildWindows -quit -logFile -
```

`Kadenz.Editor.BuildScript.BuildWindowsDevelopment` makes a development build (`Builds/WindowsDev`) that contains the Pipeline runtime server; Claude uses it to drive a second player in automated two-player tests. Release builds do not contain it.

`Packages/manifest.json` lists NGO under `testables` so its integration-test helpers compile; the Test Runner therefore also lists NGO's own tests. Filter by the `Kadenz.Tests.*` assemblies.

## Toolbox tiles

`toolbox/KadenzScripts.cs` adds a "Kadenz" scope to the owner's Toolbox (touch display / `http://127.0.0.1:47821`), compiled when saved: **Start dev session** (Unity + the Claude session "Kadenz Unity"), **Project folder**, **Multiplayer game** (2-4 connected players from the release build, port 7778), **Join the Editor** (one client to the Editor's host, port 7777), **EditMode tests**, **PlayMode tests** (both need the open, stopped Editor), **Git status**. The Play tiles use `Builds/Windows`; when that build is older than the code, a warning popup asks before anything starts (OK = start anyway, Cancel = do not start).

## Known issues / limits

- A client that **crashes** (no clean quit) is noticed by the host only after Unity Transport's timeout (~30 s). Clean quits and the Disconnect button are immediate.
- The combat exists only on the pilot's machine: engineers do not see enemies, and nobody can take over when the pilot leaves.
- On a narrow window (4:3) the recipe list covers the `S` crate and the edges of the pilot's field are cut off. 16:9 is fine.
- Bumping someone in the pilot zone straight towards the cockpit lift does not push them out: the lift stops the knockback. Bump from another side.
- Stools are simulated on the host. On a client, a dash stops at a stool for one network round trip before the stool flies.
- Debug UI and HUD are IMGUI placeholders; labels use legacy `TextMesh`.
- The template's `Assets/InputSystem_Actions.inputactions` is the Input System's project-wide default asset; the game does not use it.
