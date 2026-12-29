# Kadenz — Art Direction & Prompt Kit (v0.3)

*For image-generation mockups first, 3D asset generation/modelling later. First target: the **crew room** (hub/lobby) and the **crew characters** (humans). Copy the blocks marked PROMPT as-is; swap the bracketed parts.*

---

## 1. The World in One Paragraph

A Victorian-era, steam-powered airship (zeppelin) drifting through the clouds at golden hour. Brass, copper, riveted iron and polished wood; gaslight, pipes, gauges and clockwork everywhere. The mood is a **playful party co-op**: warm, cozy, slightly cluttered and handmade, where danger is comic and the crew is always a little too busy bumping into each other. The crew room is the airship's lounge: a safe, friendly home base with a chart table, a heavy hatch down to engineering and a brass-cage lift up to the cockpit.

## 2. Style Pillars

1. **Stylised, not realistic.** Hand-painted low-poly look: chunky, toy-like proportions, slightly exaggerated shapes, soft bevels, visible painterly texture. Reference feel: Overcooked-style readability, not photorealism.
2. **Victorian steampunk materials.** Polished brass, copper with verdigris patina, riveted iron plates, mahogany/oak wood, leather, cream canvas, stained-glass accents, gas lamps and Edison bulbs.
3. **Built for a high camera.** Game view is roughly top-down 3/4 (about 55°). Rooms are **roofless cutaway dioramas**; the playable floor must read clearly; props are slightly oversized (15–25%) so they read from above.
4. **Palette discipline.** Warm base: mahogany brown, brass gold, cream, dusty teal/verdigris accents; sky in dusk peach and soft blue. **Keep the environment muted: saturated colours are reserved for gameplay tokens (type-coded) and interactive objects**, so they pop. Interactive things get a lighter brass rim or a subtle glow.
5. **Lighting.** Warm gaslight pools, golden-hour light through windows, soft shadows, gentle volumetric steam. Never dark or murky.
6. **Avoid:** grimdark/sooty, photorealism, cyberpunk neon, modern tech, horror, readable text/logos (leave signs blank).

### Ship silhouette

