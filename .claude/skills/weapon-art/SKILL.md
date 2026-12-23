---
name: weapon-art
description: Draw new weapons (vũ khí) for the Unity remake in the common art style (art-style skill), level 151 and later. Use when the user asks to "vẽ vũ khí", draw one of the planned 151 weapons (Phán Quan Bút, Bảo Liên Đăng, Nhật Nguyệt Luân, Nhuyễn Tiên, Băng Long Kiếm), redraw a weapon that "nhìn AI" / "xấu" / "thiếu chi tiết", or study the original weapon sheets. Covers the measured style (one Flash drawing transformed per frame, 2-piece head + handle end, detail by shading), the Codex master-drawing pipeline, fitting the master to the template's frame 0, and the user's feedback so far.
---

# Weapon art in the original game's style

> **Phong cách: đọc skill chung [art-style](../art-style/SKILL.md) trước** (từ 07/12/2026: kiểu thẻ RPG mobile sáng, viền đậm, một màu rực + vàng kim, chuyển màu mượt). Câu STYLE trong đó thay mọi câu mô tả cách vẽ "như hoạ sĩ game gốc" ở trang này và trong prompt. Phần dưới vẫn đúng cho template, sheet, khung hình và các bước kiểm.

Read [docs/remake/gear-151-art.md](../../../docs/remake/gear-151-art.md) §5 (the 5 planned weapons, templates, sheet ids
89400–89800) and §6 (how the originals are drawn) first. Tools: `design/gear-art/` (`compose.py` composes a character from
sheets, `gear_wfx.py`, `mirror_gear.py`). Worked example: `design/gear-art/ai/phan_quan_but/` (`scripts/post.py`,
`scripts/fit.py`). Python: `/usr/bin/python3` (Pillow, no numpy). ImageMagick: `magick`.

## What the originals look like (measured on all 33 live weapons)

- **One drawing per weapon**, rotated / flipped / squashed for every pose (frame i = affine of frame 0, IoU 0.84–0.98, the
  affine is in `wfx_<sheet + 99>` `subs[i]`). Only the slash frames 2.1, 2.2 (and some oblique run/jump frames) are drawn apart.
- Frame 0: weapon horizontal, **tip LEFT**, handle right, tip slightly lower. **Two pieces**: head + a separate handle end,
  with an empty gap where the hand is (for new weapons the code closes it: "Where the hand holds it").
- Level 101: about 2 body lengths, frame ~200–330 × 90 sheet px (game draws ½).
- **Detail comes from shading, not from lines** (user 07/12: "thêm chi tiết như đổ bóng"): each part has a big shadow area on
  its lower side, a mid tone, a light area on top, 1–2 clean white highlight shapes; parts cast soft shadows on the parts
  behind; facets, ridges, scales and hair locks are shadow/light patches. Very few inner lines, only where parts meet.
- Contour: thick, hand-drawn, slightly uneven, in a dark shade of the part (about half the weapons use near-black).

## User feedback (keep adding)

- 06/12 Thiên Ấn / Phượng băng sets: rejected as "xấu", deleted. Codex redrawing every frame gave drifting "AI" lines.
- 07/12 Phán Quan Bút round 1 (moderate detail, clean): "vẽ lại, thêm nhiều chi tiết nhỏ".
- 07/12 round 2 (Codex added horns, whiskers, drawn scales, stud rows, cloud motifs, many strand lines): "nét AI quá"; what
  the user meant by detail is **shading** ("đổ bóng các thứ"), with a **moderate** amount of parts ("vừa chi tiết").
- 07/12 v3 (original weapons as rendering reference, shading instead of lines) and v4 (v3 restyled with the art-style
  STYLE line: purple-black → cinnabar bristles, jade or crimson mane) shown; user picked **v4 b1** (crimson flame mane).
- 07/12 Bảo Liên Đăng r1 (realistic pink lotus, red shaft): "màu sắc khác xíu, cách điệu, khác các vũ khí khác". Each new
  weapon needs its own main colour (not the crimson/purple of an earlier one) and a stylised, readable silhouette. r3
  (closed lotus bud shaped like a spearhead: gold rib cage over crystal petals, flame orb inside, leaf wings, studded calyx;
  3 palettes, references used only for size) → user picked violet "Dạ Liên" (`ai/bao_lien_dang/r3`, prompt `prompt_b.txt`);
  trail = lotus-petal light arc violet → gold (`ai/bao_lien_dang/trail/grid_prompt.txt`), user picked run 1; icon `30 124 10 0`.
  Pink/violet parts sit close to magenta: `post.py` keys by a flood from the border (+ enclosed pockets with d < 45).
