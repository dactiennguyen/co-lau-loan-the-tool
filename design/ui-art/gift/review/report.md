# Gift frames redraw (05/12): anti-AI check

Every frame is a Codex EDIT of one clean original `ui/x1` asset (9-sliced to the new frame's proportions on magenta,
enlarged ~3.5–7×; `scripts/prep.py`, prompts in `prompts/` = `common.txt` + one paragraph), post-processed by
`scripts/process.py` (magenta key with unmixing → crop → resize to 2× the drawn size → ONE global S/V curve + hue squeeze
toward the source palette → coloured outline at the source's outline V where the downscale lightened it → outline hue fix
(Codex drifts to grey-violet next to magenta) → clean 9-slice bands + left/right mirror). State variants (gold / grey) are
NOT separate Codex runs: they are the same drawing recoloured by colour maps learned from the original artist's own state
pairs (`tab → tab_active` for gold, `row_card → row_card_dim` for grey), so all states share one shape.
Run order: `prep.py`, `job.sh raw/<job>`, `process.py`, `review.py`, `usage.py` (python3.13: numpy + Pillow).

Measured at drawn size (1 px = 1 game unit) for source (9-sliced) and new PNG (downscaled ½):
- `outline_V_*`: V of the outermost game unit of the silhouette (Codex AI tell = near-black, < 0.3 on light frames).
- `dark5_V`: mean V of the darkest 5 % of pixels.
- `grain_lap_*`: |Laplacian| of luminance ×1000 in the interior (grain/speckle; smooth gradients ≈ 0).
- `noise_flat_med`: local 3×3/5×5 luminance std ×1000 in the flattest 70 % of the interior.
- `hue_p10/p90` (S > 0.25 pixels; reds shown −30..330), `S_med`, `V_med`: palette.
- `mirror_diff`: mean |image − mirror| (new frames are mirrored on purpose; the originals are symmetric designs too, their
  small diffs come from 1× rasterisation / compression).

