---
name: map-art
description: Make new map art for the Unity remake (tilesets, backgrounds, houses, trees, decorations, layouts) in the common art style (art-style skill), never AI-looking: Codex image edits of one original asset plus post-processing (current method, M16 and M17), or recolour/kitbash of original art (older method, replaced). Use when the user asks to "vẽ map", "vẽ nhà", draw or open a new map (M16 Thiên Môn, M17 Mẫu Sơn or later ones), recolour a tileset or background, add houses or props to a layout, or says the art "nhìn AI" / "ko chuẩn" / "ít chi tiết hơn gốc". Also when the user says a map is "cứng nhắc" or has land you cannot reach. Covers Codex edit prompts, post-processing, terrain tiles, backgrounds, layouts with a reachability check, placing objects in the .bin layout and checking them in the Unity mirror.
---

# Map art that looks like the original artist drew it

> **Phong cách: đọc skill chung [art-style](../art-style/SKILL.md) trước** (từ 07/12/2026: kiểu thẻ RPG mobile sáng, viền đậm, một màu rực + vàng kim, chuyển màu mượt). Câu STYLE trong đó thay mọi câu mô tả cách vẽ "như hoạ sĩ game gốc" ở trang này và trong prompt của pipeline. Phần dưới vẫn đúng cho định dạng, khung hình, kích thước, công cụ và các bước kiểm.

Full write-up, style analysis, cut lines and the list of original houses with their map coordinates:
[docs/remake/map-art.md](../../../docs/remake/map-art.md). Tools: `design/map-art/` (README there has the run order).

## Rules from the user

- **New maps get new art named after the map, not art taken from old maps** (05/12 late: "tôi ko muốn lấy từ map cũ").
  Codex draws it; Claude writes the prompts, runs Codex and fixes the result without asking.
- **It must not look AI** ("làm AI thì làm lại", "nét vẫn có hướng của AI", "thang AI quá"). The original art is
  Adobe Flash vector: crisp coloured outlines, smooth fills, clean highlight shapes, NO grain. Houses: "nét cứng, đậm"
  = Codex lines near-black (V 0.13–0.19, originals never below ~0.31), heavy, ruler-straight, mirror-symmetric; originals
  have thin warm-brown lines and hand-drawn wobble (bulging walls, leaning pillars, uneven tiles). AI tells: grainy or
  painterly surfaces, fuzzy lines, glossy plastic colours (the red-lacquer ladder), mint/neon greens, near-white values,
  less detail than the originals. Look at every asset at 3× next to an original before showing the user.
- **Keep the detail** of the originals (carved doors, lattice, lanterns, leaf shapes, tile rows).
- **Not rigid** ("trông cứng nhắc"): layouts need the rhythm of M8/M13: ground with mounds, many islands of different
  lengths staggered at every height, stepped islands, mostly jumps with a few ladders, dense varied trees and bushes.
- **No land the player can't reach** ("đất ở 1 mình ko nhảy lên được"): run `design/map-art/check_reach.py` on every layout.
- **One map at a time.** Finish, screenshot in the mirror, show the user, then the next map.

## Codex method (M16, see the doc section "Vẽ mới bằng Codex")

A new map = a `layout_mXX.py` (`layout_ai.Spec`: ground profile, building boxes, summit, seed) + an `mXX_ai.py`
(`map_ai.Art`: object names, flips, seeded trees/low plants, fixed lamps/gate) + assets in `ai/mXX/`. Copy M17's files.
Backgrounds: blank the input's magenta top (the original 10039 has floating clouds there that Codex copies), key the near
layer with `edges_only=True`, and blend its top band toward the far layer's bottom colour; never make it transparent
(the far layer does not reach there: a black band shows in game). Measure grass V against the original (0.62).
Wiring a finished map into the game: see the doc section "Mở map thật" (images + .meta + MapArt.asset rows, .bin,
maps.toml, world.toml map + world-map region level + "Bản đồ" sign, then fix the Rust tests that count maps/signs).

1. Input = ONE clean original asset at 2× on magenta `#FF00FF` (`grab`/`crop` from `kitbash.py`), with empty space if the
   new thing is bigger. Never a collage, never ask for "low detail".
2. Prompt = `design/map-art/ai/m16/prompts/common.txt` (Flash vector, crisp lines, smooth fills, absolutely no texture;
   backgrounds: `bgcommon.txt`) + a paragraph describing the new thing. Never write "painterly", "grain", "muted".
   Houses: add `prompts/house_rules.txt` after common.txt (warm thin lines, hand-drawn wobble, no mirror symmetry).
   Run `codex exec --skip-git-repo-check -s workspace-write -C <dir> -i in.png - < prompt.txt`; several in parallel is fine.
