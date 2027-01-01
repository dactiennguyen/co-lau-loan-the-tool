---
name: mob-art
description: Draw new mobs (quái) for the Unity remake in the style of the original game's low-level mobs, or study existing mob sprites. Use when the user asks to "vẽ quái", add mobs to a new map (M16 Thiên Môn, M17 Mẫu Sơn, later maps), draw the attack / walk / hurt poses of a mob, read mob sprite sheets / .fx files, check a mob's colours, shadow or animation, or says a drawn mob "nhìn AI" / "lệch style" / "màu chưa chuẩn" / "ko cách điệu". Covers the sheet format (battle sheet + walk sheet, actions, ticks), how the old characters are drawn (exaggerated shape, lidded eyes, hue-shifting shading, shaped highlights, coloured tapering line) with a measuring tool, the tested Codex pipeline (standing pose, then one grid per sheet), post-processing, packing + .fx writing, and the full check list (colour numbers, positions, GIFs, Unity mirror).
---

# Mob art in the original game's style

> **Style: the original game's low-level mobs, not the general [art-style](../art-style/SKILL.md) sentence** (owner, 31/12: "các nhân
> vật cũ" are the ones that look good and hand-drawn; the M34 set looked "ko cách điệu như game cũ"). Read "How the old characters are
> drawn" below before any brief, and look at [ref_goc_cap_thap.png](../../../design/mob-art/prompts/ref_goc_cap_thap.png) and the close-ups
> [ref_goc_can_canh.png](../../../design/mob-art/prompts/ref_goc_can_canh.png).

Read [docs/remake/mob-art.md](../../../docs/remake/mob-art.md) first: format (§1), style numbers (§2), pipeline (§3), checks
(§3.1). Worked sets: M17 Mẫu Sơn `102000–102060` (`ai/m17.py`), M16 Thiên Môn `102070–102130` (`ai/m16.py`) (one folder per mob under `design/mob-art/ai/`).
Python: `/usr/bin/python3` (Pillow, no numpy). Codex: `codex exec --skip-git-repo-check -s workspace-write -C <dir> -i in.png - < prompt.txt`.

## How the old characters are drawn (studied at 9×, 20 mobs of level 1–53, 31/12)

**Colour: it is how each area is painted, not how many colours a character has** (owner corrected this: "ko phải nhiều màu"). Heo Mọi is
nearly all red and still looks rich.

| What the artist does | Seen in | Our mistake (M34) |
|---|---|---|
| **The hue moves with the light.** Shadow = darker, richer and turned towards its warm or deep neighbour; light = lighter and turned the other way | Gà Điên: lemon → golden orange → brown-orange line. Comb: red-orange with drop-shaped YELLOW lights. Hổ: peach → orange → brick. Cá Sấu: yellow-green → forest green. Skin: peach → brick orange at the eyelids, nose, jaw | shadow = the same colour made darker (`#DF6443` → `#A12F2B` as one flat patch), so areas look like stickers |
| **Four steps in every area**: base, smooth shadow, lighter side, 1–2 crisp highlights | every mob | base + one shadow patch |
| **Highlight shape follows the material**: slanted tapered strokes on hair, thin strip on the upper-left edge of cloth, drops on a comb, round spot on a ball-like body | Võ Quan, Hào Trưởng, Sơn Tặc, Gà Điên, Cóc Xanh | none, or the same white dot on every part (= "nhìn AI") |
| **Every wrinkle, cheek, brow is its own rounded form**: light on top, dark below | Cá Sấu's snout, Hổ's face | lines drawn on a flat fill |
| **Big dark masses next to a light mass.** About a third of the body is clearly dark and a tenth very dark, as large connected shapes: far limbs, underside, back of the hair, lower tail, under the armour. In greyscale the figure reads at once as light / middle / dark | belly against back of Cóc Xanh, light face against dark limbs of Hỏa Hầu, Sói Đỏ | 13 % dark, 4 % very dark: a thin darker rim, the whole figure one even grey (owner, 31/12: "tô màu mảng tối mảng đậm") |
| **Strong pure colour somewhere**, shadows richer than lights | cyan eye on the maroon wolf, teal eyes under black brows | ochre, slate and grey-brown everywhere; `SOFT_S` pulls a body to S 0.48 unless `soft_s` or `keep_sat` is set |