| frame | png | outline_V_min | outline_V_med | dark5_V | grain_lap_med | grain_lap_p90 | noise_flat_med | hue_p10 | hue_p90 | S_med | V_med | mirror_diff |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| card | x1/panel_plain (source) | 0.41 | 0.5 | 0.57 | 0.0 | 0.0 | 0.0 | 208 | 211 | 0.03 | 0.99 | 1.14 |
| | **gift_card** | 0.45 | 0.51 | 0.55 | 1.2 | 6.3 | 0.5 | 210 | 211 | 0.03 | 0.99 | 0.0 |
| | **gift_card_on** | 0.52 | 0.54 | 0.62 | 0.0 | 0.0 | 0.2 | 43 | 48 | 0.27 | 0.97 | 0.0 |
| | **gift_card_done** | 0.58 | 0.62 | 0.64 | 0.0 | 3.9 | 0.4 | None | None | 0.01 | 0.97 | 0.0 |
| label | x1/title_plate (source) | 0.39 | 0.63 | 0.58 | 3.5 | 8.1 | 3.9 | 206 | 211 | 0.78 | 0.83 | 3.66 |
| | **gift_card_label** | 0.51 | 0.59 | 0.57 | 3.4 | 15.7 | 4.1 | 209 | 211 | 0.78 | 0.86 | 0.0 |
| | **gift_card_label_on** | 0.35 | 0.47 | 0.46 | 2.7 | 13.7 | 3.5 | 39 | 45 | 0.75 | 0.95 | 0.0 |
| | **gift_card_label_done** | 0.62 | 0.67 | 0.66 | 3.4 | 15.7 | 4.0 | None | None | 0.09 | 0.86 | 0.0 |
| header | x1/tab_active (source) | 0.34 | 0.54 | 0.58 | 2.5 | 6.2 | 2.2 | 39 | 47 | 0.74 | 0.95 | 1.01 |
| | **gift_label_gold** | 0.45 | 0.56 | 0.52 | 3.9 | 14.8 | 3.4 | 40 | 45 | 0.78 | 0.96 | 0.0 |
| | **gift_label_blue** | 0.35 | 0.41 | 0.4 | 8.1 | 14.8 | 3.3 | 206 | 214 | 0.59 | 0.75 | 0.0 |
| column | x1/panel_plain (source) | 0.41 | 0.5 | 0.6 | 0.0 | 0.0 | 0.0 | 208 | 211 | 0.03 | 0.99 | 0.79 |
| | **gift_column_red** | 0.49 | 0.55 | 0.69 | 1.2 | 5.3 | 0.1 | -1 | 38 | 0.81 | 0.79 | 0.0 |
| price | x1/title_plate (source) | 0.39 | 0.63 | 0.58 | 3.5 | 8.3 | 3.9 | 206 | 211 | 0.78 | 0.83 | 3.81 |
| | **gift_price_tab** | 0.49 | 0.54 | 0.53 | 2.7 | 6.9 | 1.7 | 39 | 51 | 0.84 | 0.99 | 0.0 |
| iapcard | x1/panel_dialog_white (source) | 0.39 | 0.5 | 0.58 | 0.0 | 0.0 | 0.0 | 208 | 211 | 0.03 | 0.99 | 1.1 |
| | **iap_card** | 0.4 | 0.5 | 0.62 | 1.2 | 7.4 | 0.5 | 209 | 216 | 0.03 | 0.99 | 0.0 |
| | **iap_card_hot** | 0.34 | 0.58 | 0.73 | 0.0 | 2.7 | 0.2 | 42 | 48 | 0.27 | 0.97 | 0.0 |
| | **iap_card_off** | 0.55 | 0.61 | 0.69 | 0.0 | 6.9 | 0.4 | None | None | 0.01 | 0.97 | 0.0 |
| ribbon | x1/btn_red (source) | 0.15 | 0.25 | 0.29 | 10.6 | 27.7 | 4.8 | 2 | 2 | 0.73 | 0.82 | 3.88 |
| | **iap_ribbon** | 0.16 | 0.32 | 0.22 | 3.0 | 11.4 | 10.4 | 0 | 1 | 0.73 | 0.82 | 18.8 |
| bonus | x1/tab_active (source) | 0.34 | 0.54 | 0.56 | 2.7 | 6.7 | 2.2 | 39 | 47 | 0.75 | 0.95 | 1.3 |
| | **iap_bonus** | 0.37 | 0.47 | 0.45 | 3.5 | 7.4 | 3.2 | 43 | 46 | 0.76 | 0.97 | 0.0 |
| row | x1/input_bg (source) | 0.8 | 0.83 | 0.82 | 0.0 | 0.0 | 0.2 | 205 | 206 | 0.16 | 1.0 | 0.13 |
| | **gift_row** | 0.84 | 0.86 | 0.84 | 1.2 | 4.6 | 0.5 | 206 | 208 | 0.25 | 0.99 | 0.0 |
| | **gift_row_dim** | 0.85 | 0.87 | 0.85 | 0.0 | 2.3 | 0.2 | None | None | 0.03 | 0.96 | 0.0 |
| input | x1/input_bg (source) | 0.8 | 0.83 | 0.82 | 0.0 | 0.0 | 0.2 | 205 | 206 | 0.16 | 1.0 | 0.14 |
| | **gift_input** | 0.82 | 0.83 | 0.84 | 1.2 | 3.9 | 0.2 | 207 | 210 | 0.15 | 0.99 | 0.0 |
| cell | x1/row_card (source) | 0.82 | 0.85 | 0.87 | 0.0 | 0.0 | 0.0 | 206 | 209 | 0.04 | 1.0 | 1.61 |
| | **gift_cal_cell** | 0.78 | 0.81 | 0.81 | 1.2 | 5.5 | 0.0 | 208 | 209 | 0.03 | 1.0 | 0.0 |
| | **gift_cal_missed** | 0.81 | 0.83 | 0.83 | 0.0 | 6.9 | 0.0 | None | None | 0.01 | 0.97 | 0.0 |
| track | x1/slider_trough (source) | 0.14 | 0.34 | 0.21 | 8.8 | 442.9 | 7.8 | 35 | 230 | 0.7 | 0.36 | 0.72 |
| | **gift_bar_track** | 0.22 | 0.33 | 0.2 | 3.5 | 21.9 | 7.2 | 37 | 226 | 0.73 | 0.36 | 0.0 |
| fill | x1/slider_fill (source) | 0.28 | 0.29 | 0.28 | 66.9 | 736.0 | 24.5 | 14 | 50 | 0.69 | 0.95 | 0.82 |
| | **gift_bar_fill** | 0.24 | 0.31 | 0.25 | 3.5 | 12.0 | 10.0 | 24 | 49 | 0.66 | 0.98 | 0.0 |
| today | x1/slot_frame_gold (source) | 0.95 | 0.99 | 0.98 | 0.0 | 0.0 | 0.0 | 40 | 51 | 0.0 | 1.0 | 0.09 |
| | **gift_cal_today** | 0.78 | 0.81 | 0.81 | 0.4 | 3.0 | 0.0 | 37 | 45 | 0.17 | 1.0 | 0.0 |