The ship hangs from **several big balloons that are usually larger than the gondola underneath**. Seen from above (the pilot's view), the balloons cover most of the gondola and **define the ship's silhouette**. Number, size, shape and arrangement of the balloons are therefore the main way to make a ship recognisable; balloon colour and pattern come second. Gondola parts such as fins or a bow may stick out at the edges to show the direction of flight.

"Larger than the gondola" means the **main hull** only. The **four gun gondolas hang outside the balloons**, two per side, joined by thin catwalks. They stay visible from above, belong to the silhouette and point forward. So the balloon cluster has to be long and narrow enough to leave the guns free: side-by-side rows, rings and very wide clusters no longer fit.

### Ship layout and design language (since 28.12.2026)

Built as a greybox in `Mission_Airship`; engineers see it from about 55°, pilots from straight above.

| Part | What it is | How it should read |
|---|---|---|
| **Main hull** | Ship-shaped deck, about 10 × 25 m, with a deckhouse (4.4 × 9 m, may become enterable) and a round stern deck | Home: warm wood, railings, lit windows, lived-in. Clearly the biggest thing |
| **Gun gondolas** (4) | One big cannon each, about 1.2 m thick and 6.5 m long. The front pair is level with the deck, the rear pair hangs 1.2 m lower, fires below it and has a net behind the chamber that stops thrown tokens | **Weapon, not engine:** barrel tapering to the front, hoops, muzzle ring, breech with a knob at the back. No propellers, fins, exhausts or spinning parts |
| **Catwalks and bridges** | Narrow iron grating, no railing, only a low toe board | Maintenance access, slightly scary. Never a balcony: no wood, no decoration |
| **Loading chamber** | Niche cut into the side of the gun, 6 to 8 sockets in a row | Tokens are the **ammunition**. The largest opening on the gun, visible from above |
| **Upgrades** | Longer niche: one more segment cut out of the gun. New slot: a broken gun gets repaired | Upgrade = repaired or opened, visible on the ship itself |
| **Propellers** (2) | An engine with a propeller on each side of the stern deck, with a row of up to 4 sockets on top of its inner side; turns faster with more tokens | **Propulsion, not a gun:** rounded cream or wooden engine, brass rings, big visible blades at the back, no barrel |
| **Stern deck** | Round, free in the middle, with a ring marking where cargo lands | A landing place |
| **Battery** | Glowing turquoise cell between brass caps, about knee-high; the pilot's crate has a balloon in the same colour | Valuable. Turquoise is reserved for cargo and the machine room door |
| **Charge** (planned, slice 3; replaces the turquoise battery) | Glowing liquid in glass with brass caps. **Yellow = pilot, blue = engineers;** small batteries, their crates and the landing ring are half and half. One big battery of each colour at the machine room, power stations on the ground glow yellow | Blue and yellow glow mean charge and nothing else. The `G` token and the pilot's energy bar turn turquoise, the pilot's shots cream |
| **Upgrade stands** (planned, slice 3) | Three stands with a preview and a lever at the machine room, blue glow when open | A choice of three. Rarity shows as one to four rivets and a richer frame, not as a colour |
| **Cockpit gauge** (planned, slice 3) | Glass pipe with glowing yellow liquid feeding a round brass gauge with four rings; three cards flip up beside it | Part of the cockpit, not a menu |
| **Out of order** | The gun is complete but scorched, with planks nailed over the niche | "Closed for repairs", comic rather than ruined |

Consequences:

- **Two material families:** wood and cream = where the crew lives; dark iron with brass hoops = guns and maintenance. The dark guns are also the calmest background for the coloured tokens (pillar 4), so keep saturated colours off them.
- **Propulsion must look different from the guns.** The two propellers sit at the stern of the main hull, never on or next to a gun.
- **Balloons are not visible to engineers:** they would hang between camera and crew. Only a few ropes at the bow go up out of the picture. The pilot's ship model and the deck are separate assets that must share silhouette, guns and colours.
- **Style hints that change:** a warship is not the goal. Guns stay chunky and toy-like, closer to a circus cannon than to artillery.

## 3. Crew Room Description

Playable floor about 12 × 8 m (generous for 2–4 players, room to run, dash and bump). The room is modular and can be widened later (lobby).

| Zone | Description | Gameplay role |
|---|---|---|
| **Open lounge floor** | Large patterned rug, polished wood boards, enough free space for dashing | Walking, dashing, bumping |
| **Chart table (centre/back)** | Big table with a map, pins, a brass compass | Future mission select |
| **Engineering hatch (left)** | Heavy riveted bulkhead door with pipes, pressure gauges, steam vents, glowing amber porthole; brass floor plate in front | **Engineer position** |
| **Cockpit lift (right)** | Ornate brass-cage elevator with a folding gate, glass lamp on top, brass floor plate in front | **Pilot position** |
| **Pipe-post stations (back wall)** | Pneumatic tube terminals with brass canisters | Future item transport |
| **Windows** | Large round windows with clouds, a spinning propeller blur, a far-off airship | Atmosphere, sells the setting |
| **Ceiling (cut away)** | Wooden ribs, hint of the big canvas balloons above, hanging gas lamps | Atmosphere |
| **Throwable props** | Teacups, books, hats, small crates, cushions, kettle, globe, wrench, plant pot, brass ice-box, suitcases | Chaos |
| **Bumpable furniture** | Stools, ottoman, tea trolley | Mild inconvenience |

Floor plates for the two positions must be clearly readable from above (distinct brass inlay or glow). Room mockups are generated **without characters**; characters are designed separately (4.8) and composited later.

## 4. PROMPTS

### 4.1 Master style block (append to every prompt)

> PROMPT — STYLE BLOCK
> Stylised hand-painted low-poly game art, Victorian steampunk airship aesthetic, chunky toy-like proportions with slightly exaggerated shapes, soft bevelled edges, visible painterly texture. Polished brass, copper with verdigris patina, riveted iron, warm mahogany and oak, cream canvas, leather, stained-glass accents. Warm cozy golden-hour lighting, gaslight glow, soft shadows, gentle steam. Muted warm palette of mahogany brown, brass gold, cream and dusty teal. Cheerful, playful party-game mood, clean readable silhouettes, strong contrast between objects and floor. Not photorealistic, not grimy, not cyberpunk.

### 4.2 Negative prompt (if the tool supports it)

> photorealistic, grimdark, dirty, soot, cyberpunk, neon, modern technology, text, logos, watermark, fisheye, extreme perspective, dark, murky, horror, cluttered floor

For environment prompts also add `people, characters`.

### 4.3 Style reference sheet (generate first, approve before anything else)

> PROMPT — STYLE SHEET
> Game art style sheet for a Victorian steampunk airship, flat layout on a neutral cream background: a row of material swatches (polished brass, verdigris copper, riveted iron, mahogany wood, leather, cream canvas), a colour palette strip of 8 colours, and six sample props (teapot, brass gauge, wooden crate, pipe elbow, gas lamp, leather armchair) shown in the same style. On every style sheet, add an image of an airship carried by a cluster of several big balloons, together clearly larger than the ship-shaped hull hanging underneath, with two big toy-like cannons on thin catwalks on each side, seen from a high three-quarter angle, plus a small straight top-down view of the same ship where the balloons and the four forward-pointing cannons define the silhouette, a glimpse into an interior room (with chairs, tea etc.) and a glimpse into a machine room (with pipes, gauges, valves etc.), all in the same style. [STYLE BLOCK]

#### Look exploration (use while the look is still open)

Low-poly rendering stays fixed. What varies is **colour scheme, condition, materials and composition**. The STYLE BLOCK already fixes most of these, so leave it out here and replace `[LOOK]` with one of the looks below. One look per image, a fresh chat/session each time, no reference images. Once a look wins, rewrite the STYLE BLOCK (4.1) to match it.

> PROMPT — STYLE SHEET (EXPLORATION)
> Game art style sheet for a playful co-op party game set on a Victorian steampunk airship. Stylised hand-painted low-poly 3D, chunky toy-like proportions, clean readable silhouettes. [LOOK] Apply these colours, materials and this condition strictly to everything on the sheet, and do not fall back to generic brown-and-brass steampunk. The sheet shows: an airship carried by a cluster of several big balloons, together clearly larger than the ship-shaped hull hanging underneath, with two big toy-like cannons on thin catwalks on each side, seen from a high three-quarter angle, plus a small straight top-down view of the same ship where the balloons and the four forward-pointing cannons define the silhouette; a glimpse into an interior room (with chairs, tea etc.), a glimpse into a machine room (with pipes, gauges, valves etc.), a row of swatches of the main materials, a colour palette strip of 8 colours, and six sample props (teapot, gauge, crate, pipe elbow, lamp, armchair). No text, no characters.

**Complete looks** (written before the gun gondolas; for looks 1, 4 and 8 the slim hull fits directly, for 2, 3, 5, 6 and 7 the balloon cluster must become narrower, so the guns stay visible)

1. **Grand liner:** `Colours: ivory, deep navy and gold. Condition: brand new, spotless and mirror-polished. Materials: white enamel panels, polished brass, dark lacquered wood, navy velvet. Composition: three long sleek balloons side by side over a slim gondola, symmetrical rooms, few large elements, lots of free space. Light: bright clear morning.`
2. **Patched-up tramp ship:** `Colours: faded brick red, mustard, oatmeal and rust. Condition: heavily used and lovingly repaired, with dents, mismatched patches and chipped paint. Materials: painted tin sheet, rough pine planks, patched sailcloth, rope. Composition: five mismatched balloons of different sizes in a lopsided cluster over a stubby gondola with bolted-on extensions, crowded asymmetrical rooms. Light: hazy late afternoon.`
3. **Flying greenhouse:** `Colours: sage green, cream, terracotta and pale copper. Condition: well kept but aged, with green patina and climbing plants. Materials: white-painted cast iron, glass panes, verdigris copper, wicker, terracotta tiles. Composition: four round balloons like petals around a central glass dome, airy gondola, tall rooms, curved lines, plants framing the view. Light: soft diffuse daylight.`
4. **Night express:** `Colours: midnight blue, plum, and warm amber accents. Condition: elegant, slightly worn at the edges. Materials: blackened iron, dark walnut, plum velvet, stained glass, copper. Composition: a row of narrow balloons one behind the other like train carriages, slim dark gondola with rows of glowing windows, narrow cosy rooms with pools of light. Light: moonlit dusk outside, amber lamps inside, still clearly readable.`
5. **Seaside pleasure ship:** `Colours: mint, coral, butter yellow and white. Condition: freshly painted, cheerful, light scuffs. Materials: painted wood slats, striped canvas, white enamel, nickel, ceramic tiles. Composition: one big plump balloon ringed by six small striped ones, gondola with awnings and railings, open rooms with simple rounded shapes. Light: sunny midday.`
6. **Flying workshop:** `Colours: slate grey, petrol blue, raw copper and signal orange accents. Condition: hard-working, oiled and scratched, but tidy. Materials: riveted steel, raw copper, rubber, thick glass, worn leather. Composition: four blocky riveted balloons in a square with exposed engines between them, blocky gondola with heavy machinery and external pipes, dense rooms where the machinery dominates. Light: cool daylight with orange furnace glow.`
7. **Grandmother's parlour:** `Colours: burgundy, forest green, antique rose and honey oak. Condition: old, soft and worn-in, polished by use. Materials: patterned wallpaper, honey oak, tufted fabric, lace, porcelain, aged brass. Composition: two large quilted balloons side by side with a small one in front, house-like gondola with bay windows, rooms layered with rugs, frames and shelves. Light: warm fireside glow.`
8. **Light expedition ship:** `Colours: sand, bleached white, sky blue and a little red. Condition: sun-bleached and weathered, but cared for. Materials: raw canvas, bamboo, pale birch, rope, aluminium. Composition: three slender balloons in an arrow formation, skeletal lightweight gondola with visible frame, sparse rooms with folding furniture and hanging gear. Light: high-altitude sun, crisp shadows.`

**Changing one thing at a time**

When a look is close, keep its text and swap only one line:

| Axis | Options |
|---|---|
| Colours | light and creamy / dark and jewel-toned / pastel / cool greys with one warm accent / earthy and faded |
| Condition | factory-new / well kept / worn-in / patched and repaired / weathered and overgrown |
| Main metal | polished brass / verdigris copper / blackened iron / painted steel / nickel / white enamel |
| Main wood and fabric | dark walnut + velvet / honey oak + tufted fabric / painted slats + striped canvas / birch + raw canvas / pine + patched sailcloth |
| Composition | sparse and symmetrical / dense and asymmetrical / tall and airy / low and cosy / machinery-dominated |

Bold colours are fine while exploring. Before locking a look, check that gameplay tokens still stand out from it (pillar 4).

#### Ship silhouette sheet (independent of the look)

> PROMPT — SHIP SILHOUETTES
> Game concept art sheet with eight different Victorian steampunk airships, each seen straight from above (top-down orthographic view), arranged in a grid on a plain light background, bow pointing up. Each ship has a long ship-shaped hull that is mostly covered by several big balloons. Outside the balloons, two chunky toy-like cannons hang on each side, connected to the hull by thin catwalks, all four pointing forward and clearly visible; the rear pair sits slightly closer to the hull. Balloons and cannons together define the silhouette. Every ship has a clearly different number, size, shape and arrangement of balloons, always long and narrow enough to leave the cannons free: one long balloon, two in a row, three in a row, a big one with small ones, arrow, staggered pairs, segmented, lopsided. Stylised low-poly, chunky toy-like shapes, simple flat colours, a small solid black silhouette next to each ship. No text, no characters.

### 4.4 Crew room mockup

> PROMPT — ROOM
> Isometric three-quarter top-down view (about 55 degrees), roofless cutaway diorama of the crew lounge inside a Victorian steampunk airship gondola, game environment concept art. Open central floor with a patterned rug for running around; in the back a large chart table with a map and pins; on the left wall a heavy riveted bulkhead hatch with pipes, pressure gauges and a glowing amber porthole, with a brass floor plate in front of it; on the right a brass-cage elevator with an ornate folding gate leading up to the cockpit, with a brass floor plate in front of it; brass pneumatic-tube stations with canisters on the back wall; large round windows showing clouds at golden hour and a distant airship; scattered throwable clutter such as teacups, books, hats, small crates, cushions, a kettle, a globe and a wrench; a few light furniture pieces (stools, tea trolley, ottoman) placed so the centre stays open. Wide shot, whole room visible, no characters, no readable text. [STYLE BLOCK]

Generate 4–6 variants, pick one, then lock the layout.

### 4.5 Landmark concepts (one prompt each)

> PROMPT — LANDMARK TEMPLATE
> Single [OBJECT], centred, isolated on a neutral light-grey background, three-quarter view from slightly above, game asset concept art, clean readable silhouette, no characters, no text. [STYLE BLOCK]

Replace `[OBJECT]` with:
- `engineering bulkhead hatch with pipes, gauges, steam vents, amber porthole and a brass floor plate`
- `brass-cage elevator with folding gate and glass lamp, with a brass floor plate`
- `large wooden chart table with a map, pins and a brass compass`
- `pneumatic tube station with brass canisters and a glass pressure dial`
- `round porthole window showing clouds at golden hour`

### 4.6 Prop template

> PROMPT — PROP
> [PROP], single object, centred, neutral light-grey background, three-quarter view, slightly oversized and chunky, simple shapes, clear silhouette from above. [STYLE BLOCK]

Starter props: teacup and saucer, stack of books, top hat, wooden crate, leather cushion, copper kettle, brass globe, big wrench, plant pot, brass ice-box, suitcase, stool, tea trolley.

### 4.7 Orthographic sheet (before 3D generation)

> PROMPT — TURNAROUND
> Orthographic model sheet of [OBJECT]: front, side, back and top view, same scale, aligned in a row on a neutral grey background, no perspective, even lighting, no shadows on the background. [STYLE BLOCK]

### 4.8 Crew characters (humans)

**Design goals**
- Readable from a high camera (about 55°): big head and hands, short chunky body (roughly 3 heads tall), strong silhouette via hats and tools.
- One **shared base body**, so animation and rigging are done once. Variation comes from **swappable outfits and hats**.
- **Role cues without locking roles to people** (players swap roles each launch): the cockpit and engineering positions give the cue, so costumes are a free choice, with optional gear hints (flying cap/goggles vs. tool belt/apron).
- **Player identity colour** only as a small accent (scarf or hat band) in a clearly distinct set of 4 hues. Keep these separate from the token colours (decide the token palette before locking player colours).
- Diverse cast: different skin tones, body shapes within the chunky base, ages, hair, facial hair. Friendly, slightly goofy faces; no realistic anatomy.

> PROMPT — CHARACTER BASE
> Character concept art of a friendly Victorian airship crew member, stylised hand-painted low-poly game character, chunky toy-like proportions (about three heads tall), oversized head, hands and boots, simple expressive face, rolled-up sleeves, leather waistcoat, brass buckles, goggles pushed up on the forehead. Full body, neutral relaxed A-pose, facing the camera, neutral light-grey background, clear silhouette. [STYLE BLOCK]

> PROMPT — CHARACTER TURNAROUND
> Orthographic character model sheet of [APPROVED CHARACTER]: front, side and back view in a relaxed A-pose, same scale, aligned in a row, neutral grey background, no perspective, even lighting. [STYLE BLOCK]

> PROMPT — OUTFIT / HAT VARIANT
> The same character base wearing [OUTFIT], keeping the same proportions and style. Variants: pilot's leather flying cap with brass goggles and a long scarf; engineer's heavy apron with a tool belt and welding goggles; captain's top hat and brocade coat; cook's apron and chef's hat; tea-lady's bonnet and frilly apron; mechanic's cap with an oil can on the belt.

> PROMPT — ACTION POSES (reference for animation)
> Pose sheet of the same character: idle, running, dashing forward with a lean, being bumped and stumbling backwards, picking up a crate, carrying a crate above the head, throwing. Same style, neutral background, readable silhouettes. [STYLE BLOCK]

**Animation list for slice 0:** idle, walk/run, dash, bump (stagger and recover), later pick-up, carry, throw. Humanoid rig (Unity Humanoid avatar) so animations can be retargeted.

### 4.9 Airship exterior: engineering deck and guns

Use a screenshot of the greybox as image input (composition reference) if the tool supports it, and the approved style sheet for the look. While the look is open, replace `[STYLE BLOCK]` with a look from 4.3.

> PROMPT — ENGINEERING DECK
> High three-quarter top-down view (about 55 degrees) of the open deck of a Victorian steampunk airship in flight, game environment concept art, bow pointing up. In the middle a large ship-shaped wooden deck with a pointed bow, brass railings, a long deckhouse with a chimney, a glowing skylight and a door, supply crates along both sides of the house, and a round deck at the stern with a turquoise landing ring in the middle. Where the round deck meets the hull, one rounded cream-coloured engine with a large brass propeller is mounted on each side, with a short row of square sockets along its inner side. On each side, separated from the hull by an open gap, two chunky oversized toy-like cannons hang in the air, much smaller than the hull, all pointing forward to the bow. Each cannon is reached only by a narrow iron maintenance catwalk without railing; the rear cannons hang lower than the front ones. In the side of each cannon a long rectangular loading chamber is cut open, with a row of six empty sockets facing the catwalk. One rear cannon is out of order: scorched, with wooden planks nailed over its chamber. No balloons visible, only a few ropes going up out of the picture. Far below, soft fields and small trees. No characters, no readable text. [STYLE BLOCK]

> PROMPT — GUN GONDOLA (CONCEPT SHEET)
> Game concept art sheet with six different designs for one oversized toy-like steampunk cannon that hangs on the side of an airship, each in the same high three-quarter view on a neutral light background. Every design is clearly a weapon and not an engine: a thick rounded body, a barrel tapering to a wide muzzle ring, metal hoops, a round breech with a knob at the back. In the long side of the body a rectangular loading chamber is cut open, with a row of six square sockets for coloured blocks used as ammunition. A narrow iron grating catwalk without railing runs along the open side. The designs differ in proportions, hoops, breech and mounting. Funny and charming, more circus cannon than artillery. No propellers, no fins, no exhaust pipes, no text, no characters. [STYLE BLOCK]

> PROMPT — GUN STATES
> Game concept art sheet showing the same oversized toy-like steampunk cannon four times, same size, same high three-quarter view, neutral light background: first out of order, scorched, with wooden planks nailed over the loading chamber; second repaired, with an open loading chamber of six sockets; third upgraded, with the opening cut two segments longer to eight sockets, all filled with coloured blocks; fourth firing, with a bright puffy muzzle flash and a ring of steam. The cannon itself stays identical, only these details change. No text, no characters. [STYLE BLOCK]

> PROMPT — PILOT'S SHIP
> Straight top-down orthographic view of one Victorian steampunk airship, bow pointing up, small game sprite-like model on a plain background: a long narrow cluster of big balloons covering most of a wooden ship-shaped hull, the pointed bow and the round stern deck with a propeller on each side sticking out; outside the balloons two chunky cannons on thin catwalks on each side, all pointing forward. Must stay readable at thumbnail size. Also show it as a solid black silhouette. No text, no characters. [STYLE BLOCK]

> PROMPT — BATTERIES AND CHARGE (planned, slice 3)
> Game concept art prop sheet, plain neutral background, same high three-quarter view for all objects: a knee-high battery of thick glass with brass caps and a carrying handle, filled with glowing liquid, one half blue and the other half yellow, clearly separated; a man-high battery filled with glowing blue liquid; the same one with glowing yellow liquid; both with four brass rings marking the fill levels, shown empty, half full and full; a small countryside power station seen from above with a glowing yellow glass tank. Chunky, toy-like, readable at thumbnail size. No text, no characters. [STYLE BLOCK]

> PROMPT — COCKPIT GAUGE (planned, slice 3)
> Game user interface concept art, flat front view on a dark neutral background: a Victorian steampunk cockpit instrument for the corner of the screen. A transparent glass pipe with glowing yellow liquid comes in from the edge and feeds a round brass gauge with four rings. Beside it three brass-framed cards on small hinges, each with one large simple symbol and an empty name plate. The frames get richer from left to right, with one, two and three rivets. Compact, high contrast, readable at small size. No text. [STYLE BLOCK]

**Extra negative prompt for the guns:** `propeller, jet engine, turbine, exhaust, rocket, realistic artillery, tank, balcony, railing on the catwalk`

**Check every result:** (1) At thumbnail size, does the gondola read as a gun within a second? (2) Is the hull clearly larger than a gun? (3) Do the token colours stand out in the chamber? (4) Is the opening visible from 55°?

## 5. 3D Asset Guidelines

| Topic | Guideline |
|---|---|
| Approach | Modular kit: floor tiles, wall segments, window frames, pipes, beams, then hero pieces and props. Reuse parts so the room can be widened. |
| Scale / axes | 1 Unity unit = 1 m (characters about 1.2–1.4 m tall because of the chunky proportions, keep doorways and zones sized to that); Y-up; pivot at the base centre for props and characters, at the corner for wall/floor kit pieces |
| Triangle budget (starting values) | Small props 300–1,500; furniture 1,000–3,000; hero pieces (hatch, lift, chart table) 5,000–10,000; kit pieces 200–2,000; characters 3,000–6,000 (shared base mesh, outfits as separate meshes) |
| Textures | Hand-painted/stylised: one shared 2048 palette/trim atlas for the kit, 1024 per hero piece, 1024 for characters. Base colour plus optional baked AO; no heavy PBR detail |
| Characters | Humanoid rig, A-pose, clean topology around shoulders/elbows/knees, hats and outfits as swappable meshes, a small set of colour-swap materials for the player accent |
| Formats | FBX or glTF, one file per asset, consistent naming (`SM_Prop_Teacup`, `SM_Kit_Wall_A`, `SK_Crew_Base`, `PF_` for prefabs) |
| Collision | Simple primitive colliders, not mesh colliders; throwables get small convex colliders |
| Guns | Built from slices along the barrel axis: one 0.5 m slice per socket in two versions (closed / cut out), plus fixed barrel, breech and hoops, so the chamber can grow by swapping slices. Damage (planks, scorch) and muzzle flash are separate objects |
| Interaction anchors | Empty child objects named `Anchor_Zone_*`, `Anchor_Interact_*`, `Anchor_Pickup`, etc. |
| Camera check | Every asset must read at the real game camera (about 55° down, game distance), not just in the generator's preview |
| Greybox first | Slice 0 uses primitive/ProBuilder shapes and capsule players with final footprints; art replaces them via prefab variants later, so gameplay never waits for art |

## 6. Workflow & Approval Gates

1. Style sheet (4.3) → **you approve** palette/material look.
2. Room variants (4.4) → **you pick** one layout.
3. Character base (4.8) → **you approve** the look, then outfit/hat variants.
4. Landmark and prop concepts (4.5, 4.6) → approve.
5. Orthographic sheets (4.7, 4.8) → used as 3D input.
6. 3D generation or modelling → import checklist (budget, scale, pivot, rig, colliders, camera check) → approve.
7. Swap into the greybox scene.

Always feed the approved style sheet or room image back in as a reference image for later generations to keep the look consistent.

## 7. Notes & Open Art Questions

- **Crew:** humans (decided). Open: art style of faces (simple dots-and-nose vs. more detailed), how many outfit variants for the first release, whether the crew has a recurring named cast.
- **Player colour accents:** four hues, to be chosen after the token palette so they never clash.
- **Ship identity:** name, emblem, colour scheme for the crew.
- **Cartoon-outline vs painterly:** current direction is painterly low-poly; confirm after the style sheet.
- **AI-generated content:** check each tool's licence terms for commercial use, and Steam's current disclosure rules for AI-generated assets before release.
- **Engineering deck:** layout and prompts in section 2 and 4.9. Open: which look the ship gets, and whether the deckhouse can be entered.
- **Later scenes (not yet specified):** the pilot's top-down sky/terrain field; needs the same style sheet.