**Line.** Each area has its own line colour (yellow body: brown-orange, mauve mane: violet, tusk: slate); pure black only for lids, brows and
mouth. Strokes swell and taper; inner lines are short and stay open (ear and leg of Heo Mọi). Build with `soft_ink` + `flat`, never
`clean` / `sharpen` (doc §3 "Nét như người vẽ").

**Body marks (hoa văn cách điệu, owner 31/12: "con lợn nó có những cách điệu ở lưng").** No big calm part of the body stays empty. Heo Mọi: a yin-yang
emblem on the flank plus small spirals on haunch and leg. Rắn: a wedge on the forehead, patches on the coils. Sói Đỏ: slanted slashes on the back. Cá
Sấu: drops along the tail. Hổ Tướng, Ngưu Ma: curls and frets on the armour. Humans: war-paint strokes on the cheeks, a curl on the blade. Rules:
- one MAIN mark (about a quarter of the part it sits on) on the largest calm area: flank, shoulder, side of the head, chest plate, near wing;
  then 1–2 smaller ECHOES of the same kind on a leg, the tail, the forehead or the cheek. Nothing on the face features or the outline;
- tone on tone: one step darker or lighter than the area, one flat colour, no outline, no gloss, no glow; it follows the roundness and gets darker in
  the shadow. A strong second hue only for patches like the snake's;
- one brush stroke that swells and tapers, not geometric, readable at 100 px. Theme it to the map (M34: sea-wave and cloud spirals, shark stripes,
  thunder curl);
- the same mark sits in the same place in every pose of the battle and walk grids.
- **a different kind of mark for every monster (owner 31/12, after approving M33: "lần sau vẽ kiểu khác").** M34 and M33 put a spiral or curl on
  nearly every mob; do not repeat that. Before writing the prompts, list the whole set in a table (mob, main mark, echo) and check: no two mobs of a
  map share a kind, at most ONE spiral per map, and nothing already used on the previous map. Take the mark from what the animal or its story is:
  stripes (tiger, bee, fish), diamond or chevron rows (snake), rosettes or ring spots (leopard, frog), a saddle patch or mask (badger, boar), scale or
  plate rows with one lit edge, cracks and lichen patches (stone), feather bars or an eye spot (bird, moth), bark lines and leaf veins (plant), flame
  tongues, lightning zigzag, ripple lines, frost branches, a paw or bone print, bronze-drum birds or sun rays (guards, bosses), woven bands and patches
  (cloth), war paint (humans).
Prompt block: [hoa_van_goc.txt](../../../design/mob-art/prompts/hoa_van_goc.txt) (`{n}`, `{marks}`), picture reference
[ref_goc_hoa_van.png](../../../design/mob-art/prompts/ref_goc_hoa_van.png).

**Shape.** One part is far too big and the rest is small: chest of Gà Điên, snout of Sói Xám, belly of Cóc Xanh, claws of Cua Càng, weapon of
Sơn Tặc. Curves meet sharp corners, the two halves differ, animals crouch or hunch. **Eyes are wedges cut flat by a heavy slanted lid**, iris
half hidden, one small dot: mean or bored, not cute. Not "chibi", not "big round eyes" for a NEW
mob. Once the owner has accepted a design, keep its shape, face and eyes and change only the painting: the redrawn, more exaggerated M34 pilots were
turned down ("ko như cũ ok rồi"), the repainted ones were approved.

**Measure it**: `colour_check.py <sheet…>` compares a standing pose with the 20 old mobs (old p25–p75 → M34 as built 31/12):
flat share 0.14–0.36 → 0.62–0.94; accent S 0.69–0.98 → 0.66–1.00; light-to-dark range 0.22–0.40 → 0.18–0.47; how much richer the shadow
is 0.08–0.28 → 0.01–0.39. The flat share is the number that gives a drawing away: above 0.45, repaint. The numbers find problems; the 9× look
next to an old mob decides.