Thin objects (ribbon 22 high, fill/track 20 high): the interior is only a few px, so grain/noise there measure the bevel
gradient, not texture; the originals score higher than the new ones for the same reason.

## Verdicts

| frame | PNGs (out/) | verdict | why |
|---|---|---|---|
| 1 reward card | gift_card, gift_card_on, gift_card_done | PASS | panel_plain double rim kept (outline V 0.51 vs 0.50, hue 210–211 vs 208–211), flat inner (grain 1.2 vs 0, invisible), 4 small diamond corners like title_plate; gold/grey states via the artist's own pairs |
| 2 card label plate | gift_card_label, _on, _done | PASS | title_plate shape and diamonds, outline 0.59 vs 0.63, grain 3.4 vs 3.5, no gloss |
| 5 header ribbon | gift_label_gold, gift_label_blue | PASS | tab_active gold (hue 40–45 vs 39–47, outline 0.56 vs 0.54) as swallow-tail ribbon with fold tabs; blue = tab_active→tab map; one small top-left highlight dot like tab_active's |
| 3 Nạp đầu column | gift_column_red | PASS | gold rim (orange-brown outline 0.55) + flat red inner (S 0.81, btn_red 0.73) with 4 small gold cloud curls; grain 1.2; red is a little stronger than btn_red but flat, no plastic shine |
| 3 price plate | gift_price_tab | PASS | title_plate shape in gold, outline 0.54 (tab_active 0.54) with hue pulled to orange-brown (first pass read olive), lemon rim pulled to 39–51 |
| 4 pack card | iap_card, iap_card_hot, iap_card_off | PASS | panel_dialog_white shape (blue header band for "Gói N") + corner diamonds, outline 0.50 vs 0.50; hot/off via colour maps |
| 4 HOT tag | iap_ribbon | PASS | btn_red colours (hue 0–1 vs 2, S 0.73 = 0.73, outline 0.32 vs 0.25), V-notch on the right (not mirrored on purpose) |
| 4 bonus tag | iap_bonus | PASS | tab_active gold capsule, outline 0.47 vs 0.54, grain 3.5 vs 2.7 |
| 6 giftcode row | gift_row, gift_row_dim | PASS (2nd try) | try 1 (from list_row_bg) lost the blue and vanished on the panel (review/rejected/gift_row_try1.png); try 2 from input_bg: outline 0.86 vs 0.83, sky-blue body S 0.25 (list_row_bg 0.26) |
| 6 input box | gift_input | PASS | input_bg outline 0.83 = 0.83, field S 0.15 vs 0.16, inner top shadow line |
| 7 calendar cell | gift_cal_cell, gift_cal_missed | PASS (2nd try) | try 1 had an almost invisible rim (rejected/gift_cal_cell_try1.png); try 2 outline 0.81 (row_card 0.85), flat face |
| 7 calendar today | gift_cal_today | PASS | slot_frame_gold rim kept, cream face (S 0.17), outline 0.81, grain 0.4; the LUT version of try 1 is in rejected/ |
| 8 bar track | gift_bar_track | PASS | slider_trough: gold rim + navy (V_med 0.36 = 0.36, outline 0.33 vs 0.34) |
| 8 bar fill | gift_bar_fill | PASS | slider_fill gold capsule (hue 24–49 vs 14–50, outline 0.31 vs 0.29) |

