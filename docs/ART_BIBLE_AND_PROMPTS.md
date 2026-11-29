# Kadenz — Art Direction & Prompt Kit (v0.2)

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
| **Ceiling (cut away)** | Wooden ribs, hint of the canvas balloon envelope above, hanging gas lamps | Atmosphere |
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
> Game art style sheet for a Victorian steampunk airship, flat layout on a neutral cream background: a row of material swatches (polished brass, verdigris copper, riveted iron, mahogany wood, leather, cream canvas), a colour palette strip of 8 colours, and six sample props (teapot, brass gauge, wooden crate, pipe elbow, gas lamp, leather armchair) shown in the same style. [STYLE BLOCK]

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
- **Later scenes (not yet specified):** engineering bridges over clouds with the mirrored ground below; the pilot's top-down sky/terrain field; both need the same style sheet.