3. Post-process with `design/map-art/postfix.py`: `key`, crop, scale, `tone` (one smooth curve per image toward the original's
   S/V), `soft_lines` for houses (lifts V < 0.45 into [0.30, 0.45], greys toward warm brown, per-pixel so no grain), `defringe`,
   pad to 96-px cells bottom-aligned. Measure dark-pixel V and dark area against the original before showing the user.
   Do NOT use `match` / `colour_lines` on vector art: per-pixel rank mapping breaks flat areas into grain.
4. Signs: `ai/m16/scripts/signs.py` (flood-fill the blank board, game font; dark text on light boards).
5. Terrain: `ai/m16/scripts/terrain.py` (Codex re-skin of cells 1–21, alpha from the original cells, 12-px edge band through
   an orig→new colour table, cell 22, grass hue toward the original yellow-green).
6. Backgrounds: edit each original layer (the original backgrounds are soft airbrush, that is fine); tile horizontally.
7. Layout: `layout_m16.py` = hand ground profile + seeded islands (stepped islands copied from M13 tile patterns, accepted
   only when jump-reachable, few short ladders that avoid buildings) + `check_reach.py`. Pick the seed with few ladders,
   many steps, no two ladders side by side.
8. Build with `m16_ai.py` (fixed buildings, seeded trees/bushes/grass on flat runs, feet only on middle grass cells
   (code 2; island ends 1/3 curve down and plants look floating), self-contained clumps, tile codes ≤ 251), check
   `out/M16_full.png` next to an original map rendered the same way, then the mirror (step 7 below), look at 2×.

## Older method: recolour and kitbash original art (replaced by Codex for M16, M17)

1. **Layout and recolour** (`build_layouts.py`, `recolor_m16_m17.py`): splice layouts from original maps, recolour the
   base tileset and backgrounds by hue regions (`recolor.py` rules `(rects, hue_lo, hue_hi, cond, op)`; first match
   wins, 10° soft edge). Keep value within ×0.85–1.25 so the artist's shading stays.
2. **Pick pieces.** `grab(map, r0, r1, c0, c1)` copies an assembled house from an original map (table in the doc).
   Dump each source with a pixel ruler at 2× and read the roof/body boundary off it.
3. **Cut** with `cut_at(img, bound)`; build `bound` with `line(width, [(x, y), ...])` or `[y] * width`. Cut just below
   the roof's own edge line so the roof keeps its outline. `split` (automatic by colour) is jagged: only for probing.
4. **Compose** on `Canvas(w, h)` in cells: body first, roof on top overlapping 10–15 px. To make a body taller, stretch
   the pillar band with `resize` (repeating rows makes slanted pillars jog). Add `sign(text, width, size)` boards
   (Tửu Quán board, game font) and side props (`crop(2, ...)` lamps/poles, `flip` for pairs).
5. **Recolour each piece before composing** with `rc(img, rules, box)`; limit a rule to a box when two materials share a
   hue. Use the map's palette constants (see `houses_m16.py`).
6. **Build**: `build(map, tileset, {name: img}, [(name, bottom_row, left_col)], empty_type, base_size)` appends cells
   (dedupe, transparent = code 0, codes must stay ≤ 255), clears old decorations in the box and places the house with
   its bottom row directly above the ground. Empty type: 11 for tileset 18, 72 for tileset 19.
7. **Check in the mirror, never in `games/`**: copy `out/*.png` to `/Volumes/D/TEST/unity-mirror-maps/Assets/GameAssets/maps/`
   and run Unity directly (not `mock.sh`, its rsync `--delete` wipes the `MapArt.asset` entries):

   ```
   cd /Volumes/D/TEST/unity-mirror-maps
   CLLT_MAPS_DIR=/Volumes/D/TEST/co-lau-loan-the/design/map-art/out CLLT_MOCK_OUT=<dir> \
   CLLT_MOCK_SCREENS="world:M16+x=400+y=848,..." \
   /Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . \
     -executeMethod Games.EditorTools.UiMock.Batch -logFile <dir>/unity.log
   ```

   `x = col·32 + 16`, `y = row·32 + 16`. Look at every house at 2× on a plain background too: seams, leftover
   fragments, cut-off tops, jogs in pillars.
8. Update the doc's "Nhà đã làm" table and the cut-line table.

Python: `/usr/bin/python3` (has Pillow; no numpy).

## Ground that does not look like bricks (18/12)

One 96 px body cell repeated everywhere reads as bricks or fish scales whatever the painting. M30 and M31 spread the ground over 12 × 3 cells:
`design/map-art/ground/ground.py` + `MapGround.cs`, see docs/remake/map-art.md "Đất trải mảng lớn M30, M31". Let Codex paint on a real game
screenshot first, with original ground as the reference, and let the user pick before cutting. Smooth airbrushed bodies were rejected ("trơn").