No frame needed the ui/x1 kitbash fallback. No text, no fake detail, no grain; no near-black lines (darkest outlines are
the navy track rim and the red tag, both as dark as their sources).

Sheets: `review/<frame>.png` (source 3× | new at drawn size 3× | old AI asset | 9-sliced at real drawn sizes on the dark
game background + numbers), `review/all.png` (everything next to its source), `review/usage-*.png` (mock windows with the
game font, illustrations and ui/x1 buttons at real sizes), `review/metrics.json`.

## Gift icon (added 05/12): ui/gift_ic_tri_an.png

Source: the gift box inside `ui/x1/icon_quick_first_charge.png` (64×64, original import 326978e0), cropped (10,6)-(54,58)
with a little of its red disc, ×15 on magenta (`scripts/prep_icon.py`, prompt `prompts/icon_fc.txt`: redraw only the box,
remove the disc, same artist). Two runs (icon_fc_a, icon_fc_b) + one alternative from item icon `items/i22` (Christmas
gift box, holly → bow). Post-process `scripts/icon.py`: key with unmixing, crop, fit 128×128 bottom-centred (3 px margin),
outline hue fix + dark-red outline. Picked **icon_fc_b** (slightly bigger bow, reads better at 36 units); installed over
`games/Assets/GameAssets/ui/gift_ic_tri_an.png` (128×128 RGBA, .meta untouched).

| png | outline_V_min | outline_V_med | dark5_V | grain_lap_med | hue_p10 | hue_p90 | S_med | V_med |
|---|---|---|---|---|---|---|---|---|
| x1/icon_quick_first_charge box crop (2×, source) | 0.31 | 0.69 | 0.37 | 60.6 | 6 | 41 | 0.85 | 0.85 |
| **gift_ic_tri_an (new, 128)** | 0.27 | 0.74 | 0.35 | 15.6 | 3 | 50 | 0.88 | 0.96 |
| old AI gift_ic_tri_an (128) | 0.31 | 0.45 | 0.37 | 21.4 | −5 | 40 | 0.72 | 0.86 |
| icon_i22 (rejected) at 36 | 0.00 | 0.32 | 0.13 | – | 0 | 52 | 0.99 | 0.80 |

Verdict **PASS**: same box as the original (three-quarter cube, red faces, gold bands, two-loop bow with a round knot),
thin dark-red outlines (darkest 0.27, never black), flat faces with one gradient each, no grain, no heart/sparkles.
Rejected: icon_i22 (review/rejected/icon_i22.png): Codex kept the item icon's near-black sticker outline (V 0.0–0.13) and
skewed the cube. Old AI icon tells: thick uniform dark-brown sticker outline (outline V_med 0.45 all round), pastel
airbrushed red, a pink heart on the knot.

Sheets: `review/icon.png` (source, the three candidates at 36 units ×3, and a tab mock next to the other tab icons),
in-game: `captures/evidence-welfare-0512/icon/{land,port}/hud-welfare-{online,giftcode}.png`, tab crops
`captures/evidence-welfare-0512/icon/tabs-land-crop.png` (1.5×) and `tabs-port-crop.png`.

gift_ic_diem_danh / gift_ic_ma_qua (not redrawn): both look AI, same hand as the old gift icon: thick uniform dark-brown
sticker outline around the whole shape (outline V_med 0.62/0.60 with V_min 0.35–0.38, the same ring on every edge),
soft airbrushed pastel shading (cream calendar, pink ticket with an inner glow), rounded "emoji" proportions. Next to the
new box they now look softer and blurrier than the x1 set.