**Prompt**: [stand_goc.txt](../../../design/mob-art/prompts/stand_goc.txt) (fill `{name}`, `{exaggerate}`, `{palette}`; give each palette colour as
light / base / shadow with the hue shift, e.g. "yellow #F5EE6A / #F0D84A / #D9942A"), with `ref_goc_cap_thap.png` as ref.png and
`ref_goc_can_canh.png` as ref_near.png. Set `raw_tone` in SPECS: the build then keeps the colours
Codex painted (no `SOFT_S`, no `fit_sheet`, no `lift_darks`; only a small match between the grids). Without it half of the paint job is lost in the build.

**Repainting a mob whose drawing is already approved** (M34, 31/12, the way the owner approved): keep the drawing, change the paint.
**First decide how much may change.** A mob with little on it (fox, wolf) takes the full repaint below, new marks included. A mob that is already rich in detail
(armour, engraved gold, crystal facets, patterned cloth) only gets a light retouch: the owner turned down M30 repaints that had lost their ornaments ("nhìn đơn giản
thế", "chỉ sửa lại cho chuẩn đúng skill thôi vì nó nhiều chi tiết mà"). Use [giu_chi_tiet.txt](../../../design/mob-art/prompts/giu_chi_tiet.txt) on the old
`stand_out.png` for it: `{keep}` lists every ornament by name, `{dark}`, `{light}`, `{palette}` as below. It adds the shadow masses with their hue shift, removes star
sparkles, gloss dots and violet, and changes nothing else. Show old and new side by side before drawing the grids.
1. `to_mau_goc.txt` on `stand_out.png` (`{name}`, `{dark}` = which parts are dark masses, `{light}`, `{palette}` = light / middle / deep per area with the
   hue shift), with the `hoa_van_goc.txt` block added; or `them_dau_goc.txt` to add only the marks.
   **Default since M33 (31/12, owner: "đừng đậm quá"): `to_mau_goc_nhe.txt`**, same fields: about a fifth of the body in clear shadow, almost nothing very
   dark. Give the shadow colours of `{palette}` a V of about 0.6–0.75; the first M33 run with V 0.3–0.5 was stopped as too dark.
2. Grids: paste the new standing pose over cell 1 of the old `codex_battle.png` / `codex_walk.png` and let Codex repaint the other cells like it
   (`luoi_goc.txt`: dark masses, palette, marks, list of mistakes to fix). Two Codex runs at a time; four gave 429.
3. Look at every result next to its input. Adding marks tends to wash out the dark masses again (otter tail, octopus head): name those masses with their hex
   in the prompt ("not to be lightened, softened or shrunk"). No round spots on a face, they read as pimples.
4. `match_stand.py <grid> <lay.json> <stand> <out>` on every grid: Codex shifts the colours a little on each run; this pulls the whole grid to the approved
   stand and pastes the stand back into cell 1. SPECS: `raw_tone=True` (keep the painted colours), `shadow_out=True` (`shadow_key.py` measures and removes
   the drawn shadow, so dark tails, trousers and feet are not mistaken for it). New mobs: `shadow_out='rim'`, which also keeps the dark outline of feet and tails lying on the
   shadow (without it a slit of ground shows between foot and shadow); a number such as 1.0 for thin outlines. `own_shadow='fit'` when the base's shadow is
   split, off-centre or thicker than the drawn one.
5. A figure in the grid smaller than its size in the game comes out blurred (big mobs, strips of several figures): split the grid into 2×2 sheets
   (cell 1 = stand, 3 poses), draw them large, paste them back into the grid.
6. After `build`, look at every frame ×2 on grass green: leftovers of the shadow, pink pockets under the arms, a blade cut off where it crosses the shadow
   (`shadow_span.json`; four numbers `[cx, cy, rx, ry]` give the ellipse itself, a fifth the x where the shadow colour is read when a blade or foot covers the left end), a shadow thicker than the drawn one, marks whose colour differs from the stand, heads that change size between steps (`walk_scale`), heads cut flat by the top of the frame.

Pilot one mob, show the owner, then do the rest.

`stand_tay.txt`, `stand_matte.txt` and the "MATTE … flat tones" STYLE of `ai/m31.py`–`m33.py` give the flat look; do not use them for new mobs.

- Learned on M16 (01/01): (a) pink or raspberry bodies (rabbit, peach) get eaten by the magenta key and by `hong.py`: first pull the grid's pinks to the red side
   (`ngoc_tho/chinh_mau.py`, `dao_tien/chinh_mau.py`), then build. `match_stand.py` skips pink pixels, so on an all-pink mob its colour fit is wrong: paste without it.
   (b) Codex copies mistakes of the old grid (a tail tip sticking out behind its flame): name the cell and the mistake in the prompt. (c) A cell that is a strip of several
   figures needs one ellipse per figure in `shadow_span.json`. (d) A walk grid that comes back paler than cell 1: redo it with the exact hex colours of cell 1.
   (e) After the per-mob fixes always run `hong.py <map>` then `vun.py <map>`; delete an old `shadow_ells.json` first.

## Tools (`design/mob-art/`)

| Tool | Use |
|---|---|
| `mob_job.py stand\|standcut\|grids\|build <bundle> <key> [n] [dir]` | whole pipeline for one mob from `ai/<bundle>.py` SPECS (n, base, name, desc, trail) |
| `mob_sheets.py` | read originals: `contact`, `strip <sheet>`, `stats`, `groups`, `fx <sheet>` |
| `mob_build.py` | `grid`, `cut` (key, `strip_shadow`, `fill_holes`, calm greens, resize, tone, `smooth_flat`, `outline_lit`, `despeck`, `ground_lines` (per-mob `ground_up`/`ground_thick`), base shadow, feet on ground), `breathe`, `lift_darks`, `fit_sheet` (one S/V/edge/dark correction per sheet when frames sit just outside the originals' range), `pack`, `write_fx` (`roundtrip` = byte-exact on all 172 originals), `report` |
| `match_stand.py`, `shadow_key.py` | colours of a grid → the approved stand; drawn shadow measured and removed (called by `mob_job.py` with `shadow_out`) |
| `colour_check.py [sheets]` | how a standing pose is painted next to the 20 low-level originals: flat share, dark mass, very dark mass, accent, light-to-dark range, shadow richness, light / mid / dark swatches |
| `feet_gap.py <dir> <n> <base>` | feet → shadow-bottom gap per step, stand + walk, new vs base ("bay" check) |
| `preview.py <dir> <n> <base> <out>` | `board_battle.png`, `board_walk.png`, `feet.png` (bottom of every frame ×2), GIFs on the tick tables |
| `mirror_check.sh <dir with 100000 files> <out>` | temporarily replaces Gà Điên in the Unity mirror, shoots battle + M1 map, restores the original |
| `mirror_set.py <out> [keys]` | the whole set in game in one go (~20 s a mob, default every mob in `wire.py`), plus Gà Điên for reference; boards `so_dung_*.png` (stand, hurt) and `so_lao_*.png` (attack steps next to the player) |

## Steps

1. **Add the mob to the bundle file** (`ai/<map>.py`): sheet number from `102000` up, a base mob of the same body type with
   5 actions (8-action bases not supported), English `desc`, `trail` colours.
2. **Standing pose**: `mob_job.py stand` → run Codex on `stand_in.png` with `stand_prompt.txt` → save `stand_out.png` →
   `standcut` (writes `stand.png`, `tone.json`). Show the user and get OK before the other poses.
3. **One grid per sheet**: `grids` (cell 0 = approved stand, other cells = base in each needed pose; pad per base from
   `pad_for`, never cut). Run Codex 2× per grid, keep the better as `codex_battle.png` / `codex_walk.png`; delete run dirs.
4. **Build**: `build <bundle> <key>` → `out/` + colour report. Then `preview.py ai/<key>/out <n> <base> ai/<key>/check`.
5. **Check everything below**, fix the pipeline or the prompt, rebuild. Only then show the user.
6. Wire into the game only when the user says so: add the mob to `WIRE` in `wire.py` (level, element, kind, count), run
   `/usr/bin/python3 design/mob-art/wire.py --write` (mob lanes in the map .bin, art + .meta into games/, `[[mob]]` +
   `[[spawn]]` block in `game-server/data/world.toml`, then `npm run export:entities` and a check that
   `MapEntityArt.asset` has sheets n and n+8 of every mob: battle (`FighterView`) and map look mob art up there, a missing
   sheet = invisible mob; 06/12 the export was forgotten and `mirror_set.py` could not show it, since it borrows Gà Điên's
   100000). Then `cargo test -p game-core` and the map in the mirror (doc §5).
7. **Commit only when the user says so**, and only our part (doc §5 "Commit"): `design/mob-art/` (`check/` and `run_*/`
   are git-ignored), skill, doc, 102xxx sheets + .meta, `M16.bin`/`M17.bin`, the `id: 102…` lines of
   `MapEntityArt.asset`, and only the `wire.py` hunks of `world.toml` (`git diff -U0` → pick hunks →
   `git apply --cached --unidiff-zero`). Leave `MapEntities.json` out when its diff is other people's NPCs. Before
   committing delete Codex run dirs, rejected drafts and one-off scripts; rebuild once to prove nothing needed was deleted.

## Checks (all of them, every time)

- **Colour numbers** (`report`, target ≈ p25–p75 of the originals): outline V 0.20–0.60 with S ≥ 0.6, fill V 0.56–0.83,
  fill S 0.40–0.72, dark 2–18 % (else `lift_darks` kicks in), 800 – max(2500, 1.1 × base colours), shadow alpha ≥ 200.
  Allowed flags: frames with a white slash trail or dash streaks; `colours` under 800 when the base itself is near it (a
  quarter of the originals are under 800, Heo Rừng 100010 has 798); `colours` over the ceiling when the sheet's grain is
  within the base's ±1 (smooth gradients, M16 crane/lion 3000–3500; colours is a grain proxy, so measure grain); white mobs (fill V ~0.9, S ~0.13, like white tiger 100570, snowman
  101040). Anything else flagged → fix, do not explain it away.
- **Line look** at 3× next to an original of the same size: coloured outline (never pitch black), thin tapered inner lines,
  highlights shaped by the material, lidded wedge eyes, no grain, no magenta specks, no lime/neon green. Recolours: no leftover old-colour
  lines (brown-red lines on white fur).
- **Sharpness / grain**: lines at least as crisp as the base, flat fills smooth (grain = mean |L − blur1| on flat pixels;
  originals p10–p90 0.75–4.7). Codex grid must keep cell 0 at 1.00× size; `cut` refuses a grid whose aspect changed and
  `mob_job build` straightens it (`fix_aspect`, Họa Mi walk was squashed 0.79). A Codex image smaller than the sheet
  (fx < 1, Gấu walk 0.80) is upscaled and soft.
- **Line weight**: like the originals' hand inking, thin on the lit top/front (left) side, thicker on the back and underside:
  outer line median 2 px, 15–35 % of scanlines only 1 px. A uniform 2–3 px ring all round reads as AI ("AI vẽ là đậm hết",
  user 05/12). New mobs: `soft_ink` (`colour_ink`); `outline_lit` and `defringe` leave a dotted, stepped line.
- **Painting**: `colour_check.py` on the new sheet, then 9× next to an old mob: hue moves from light to shadow, four steps per area, highlights
  follow the material. (The old rule "stand fill S ≈ 0.48", user 05/12 "màu nhẹ nhàng hơn", is over since 31/12; outline S stays 0.7–0.85.)
- **Grid shape**: every cell drawn (a 3.4:1 grid lost its last row: `grids` now picks the column count for ~3:2); composite
  steps (bat 100230 dash = 4 bats) are drawn once and split per bat (`sub_frame`), never one frame wider than the 512 px sheet.
- **Tone between grids**: `tone_to_stand` never uses a gamma > 1 (it crushed the jade sword to black); walk grids are matched
  on the walk cells, not cell 0.
- **Feet** (`feet.png`): no grey dashes or dark dots around the feet (Codex shadow leftovers), no dark squares with a light
  dot (holes ringed by `outline`), hooves/claws intact, one solid ellipse shadow.
- **Shadow**: SOLID dark ellipse (alpha ≈ 254, colour ≈ (35, 18, 28), 8–14 px tall). Lunge/jump: stays on the ground,
  detached.
- **Feet down on the shadow, not perched on it** (user 06/12: "quái có bay bay ko… sát đất"): `cut` puts the lowest foot
  pixel level with the base frame's lowest foot in the same step (never above the ellipse centre, never below its bottom).
  Originals: battle stand feet touch the shadow's bottom row (gap 0 px); walk median 7 px, IQR 5–11. Pinning feet to the
  ellipse centre (before 06/12) left them 3–7 px above the base (Gấu Ngựa, Họa Mi, Tiên Hạc), and an extra "keep 3 px of
  shadow below the feet" cap still left battle stands 3–6 px high (Ngọc Sư, Ngọc Thố): no margins the originals do not have.
  Measure every sheet, stand + walk, new vs base: new mob must not sit more than ~2 px higher than its base. The new side is
  measured with a tight colour threshold (our shadow is exactly `SHADOW`): with the base's 45, dark foot outlines (Ngọc Sư
  (31, 25, 12)) read as shadow and the feet look 3–4 px higher than they are. Before "fixing" a gap, look at the pixels. Also check no step loses its
  shadow (`python3 feet_gap.py ai/<key>/out <n> <base>`, exit 1 when > 2 px higher). Floating mobs (lantern 102130 on bat
  base 100230) keep the base's hover.
