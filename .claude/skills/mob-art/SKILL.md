---
name: mob-art
description: Draw new mobs (quái) for the Unity remake in the common art style (art-style skill), or study existing mob sprites. Use when the user asks to "vẽ quái", add mobs to a new map (M16 Thiên Môn, M17 Mẫu Sơn, later maps), draw the attack / walk / hurt poses of a mob, read mob sprite sheets / .fx files, check a mob's colours, shadow or animation, or says a drawn mob "nhìn AI" / "lệch style" / "màu chưa chuẩn". Covers the sheet format (battle sheet + walk sheet, actions, ticks), the measured style (chibi, thick coloured outline, soft gradients, white gloss, left-facing, solid baked shadow), the tested Codex pipeline (standing pose, then one grid per sheet), post-processing, packing + .fx writing, and the full check list (colour numbers, positions, GIFs, Unity mirror).
---

# Mob art in the original game's style

> **Phong cách: đọc skill chung [art-style](../art-style/SKILL.md) trước** (từ 07/12/2026: kiểu thẻ RPG mobile sáng, viền đậm, một màu rực + vàng kim, chuyển màu mượt). Câu STYLE trong đó thay mọi câu mô tả cách vẽ "như hoạ sĩ game gốc" ở trang này và trong prompt của pipeline. Phần dưới vẫn đúng cho định dạng, khung hình, kích thước, công cụ và các bước kiểm.

Read [docs/remake/mob-art.md](../../../docs/remake/mob-art.md) first: format (§1), style numbers (§2), pipeline (§3), checks
(§3.1). Worked sets: M17 Mẫu Sơn `102000–102060` (`ai/m17.py`), M16 Thiên Môn `102070–102130` (`ai/m16.py`) (one folder per mob under `design/mob-art/ai/`).
Python: `/usr/bin/python3` (Pillow, no numpy). Codex: `codex exec --skip-git-repo-check -s workspace-write -C <dir> -i in.png - < prompt.txt`.

## Tools (`design/mob-art/`)

| Tool | Use |
|---|---|
| `mob_job.py stand\|standcut\|grids\|build <bundle> <key> [n] [dir]` | whole pipeline for one mob from `ai/<bundle>.py` SPECS (n, base, name, desc, trail) |
| `mob_sheets.py` | read originals: `contact`, `strip <sheet>`, `stats`, `groups`, `fx <sheet>` |
| `mob_build.py` | `grid`, `cut` (key, `strip_shadow`, `fill_holes`, calm greens, resize, tone, `smooth_flat`, `outline_lit`, `despeck`, `ground_lines` (per-mob `ground_up`/`ground_thick`), base shadow, feet on ground), `breathe`, `lift_darks`, `fit_sheet` (one S/V/edge/dark correction per sheet when frames sit just outside the originals' range), `pack`, `write_fx` (`roundtrip` = byte-exact on all 172 originals), `report` |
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
  fill S 0.40–0.72 (new stands 0.48), dark 2–18 % (else `lift_darks` kicks in), 800 – max(2500, 1.1 × base colours), shadow alpha ≥ 200.
  Allowed flags: frames with a white slash trail or dash streaks; `colours` under 800 when the base itself is near it (a
  quarter of the originals are under 800, Heo Rừng 100010 has 798); `colours` over the ceiling when the sheet's grain is
  within the base's ±1 (smooth gradients, M16 crane/lion 3000–3500; colours is a grain proxy, so measure grain); white mobs (fill V ~0.9, S ~0.13, like white tiger 100570, snowman
  101040). Anything else flagged → fix, do not explain it away.
- **Line look** at 3× next to an original of the same size: coloured outline (never pitch black), thin tapered inner lines,
  big soft white gloss, big anime eyes, no grain, no magenta specks, no lime/neon green. Recolours: no leftover old-colour
  lines (brown-red lines on white fur).
- **Sharpness / grain**: lines at least as crisp as the base, flat fills smooth (grain = mean |L − blur1| on flat pixels;
  originals p10–p90 0.75–4.7). Codex grid must keep cell 0 at 1.00× size; `cut` refuses a grid whose aspect changed and
  `mob_job build` straightens it (`fix_aspect`, Họa Mi walk was squashed 0.79). A Codex image smaller than the sheet
  (fx < 1, Gấu walk 0.80) is upscaled and soft.
- **Line weight**: like the originals' hand inking, thin on the lit top/front (left) side, thicker on the back and underside:
  outer line median 2 px, 15–35 % of scanlines only 1 px. A uniform 2–3 px ring all round reads as AI ("AI vẽ là đậm hết",
  user 05/12); `cut` uses `outline_lit(1.5, 3)`, not `outline`.
- **Softness**: stand fill S ≈ 0.48 (`SOFT_S`, user 05/12 "màu nhẹ nhàng hơn"), outline S 0.7–0.85. Every mob of a set, old
  ones too: when the target changes, rerun `standcut` + `build` for the mobs made before (06/12: Sơn Dương, Họa Mi, Rắn Lục,
  Heo Hồi and Khỉ Đá were still S 0.63–0.67 next to 0.48 mobs on the same map).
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

- Mobs are NOT map style: thick coloured outline, soft 2–3 tone gradients, white gloss, big anime eyes, oversized weapons.
  Do not reuse the map prompt ("flat, no gradient").
- Drawn at 2× (the game halves sheets), facing LEFT, baked solid shadow, soft anti-aliased edges. Each pose is one whole
  drawing (no part rig).
- Never draw a pose from scratch: always from the approved standing pose (same image grid), so it stays one character.
- **No recolour variants** (user 05/12: "ko lấy rework từ các con cũ"): every mob is drawn new by Codex. Borrowing a base
  mob's poses and timing is fine; reusing a drawn mob's art in another colour is not.
- Same "looks AI → redo" rule as [map-art](../map-art/SKILL.md).