- 07/12 Nhật Nguyệt Luân (`ai/nhat_nguyet_luan`, sheet 89600 / wfx 89699, template Vũ Phiến 400300): user asked for other
  attack types ("phi tiêu cũng được") → **throwing ring, level 1 = art only** (hitbox unchanged). Design c (pinwheel ring with
  4 hook blades), **each blade its own colour** (user's explicit request: gold sun / ice frost / fire / violet thunder), EXTRA
  1.4. Trail pick: run 2 (four-colour speed streak + spin crescents).
- 07/12 Nhuyễn Tiên (`ai/nhuyen_tien`, sheet 89700 / wfx 89799, template Tiên Kiếm 89100): thin bead chain (r1) too thin →
  chunky segments as thick as the 101 weapons. User: **each segment a different colour** and **no dragon head** ("nhiều vũ
  khí đầu rồng rồi"); size ×1.3 (`EXTRA=1.3 fit.py`). r3 = "Ngũ Hành" (gold hook, segments sapphire / silver / amber / red /
  jade, pearl beads, guard variants) → user picked **b, gold cloud-scroll guard**. ×1.3 looked too long ("sao nhìn nó
  dài thế") → **×1.0** (`EXTRA` in `frames.py`); a long weapon should not be longer than the template's blade.
- 07/12 Phượng Vũ Cung (bow, 89800) **dropped**: every weapon shares the sword poses and the melee dash
  (`FighterMotion.Attack`), so a bow is held mid-shaft, covers the face and "shoots" from the hip ("ko ai cầm cung như
  thế", "chạy tới thì nói làm gì nữa"). Only propose weapons held at the end of a handle that read well swung like a sword.
- 07/12 Phượng Linh Xoa (trident on the scythe template 89200, `fit.py` along the scythe's shaft axis): 4 rounds, 12 designs
  (ice phoenix, crystal prongs, wavy blades, classic, phoenix head, violet/fire, chibi big head) all rejected, then the user
  asked for another weapon altogether ("không có vũ khí nào khác à") and picked **Kiếm rồng**. Drafts in gear-art-drafts.
- 07/12 Băng Long Kiếm (`ai/kiem_rong`, 89800 / wfx 89899, template Tiên Kiếm 89100, ×1.0): r1 (toy-like: thin blade, guard
  bigger than the blade) → "xấu quá, đẹp hơn đồ 101 vào". **A 151 weapon must look like the next tier of the 101 ones**: r2
  prompt names the 3 reference weapons as the previous tier and asks for a huge blade (~2/3 of the length, as tall as the
  gold sword), 2–3 stacked layers (frame, blade, glowing core), a wide dramatic guard and a clean colour aura
  (`r2/prompt_f.txt`). User picked r2 f (faceted ice-crystal blade, gold dragon coiled round an ice pearl, sapphire wing
  fins), trail run 2, icon a (`30 110 6 4`). Codex often joins the handle end to the grip (or the aura bridges the gap):
  clear a few columns at the narrowest neck before `fit.py`. Scripts = Phán Quan Bút's + `trail_grid.py` (builds
  `trail/grid_in.png` + `layout.json`).
- 10/12 Âu Cơ set weapon (`ai/vk_au_co` drafts, `ai/yen_nguyet` final, 88900 / wfx 88999, template Tiên Kiếm 89100):
  user asked for a weapon "không cần theo game mà đồ thật" (real-world weapons, not the game's). Round 1 (4 real weapons:
  Phương Thiên Họa Kích, Song Câu, Lưu Tinh Chùy, Đại Đao Yển Nguyệt) drawn in few colours without this skill's pipeline →
  "chưa ok lắm, vẽ cho có nhiều màu mà ko dùng skill vẽ vũ khí à". Round 2 = this pipeline (grid_in with 3 original 101
  weapons, multi-colour palette per part) + a style pass (`r2s`, STYLE line + "NO sparkles": despeck could not remove
  sparkles touching the aura). User picked **Đại Đao Yển Nguyệt** (crescent guandao, `r2/prompt_s1.txt`), trail cut_2
  (sunset-and-sea light, crane-feather blades), icon d (`30 150 22 -8`). Sheet ids: weapons use 80000–89900 and
  400000–401100, the client does not check the range; 88900 was free.
- So: never add detail as clusters of thin lines, individually drawn scales, hatching, stud rows on everything, sparkles,
  glyphs, chrome stripes, grain or blur. Add it as shadow and light shapes.

## Where the hand holds it (read before drawing)

**How the original game does it (keep this method, do not build a skeleton).** It stacks pictures, there are no bones:

- Five layers on one 168 × 162 box (sheet px, drawn at ½), in this order: body → face → hat or hair → outfit → **weapon last**. Changing
  gear = changing the sheet of that layer.
- Each layer = one sheet + a `.meta` with the cut-out and the offset (dx, dy) of every step. All layers have the same 10 actions with
  2, 6, 4, 2, 3, 4, 3, 1, 1, 1 steps, so step `i` of an action fits together on every layer. A new sheet must keep these counts.
- The body and the outfits are drawn whole for each pose (no separate arm or leg). The weapon sheet holds 16 finished
  frames: one drawing turned, flipped or squashed for each pose when the sheet is made (our scripts use `subs[i].affine`), plus separately
  drawn slash frames. The game itself does not turn the weapon.
- The weapon covers the hand, so the hand shows in front of the handle only because the weapon frame has a hole there. A few px off and the
  hand slides off the handle. Nothing in the game corrects it: the position must be right in the frames.
- Why no skeleton: every outfit and hat would have to be cut into parts and redrawn, and the hand-drawn folds would be lost. Worth
  considering only for new big mobs or bosses, which wear no gear.

Decoded details: [character-sprites.md](../../../docs/app/character-sprites.md).

**How to draw and place a new one:**

- **[grip_guide.png](../../../design/gear-art/grip_guide.png)** = the 16 frames of the sword template (89100): red circle = fist, green
  line = shaft axis, arrow = towards the blade. Give it to Codex (`-i`) with any weapon or outfit brief. Numbers: `python3.13
  design/gear-art/grip_guide.py` (rerun it after changing `haft.NUDGE`).
- **Draw one horizontal weapon**, tip left, plain shaft on both sides of the hand gap. Keep the gap in `master.png`: `fit.py` measures it.
  `haft.py` then fills it, so in the game the handle is one unbroken piece. The plain shaft around the gap must be longer than a fist
  (about 22 sheet px) so the guard does not touch the glove. The code turns the drawing into every pose.
- New weapon on this template: add its row to `HAFT` in `design/gear-art/haft.py` (all x on `master.png`: `left`, `right` = shaft
  columns whose colours fill the gap, `fill` = the filled range, `grip` = grip centre), copy `scripts/` from `ai/phan_quan_but`, then `haft.py` → `frames.py` →
  `clean151.py weapon` → `pack.py`. Effects of an installed weapon: `gear_wfx.py patch` only (docs/remake/gear-151-art.md, "Bốn cây
  còn lại").
- The glow and element pages are drawn over the body too: `gear_wfx.clear_hand` empties them at the fist for the weapons in `haft.HELD`.
- **Check** all 16 frames on all eleven 151 outfits, then Unity shots at +16 and +20: standing, flying, standing with wings. The shaft
  must go through the middle of the glove, not across the wrist. Not covered: thrown rings and anything not held like a sword.

## Pipeline

1. **Template**: pick the 101 sheet of the same shape (§5 table) and extract its frame 0 (`compose.meta(n)`, action 0 step 0).
2. **Master drawing with Codex** (edit mode, `codex exec --skip-git-repo-check -s workspace-write -C <run> -i grid_in.png
   -i design.png - < grid_prompt.txt`):
   - `grid_in.png` = magenta canvas with 3 ORIGINAL 101 weapons (frame 0, ×2.4) along the top as the rendering reference,
     empty space below for the new weapon. Never give Codex an earlier Codex drawing as the image to edit: it keeps its
     line style.
   - `design.png` (optional) = an earlier drawing for the design only, prompt says "do not copy its rendering".
   - Prompt: describe how the originals are rendered (contour, few inner lines, shading as above), then the parts left to
     right, the gap and the separate handle end. Run 3 in parallel.
   - Then a **style pass** (art-style skill): edit the best result alone on magenta with the STYLE line from
     `.claude/skills/art-style/style_prompt.txt` + "detail from smooth shading, not lines" (`ai/phan_quan_but/v4/prompt_b.txt`).
     Two rounds (layout from the originals, then restyle) gave cleaner art than one.
3. **Cut + fit**: `scripts/post.py <png> <tag> [whole]` keys magenta by colour distance to (255, 0, 255) (a "min(r, b) − g"
   key ate purple bristles; check purple/pink parts after keying) and saves `master_<tag>.png`; `scripts/fit.py <tags>`
   maps each master onto the template's frame 0 with a similarity transform (tip → tip, left edge of handle end → left
   edge of handle end), saves `f0_<tag>.png` + offset, and `board.png` (3×: template | candidates, and the 101 character
   holding each in the standing pose).
4. **Check before showing**: look at the master at full size and at 3× sheet size next to the template. Reject on: many thin
   inner lines, drawn scales/strands, uneven glossy airbrush, texture, magenta fringe. Show with `open -a Preview`.
5. The user picks a master (copy to `master.png`, `f0.png`, `off.txt`). Only then:
   - **Frames**: `scripts/frames.py` applies `subs[i].affine` of the template's `wfx_<sheet + 99>` to `f0.png` (3×
     BICUBIC, LANCZOS down) → `sheet/frame_<i>.png` + `frames.json` offsets. Smear frames 2.1 / 2.2 (frames 3, 4) have no
     usable affine: the brush is placed by a similarity transform from tip / handle-end points measured by hand on the
     template frame, and `trail_mask_<i>.png` = template frame minus the template blade.
   - **Trails**: `trail/grid_in.png` = each smear frame ×4, trail mask as a grey silhouette + the new weapon; prompt
     `trail/grid_prompt.txt` paints the grey shape as the themed trail (STYLE line, colours from the weapon, no particles).
     Run 3, then `scripts/trail_cut.py trail/codex_N.png` (keys, keeps only the dilated mask minus the weapon, drops
     specks = everything but the biggest piece) → `sheet/trail_<i>.png`; the weapon is pasted back pixel-exact on top.
   - **Check**: `scripts/preview.py` (all_1/all_2 = 10 actions template row vs new row, anim.gif) and
     `scripts/slash_board.py` (2.0–2.3 with a wide margin, one row per trail version: preview cells clip the trail).
   - No hanging parts (tassels, chains): they turn with the weapon and point sideways in vertical frames (3.x, 4.x, 7, 8).
     07/12 the user chose to remove the brush's tassel; trail pick: run 3.
   - **Thrown weapons** (`ai/nhat_nguyet_luan/scripts/frames.py`): smear frames 3, 4 put the weapon's biggest component (handle
     end dropped) at flight points `THROW = {i: (centre, spin°)}` in template-frame coords; the trail mask is code (tapered
     Bezier streak from `HAND[i]` to the ring + 2 spin arcs) and can sit outside the frame: `sheet/throw.json` `mask_off`
     (`TOFF`) is used by `trail_cut`, `pack`, `preview`, `slash_board` (`merge()` helper). Board margins: `C.M` 220 / 120.
   - **Whips / chains** (`ai/nhuyen_tien/scripts/whip.py` + `frames.py`): loop frames = straight whip (template affine);
     smear frames 3, 4 = **whip lash built by code**: the master is cut at the bead joints (`JOINTS` columns, only the bead
     rows are cut so horn tips crossing the column stay with their segment), the handle piece goes where the template hilt
     is, each segment is a similarity joint → joint along a curve whose angle grows with arc length (`BEND = {3: 135·u^1.5,
     4: 12u + 75u³}`: 2.1 curls the tip up, 2.2 stretched with a flick). Trail mask = crescent between the whip and a
     "ghost" whip rotated back around the hand (`TRAIL rot`, `keep` = curvature kept), outer edge = arc of the tip's path;
     stored with `mask_off` like thrown weapons. `scripts/mask_board.py` shows the grey masks; `trail_grid.py` builds the
     Codex grid (cells cover mask + whole whip, `mpos` in `layout.json`). User picked trail run 3 (five colour ribbons).
     Frames pointing down (7 = 3.1 = standing with wings, 8 = 4.0, 9 = 4.1/4.2) were lashed into a hang-and-curl (`HANG`) on
     07/12; 22/12 the owner called the curl ugly ("nhìn cong xấu quá"), so `HANG = {}`: the whip hangs straight like the
     template sword. Those template affines MIRROR (det < 0), so `lash` mirrors the segments if curling is ever turned back on.
     wfx for whips: `wfx_warp.py` (frame 0 = wfx_elements method, smear 3/4 = ray warp) → `wfx_pocket.py` (erase effect in
     the concave pocket = convex hull minus silhouette, drop fragments not touching the silhouette) → `wfx_hang.py` (subs 7–9
     switched to `mode: "smear"`, which `WeaponFx.cs` supports for any sub; cells = frame-0 effect warped along the whip's
     skeleton, `sheet/hang.json` from `frames.py`). Icon: `icon_curl.py` makes a curled whip source for `icon.py` (arg 6); user picked the curled icon b.
     Resizing the whip later does not need new trails: `scripts/trail_scale.py <old EXTRA>` scales the painted trails
     (kept in `trail/x13/`) around the hand gap, since the lash is the same curve in u.
   - **Round weapons on a different-shape template**: `wfx_elements.py` erase + fill painted the ring's hole. Use
     `scripts/wfx_warp.py`: the template effect is warped by rays from the centroid (same distance outside the edge, rays
     smoothed ±6°, samples inside the template silhouette dropped, fade at cell / canvas borders, thin dark lines filled).
   - **Pack**: `scripts/pack.py` → `sheet/out/89400.png` + `89499.meta.bytes` (template actions, dx/dy + frame shift,
     smear frames = trail + weapon). Sheet ids for the five weapons: 89400–89800 (docs §5).
   - **wfx**: `scripts/wfx_elements.py` runs `gear_wfx.py build` (glow/near from the new frames, json) and then remakes the
     fire/lightning/frost pages: the template pages are additive and contain the template blade's lit outline, which showed
     as stray lines around the new weapon. The script erases inside both silhouettes, fills template-only holes with the
     surrounding effect colour, adds a lit outline from the new frame's edges, repacks the pages. Check with
     `gear_wfx.py preview phan_quan_but 89100 89400` (no blade ghost at tier 4, no dark holes in the flames).
   - **Icon**: `scripts/icon.py <angle> <length> <dx> <dy> <name>` rotates `master.png` onto the beige weapon frame
     (`gear_art.frame('vk')`), handle top-right, tip bottom-left, +1 px dark-crimson outer ring; 101 icons zoom in and let
     the cell cut the weapon. Phán Quan Bút: `30 112 6 4` → `icon/icon.png`.
   - **Mirror**: `scripts/mirror.py <out>` temporarily swaps Tiên Kiếm 89100 (sheet, meta, glow/near/element pages, wfx json)
     in `scratchpad/unity-mock/games`, shoots standing +0/+15 fire/+16 frost/+6 lightning, run, `attack:<tick>` 1–7,
     then syncs the mirror back. Never in `games/`.
   - Wire into the game only when told.

## Status (07/12)

Done: Phán Quan Bút 89400, Bảo Liên Đăng 89500, Nhật Nguyệt Luân 89600, Nhuyễn Tiên 89700, Băng Long Kiếm 89800.
10/12: Đại Đao Yển Nguyệt 88900 (icon i400), weapon of the Âu Cơ set (`sets.py` `weapon=88900`).
Assets are in the game (07/12): `design/gear-art/install_weapons.py` copies sheet, wfx pages, encoded `wfx_*.dat.bytes`
(`wfx_encode.ts`) and icon (i347–i351, Yển Nguyệt i400) into `games/Assets/GameAssets` with hand-made `.meta` (GUID = md5), then run
`export:characters`, `src/cli/export-character-fx.ts`, `export:items`. A new weapon: add it to `WEAPONS` there.
Not done (the user will do it): items in `data/items.json`, stats, the Bậc IV recipe in `world.toml`.

## Finishing a weapon: tidy, then commit (only when the user says commit)

The repo is public and every round leaves ~100 MB of drafts. Before committing, move everything that is not the
final weapon out of the repo to `/Volumes/D/TEST/gear-art-drafts/<weapon>/` (same relative paths; never delete them).
Keep in `ai/<weapon>/` only:

- `scripts/`; `master.png`, `f0.png`, `off.txt`, the template frame (`tien_f0.png` / `tpl_f0.png`);
- the prompt of the picked master (e.g. `r3/prompt_b.txt`), not the other variants or rounds;
- `trail/`: `grid_in.png`, `layout.json`, the trail prompt, the picked `codex_N.png` + `cut_N/` (whips also `x13/`);
- `sheet/` (frames, json, `out/` = the sheet + `.meta.bytes`), `wfx/` (pages, json, `preview.png`);
- `icon/icon.png` (+ its source if not `master.png`, e.g. `icon/curl_a.png`);
- `mirror_out/board_unity.png` and `anim.gif` (the boards `all_1/all_2`, `slash_board`, `board_*`, `cmp_*` are
  regenerable or drafts).

`run_*/` (Codex logs) and `__pycache__/` are ignored by `design/gear-art/.gitignore`. Commit the shared tools
(`gear_*.py`, `prompts/`, `compose.py`, `_wfx_src/`), the doc and this skill with the weapons, nothing from other
folders. Scan the diff for secrets first.