- **Position** (`board_*.png`): feet and shadow on the base row's line in every step, nothing cut off (unless the base frame
  itself is cut, e.g. fox 100350 swing).
- **Motion** (GIFs): head, armour, weapon identical between steps; only legs/weapon pose change; eyes open in the lunge.
  Walk sheets draw 8 key steps; `walk_plan` gives each base step the previous or next key, whichever silhouette matches
  that base step better (never going back). Always taking the previous key made Đào Tiên's hop peak 2 steps late. Compare
  per-step feet gaps new vs base (`feet_gap.steps`): hops and bobs must rise and land on the same steps.
- **In game**, every mob, after every rebuild (06/12: battle was skipped after a feet rebuild): `mirror_set.py <out> <keys>`
  (one mob: `mob_job.py build <bundle> <key> 100000 <dir>` then `mirror_check.sh <dir> <out>`): battle stand, lunge →
  wind-up → smash with trail toward the player, hurt face, map walk both directions; shadow as dark as Heo Mọi's. Never run
  Unity in `games/`. Check the mirror files equal `games/` afterwards.
- **After changing `mob_build`**: rebuild every mob made with it (`mob_job.py build`; Khỉ Đá: `python3 ai/khi_da/build.py
  102000 ai/khi_da/out`) and compare `feet.png` before/after. Colour-only shadow rules once ate Khỉ Đá's grey club and Sơn
  Dương's grey hooves; the default Codex-shadow zone (`cut(ell_grow=(1.3, 6, 3))`) chipped Khỉ Đá's club resting on the
  ground, so its build uses `(1, 0, 0)`. A dark prop touching the ground next to the feet → try a smaller `ell_grow`.

## Rules

- Mobs are NOT map style: coloured tapering outline, soft gradients that change hue, shaped highlights, lidded eyes, one oversized part.
  Do not reuse the map prompt ("flat, no gradient").
- Drawn at 2× (the game halves sheets), facing LEFT, baked solid shadow, soft anti-aliased edges. Each pose is one whole
  drawing (no part rig).
- Never draw a pose from scratch: always from the approved standing pose (same image grid), so it stays one character.
- **No recolour variants** (user 05/12: "ko lấy rework từ các con cũ"): every mob is drawn new by Codex. Borrowing a base
  mob's poses and timing is fine; reusing a drawn mob's art in another colour is not.
- Same "looks AI → redo" rule as [map-art](../map-art/SKILL.md).
