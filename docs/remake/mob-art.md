# Ảnh quái: style của game và cách vẽ quái mới

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Viết 05/12 sau khi đọc hết 86 loại quái (172 tấm ảnh + 172 file `.fx` trong `games/Assets/GameAssets/mobs`). Mục đích:
vẽ quái mới bằng AI cho M16, M17 và các map sau mà nhìn như cùng một người vẽ với quái gốc. Cách vẽ map ở
[map-art.md](map-art.md); quái **không** cùng style với map (mục 2).

Công cụ: [design/mob-art/mob_sheets.py](../../design/mob-art/mob_sheets.py) (`contact`, `strip`, `stats`, `groups`, `fx`).

## 1. Một loại quái gồm những gì

Định dạng `.fx` ở [06-map-mobs](../app/events/06-map-mobs.md#ảnh-quái), cách vẽ trên map ở
[map-entities](../app/map-entities.md#quái-sqkf-sqkg), trong trận ở [battle-fighters](../app/battle-fighters.md).

| Tấm | File | Dùng ở đâu |
|---|---|---|
| Tấm trận | `n.png` + `(n+9).fx.bytes`, `n = 100000 + 10 × loại` | Màn đánh, icon (khung đầu của động tác 0) |
| Tấm đi bộ | `(n+8).png` + `(n+8).fx.bytes` | Trên bản đồ, đi qua lại trên đường của ô sinh |

**Tấm trận**: 64 tấm có 5 động tác, 21 tấm có 8, một tấm có 6. Mỗi bước là đúng **một khung vẽ nguyên dáng** (779/781
bước có 1 mảnh): game không ghép bộ phận, mỗi tư thế là một bức vẽ riêng.

| Động tác | Số bước (phổ biến) | Nhịp 40 ms | Nội dung |
|---:|---|---|---|
| 0 đứng | 2 (58 tấm) hay 3 (28 tấm) | 16 hay 28, lặp `{0×7, 1×7, 2×7, 1×7}` | Thở: cùng dáng, ngực/đầu nhích 1–3 px, đổi nhẹ mắt, tai, đuôi |
| 1 vung đòn | 2 (50) hay 4 (22) | 8 | Dáng đánh, **hiệu ứng vẽ luôn trong khung**: vệt chém hình cung, tia lửa, vệt tốc độ, cùng màu với quái |
| 2 lao tới | 1 (62) | 1 | Dáng chạy xổ tới, người nghiêng về trước, có vệt gió |
| 3 trúng đòn | 1 | 8 | Mặt đau kiểu truyện tranh: mắt `><` hay tròn xoe, miệng há |
| 4 ngã | 1 | 12, nháy `{0, −1, …}` | Thường là khung đứng hay khung đau, game nháy ẩn hiện rồi biến mất |
| 5–7 (21 tấm) | 1–4 | 3–6 | Hiệu ứng riêng của đòn (chớp sáng, lưỡi liềm sáng), không có thân quái; game gốc vẽ ở đâu: còn mở. Remake (18/12): 5 bay từ quái tới người chơi, 6 nổ ở người chơi ([battle-fighters](../app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6)) |

**Tấm đi bộ**: 2 động tác giống nhau, thường 24 bước (35 tấm), 20–23 hay ít nhất 12 bước, ~2 nhịp mỗi bước (vòng 50 nhịp =
2 giây). Thân gần như giữ nguyên, chân bước, thân nhún 1–3 px. Neo trên-trái (0), tấm trận neo đáy-trái (36).

**Quy ước chung** (đo trên cả 86 tấm):

- **Vẽ ở cỡ ×2**: game chia 2 khi vẽ (`sqdx.c` = 2). Hình đứng cao 82–304 px trên tấm (trung vị 158), tức 41–152 đơn vị
  game; ô đất là 48 đơn vị. Quái thường cao 1,5–3,5 ô; boss và quái lớn tới 6 ô.
- **Nhìn sang trái**, 3/4, về phía người chơi. Đi sang phải thì game lật hình (cờ 2 của `sqdx.a`). Không vẽ hai hướng.
- **Bóng dưới chân vẽ luôn trong khung**: elip dẹt **đặc** (alpha trung vị 254, chỉ mép khử răng cưa), cao 8–14 px, màu
  trung vị (35, 18, 28), V ≈ 0,13; có tấm đen hẳn, vài tấm xám hay ngả màu quái. Chân đứng ở giữa elip. (Đo lại 05/12 trên
  3 hàng đáy của 85 tấm; số "alpha 83" ghi lúc đầu là đo nhầm điểm mép.)
- Viền mềm (khử răng cưa): 4–18 % điểm ảnh có alpha giữa 20 và 230, không có viền cứng 1 px.

## 2. Style

Ảnh tổng hợp: chạy `mob_sheets.py contact <thư mục>` (3 tấm, 30 quái mỗi tấm).

**Dáng chibi dễ thương nhưng "dữ"**:

- Thú: đầu to (35–50 % chiều cao), mắt to có điểm sáng trắng, lông mày nhíu, má hồng. Thú bốn chân dáng thấp dài (rộng ≈ 2×
  cao: báo, hổ, cáo, sói). Chim béo tròn, chân ngắn.
- Người (sơn tặc, tướng, nữ kiếm sĩ): 2–2,5 đầu, tóc to nhọn nhiều mảng, mặt kiểu anime (mắt to, có vết sẹo, vạch đỏ trên mặt),
  vũ khí **to quá cỡ** (kiếm, đao, gậy dài bằng nửa người, lưỡi xanh ngọc hay tím có hoa văn, chuôi vàng).
- Quái "yêu": thú mặc giáp, cầm vũ khí, đứng hai chân (dê, thỏ, cáo, tê giác, gấu cầm kiếm).

**Nét và màu** (số đo `mob_sheets.py stats`):

| Thứ | Quái gốc | Ghi chú |
|---|---|---|
| Viền ngoài | Dày **không đều** (tấm ×2): giữa 2 px, mặt sáng trái/trên mảnh (20–35 % chỉ 1 px), lưng/bụng 3–4 px; **có màu**: màu thân đậm lại, rất bão hoà (S trung vị 0,83), V 0,28–0,53 (trung vị 0,40) | Gà vàng viền nâu cam, cáo cam viền nâu đỏ. Chỉ quái màu đen/xám mới viền đen |
| Nét trong | Mảnh hơn viền ngoài (1,5–2 px), đầu nét thon | Nếp lông, khớp, chi tiết giáp |
| Màu thân | V trung vị 0,69, S trung vị 0,54 (p25–p75: V 0,56–0,83, S 0,43–0,71) | Sáng, tươi, không xỉn |
| Đổ bóng | 2–3 tông, chuyển **mềm** (có gradient), không phải mảng phẳng như map | 832–1866 màu (5 bit) mỗi hình, trung vị 1425 |
| Điểm sáng | Đốm trắng bầu dục kiểu "bóng nhựa" trên đầu, má, giáp, mắt | Rất đặc trưng: thiếu nó là lệch style |
| Vùng tối | 5–15 % thân có V < 0,25 (trung vị 9 %) | Đồng tử, khe miệng, nếp sâu |
| Hiệu ứng đòn | Vệt cung trong suốt dần, sao lấp lánh nhỏ, vệt tốc độ | Cùng gam với vũ khí hay thân |

**Cách tô của nhân vật cũ** (soi ×9, 31/12): bóng đổi sắc chứ không chỉ tối đi (vàng → cam, đỏ → đỏ thẫm, lục → lục rừng, da → cam gạch); mỗi mảng bốn
bậc: màu chính, bóng chuyển mềm, phía sáng, 1–2 vệt sáng có hình theo chất liệu; mắt hình nêm bị mí xếch cắt ngang; một bộ phận phóng to quá cỡ.
So bằng `colour_check.py`: phần mảng phẳng quái gốc 0,14–0,36, bộ M34 lượt tô phẳng 0,62–0,94. Chi tiết và prompt: skill
[mob-art](../../.claude/skills/mob-art/SKILL.md).

**Mảng đậm.** Khoảng một phần ba thân là mảng đậm, liền khối (chân tay phía xa, bụng dưới, sau tóc, nửa dưới đuôi), màu đậm nhưng vẫn rực, nằm sát mảng
sáng. Cột `mảng đậm` / `rất đậm` của `colour_check.py` đo phần này theo từng họ màu, không tính nét.

**Hoa văn trên thân.** Chỗ thân trống có một dấu lớn cùng màu thân nhưng đậm hoặc nhạt hơn một nấc (Heo Mọi: vòng âm dương ở lưng), lặp lại 1–2 dấu nhỏ ở
chân, đuôi, trán. Khối prompt: `design/mob-art/prompts/hoa_van_goc.txt`, ảnh mẫu `ref_goc_hoa_van.png`.

**So với map** ([map-art.md](map-art.md)): map là Flash vector phẳng, viền mảnh, không gradient. Quái láng hơn: gradient mềm, đốm
sáng bóng, viền dày có màu. Đừng dùng prompt "flat, no gradient" của map cho quái.

**Game gốc làm nhiều loại từ một hình**: 14 nhóm, 35 tấm cùng bóng hình (trùng > 90 %), chỉ đổi màu (`mob_sheets.py groups`):
phượng đỏ/tím/lam (30–32), cáo cam/lam/hồng (35–37), báo (44–46, 60 báo đen), hổ (56–58), rắn (53–55), dê (40–41), lợn rừng
(5, 11), khỉ lửa (9, 15). Ba tấm boss là bản sao y của quái thường (105 = 70, 106 = 69, 107 = 72). Vẽ quái mới cũng nên
vậy: một bức vẽ tốt, rồi 2–3 bản đổi màu cho các cấp khác nhau trong cùng map.

## 3. Vẽ quái mới bằng AI (bộ M17 Mẫu Sơn: 7 loại, 05/12)

Công cụ ở `design/mob-art/`: [mob_job.py](../../design/mob-art/mob_job.py) (quy trình một con từ đầu tới tấm),
[mob_build.py](../../design/mob-art/mob_build.py) (lưới, cắt, bóng, viền, xếp tấm, ghi `.fx`, đo),
[preview.py](../../design/mob-art/preview.py) (bảng chỗ đứng, bảng chân, ảnh động theo nhịp),
[mirror_check.sh](../../design/mob-art/mirror_check.sh) (xem trong Unity). Mỗi bộ map một file tả ở `ai/<map>.py`
([ai/m17.py](../../design/mob-art/ai/m17.py): số tấm, khuôn, tên, tả tiếng Anh cho Codex, màu vệt chém); mỗi con một thư mục
`ai/<key>/` (ảnh vào, prompt, ảnh Codex đã chọn `codex_battle.png` / `codex_walk.png`, `out/`, `check/`).

| Tấm | Quái | Khuôn | Ghi chú |
|---|---|---|---|
| 102000 | Khỉ Đá Mẫu Sơn | dê cầm khiên 100400 | con đầu, dựng bằng `ai/khi_da/build.py`; 06/12 dựng lại bằng `mob_build` hiện tại (nét theo hướng sáng, màu dịu, chân ngang khuôn) với `ell_grow=(1, 0, 0)` để không mẻ chùy |
| 102010 | Sơn Dương Mù Sương | cáo 100350 | khung vung của cáo gốc bị cắt mép phải (khung (0,0,172,148), dx 40): bản mới chép y, không phải lỗi |
| 102020 | Báo Gấm Mẫu Sơn | báo 100440 | thay Sơn Dương Tuyết (bản đổi màu, bỏ theo ý người dùng 05/12) |
| 102030 | Họa Mi Đào | Gà Điên 100000 | |
| 102040 | Rắn Lục Sương | rắn 100520 | vùng tối 18–19 % → `lift_darks` k 0,6 (rắn gốc 12–15 %) |
| 102050 | Heo Rừng Hồi | Heo Mọi 100010 | ít màu (~900) như Heo Mọi |
| 102060 | Gấu Ngựa Mẫu Sơn | gấu cầm kiếm 100290 | khuôn có 3108 màu → trần màu theo khuôn |

Bộ M16 Thiên Môn ([ai/m16.py](../../design/mob-art/ai/m16.py), tổng quan `ai/m16_tong.png`; M17: `ai/m17_tong.png`), vẽ sau
khi có màu dịu (`SOFT_S`) và viền theo hướng sáng (`outline_lit`):

| Tấm | Quái | Khuôn | Ghi chú |
|---|---|---|---|
| 102070 | Tiên Hạc | 100210 | nhiều màu (~3000) vì chuyển màu mịn, hạt ≈ khuôn |
| 102080 | Hồ Tiên Kiếm | 100380 | kiếm ngọc: tone giữa hai lưới dùng `v_mul`, không gamma (gamma 2,16 làm kiếm tối) |
| 102090 | Ngọc Thố Thiên Tướng | 100490 | tai Codex rải điểm (hạt 8,4) → `smooth_flat` |
| 102100 | Đào Tiên Tinh | 100050 | fill V 0,84 vài khung (trần 0,83), mép sáng như ếch khuôn |
| 102110 | Kỳ Lân Lửa | 100560 | |
| 102120 | Ngọc Sư Gác Cổng | 101010 | thư mục `ai/thach_su`; 3000–4800 màu, hạt ≈ khuôn |
| 102130 | Thiên Đăng Yêu | 100230 | dơi: bước lao 4 con một ô (vệt bóng) → khung từng con tách bằng `sub_frame`, bóng nhiều elip |

Các bước cho một con (`python3 mob_job.py <lệnh> <bộ> <key>`, Python là `/usr/bin/python3`):

1. **Chọn quái khuôn cùng dáng** (bốn chân, chim, người hay thú đứng cầm vũ khí, rắn…). Mọi dáng, chỗ đứng, nhịp, số bước của
   quái mới lấy theo khuôn. Khuôn 8 động tác: vẽ thêm ô hiệu ứng (`ai/roam_fx.py`, [boss lang thang](#boss-lang-thang-vẽ-lại-1812)).
2. **Dáng đứng** (`stand` → Codex → `standcut`): vào là dáng đứng của khuôn ×3 trên magenta, prompt
   [prompts/stand.txt](../../design/mob-art/prompts/stand.txt) + tả con mới. `standcut` cắt ra `stand.png`, đo màu, ghi
   `tone.json` (`adjust_for`: S thân > 0,52 nhân về `SOFT_S` = 0,48; V thân < 0,56 gamma về 0,58; V thân > 0,83 nhân vùng
   sáng về 0,80, giữ nét tối và đốm bóng trắng; dải 2 px sát nền chỉ hạ S nửa mức để viền giữ màu đậm như gốc, S 0,7–0,85).
   Trước đích S là 0,66 (trần khoảng gốc): bộ M16 ra S 0,66–0,70, người dùng 05/12 thấy "màu chưa ok, cho nhẹ nhàng hơn";
   0,48 = dưới trung vị gốc 0,54 một chút. 06/12: Sơn Dương, Họa Mi, Rắn Lục, Heo Hồi (cắt trước khi có `SOFT_S`) và Khỉ
   Đá còn S 0,63–0,67 cạnh các con 0,48 cùng map: đã chạy lại `standcut` + `build`; đổi đích thì làm lại cả bộ. Codex hay ra mắt nhỏ, chi tiết vụn: prompt đã đòi mắt to tròn, ít mảng to, đốm bóng to,
   viền có màu. **Tả màu rõ ràng** (đậm, tươi; `standcut` tự làm dịu sau): lần đầu bộ M16 tả "trắng mây, đá trắng ngà" cho hợp cõi trời thì 5/7 con ra thân
   trắng nhạt (V ~0,94, S ~0,1), lệch style. Duyệt dáng đứng rồi mới làm tiếp.
3. **Các dáng còn lại trên MỘT lưới mỗi tấm** (`grids` → Codex): ô 0 = dáng đứng đã duyệt, các ô sau = khuôn ở dáng cần vẽ
   (`battle_plan`: mọi khung khác nhau của động tác 1–4; `walk_plan`: 8 dáng then chốt rải đều vòng đi của khuôn). Prompt
   [prompts/common.txt](../../design/mob-art/prompts/common.txt) + chữ cho từng ô (`ACTION_TEXT`; ô lao tới đòi mắt MỞ TO,
   chỉ ô đau mới nhắm "><"). Chạy 2 lần, chọn bản tốt, lưu `codex_battle.png` / `codex_walk.png`. Codex giữ bố cục ảnh
   vào, nên ô i của ảnh ra nằm đúng chỗ ô i × (rộng ra / rộng vào). **Trừ khi Codex đổi tỉ lệ khung** (Họa Mi đi bộ: vào
   660×666, ra 1100×1430 cả hai lần chạy): hình vẫn giữ tỉ lệ (phóng đều ~1,85) nhưng các ô giãn khác nhau theo hai trục; cắt
   theo từng trục làm quái bẹp còn 0,79. `cut` từ chối ảnh lệch tỉ lệ > 3 %; `build` tự nắn (`fix_aspect`: cỡ thật đo ở ô 0,
   đặt lại từng hình giữ tâm ngang và đáy tương đối trong ô) ra `codex_<lưới>_nan.png`. Ảnh Codex nhỏ hơn tấm (Gấu đi bộ
   0,80×) thì bị phóng to, mềm hơn: `cut` in cảnh báo.
   - **Lưới quá dài** (tỉ lệ ngoài 0,6–2,2): Codex chỉ vẽ khổ gần 3:2, cắt mất hàng cuối. `grids` chọn số cột cho tỉ lệ gần
     1,5 (dơi 100230: hộp lao tới 660 px, lưới 3 cột 2220×654 → Thiên Đăng trống 3 ô cả hai lần chạy).
   - **Khung ghép** (dơi 100230: bước lao tới đầu = 4 hình dơi 4, 5, 6, 7 cạnh nhau; ba bước sau là 5, 6, 7 đứng riêng):
     chỉ vẽ ô ghép (prompt đòi đủ 4 con, mỗi con một bóng); `battle_plan` đánh dấu ba bước đơn là `('sub', …)`, `build` tách
     từng con ra (`sub_frame`: dải cột từ giữa tâm con trước tới giữa tâm con sau) thành khung riêng, bước ghép trỏ 4 khung
     như tấm gốc (một khung 625 px rộng hơn tấm 512 px thì bị cắt mất con cuối). `base_shadow` vẽ mỗi dải bóng rời một elip.
   - **Lề ô theo khuôn** (`pad_for`): khung khuôn tràn khỏi hộp bao nhiêu thì lề bấy nhiêu + 16 (ít nhất 24). Cáo cần 66,
     rắn 62, gấu 116. Lề thiếu thì khuôn trong ô bị cắt và Codex vẽ con mới cũng bị cắt.
4. **Dựng** (`build <bộ> <key> [số tấm] [thư mục]`): cắt hai lưới, thở, khử chấm, nâng vùng tối, xếp tấm, ghi `.fx`, in
   bảng màu. Hậu kỳ mỗi ô (`mob_build.cut`):
   - bỏ magenta; **xoá bóng Codex** (`strip_shadow`, xem dưới); **lấp lỗ** (`fill_holes`); xanh chanh → xanh rêu;
   - thu về cỡ khuôn, khử viền, lấp lỗ lần hai; **chỉnh tông theo dáng đứng** (`tone_to_stand`: lưới trận đo ô 0, lưới đi đo trung vị các ô đi
     (ô 0 là dáng đứng Codex giữ nguyên, ô đi vẽ lại sáng hơn: Thiên Đăng V 0,85 so 0,80); kéo S/V thân về `stand.png`. Cần
     tối đi thì nhân vùng sáng (`v_mul`), không dùng gamma: gamma 2,16 làm V 0,5 → 0,22, kiếm ngọc Hồ Tiên thành đen, Đào Tiên
     đi bộ viền/lá tối sì);
   - **làm mịn lốm đốm** (`smooth_flat`, chỉ khi sạn `grain` > 4,7 = p90 gốc): trung vị 3×3 ở vùng phẳng, giữ nét (Ngọc Thố:
     tai, mặt rải điểm, sạn 8,4 → 3,4);
     **làm đậm viền ngoài theo hướng sáng** (`outline_lit(1.5, 3)`: sáng từ trên-trái, mặt trước và đỉnh 1,5 px, lưng và bụng
     3 px, V × 0,6, S × 1,25, S thấp nâng tới 0,6 (viền xám nâu Báo Gấm 0,51); viền từ lưới ra V 0,55–0,65, gốc 0,28–0,53); `adjust` không giảm S của điểm tối (viền giữ màu).
     Trước dùng `outline` đều 2 px: người dùng 05/12 thấy "AI vẽ là đậm hết", gốc thì "đôi khi mới có nét đậm". Đo bề dày
     viền ngoài theo từng hàng điểm: gốc giữa 2 px, 15–35 % chỉ 1 px; trái/trên giữa 2 px (20–35 % mảnh), phải giữa 3 px;
     Codex thô 40–60 % mảnh; sau `outline` đều chỉ 2–7 % mảnh (đậm khắp nơi); sau `outline_lit` 27–31 % mảnh, phải 3 px;
   - **khử chấm tối rời** (`despeck`, mảng tối < 40 px không dính thân) trước khi ghép bóng;
   - **vạch mặt đất** (`ground_lines`): trong dải từ 10 px trên bóng tới đáy bóng, điểm tối hay xám (V < 0,4; S < 0,4 và
     V < 0,7) mà cột chỉ dày ≤ 6 px → xoá; có xoá thì xoá luôn mẩu rời < 80 px nằm trọn trong dải (`loose_bits`). Báo Gấm đi
     bộ: Codex vẽ bóng rộng hơn, mép bóng thành vạch tím nâu nối các vòng sương. Cả hai chỉ xét trong bề ngang elip bóng:
     lần đầu không giới hạn thì xoá mất hai vệt lao dưới cùng của Heo Rừng Hồi (vệt kéo ra sau quá bóng);
     dải cao và bề dày vạch chỉnh theo từng con trong `ai/<map>.py` (`ground_up`, mặc định 10; `ground_thick`, mặc định 6):
     Báo Gấm 30 / 10 vì `outline_lit` chạy trước nên vạch đã dày thêm viền. Không xoá móc sương trắng theo màu: thử rồi,
     mất luôn đồng xu bạc ở chân trước; móc sương nhỏ ở mũi chân là sương tả trong desc;
   - **bóng**: elip đặc màu (35, 18, 28) theo chỗ và cỡ bóng của khung khuôn; dáng chạm đất thì dời cả hình cho đáy chân
     ngang đáy chân khuôn ở cùng bước (`base_feet`), không cao hơn tâm elip, không thấp hơn đáy bóng; bóng rời thân (lao
     tới) giữ chỗ của khuôn. Quái gốc (đo 06/12 bằng `feet_gap.gap`): dáng đứng trận chân chạm đúng đáy bóng (trung vị 0 px,
     47/76 tấm ≤ 1 px, p75 4), đi bộ trung vị 5 px (p25 1, p75 8). Trước 06/12 ghim đáy chân vào tâm elip: chân cao hơn khuôn
     3–7 px (Gấu Ngựa, Họa Mi, Tiên Hạc), trong game như đứng trên bóng (người dùng hỏi "quái có bay bay ko"); bản sửa đầu còn
     chừa 3 px bóng dưới chân: dáng đứng trận vẫn cao hơn gốc 3–6 px (Ngọc Sư, Ngọc Thố, Sơn Dương), bỏ 06/12. `feet_gap.py`
     đo khung mới với ngưỡng màu chặt (12, bóng mới đúng một màu): ngưỡng 45 của khung gốc đọc viền chân tối của Ngọc Sư là
     bóng. Tấm đi bộ vẽ 8 bước chính; `walk_plan` cho mỗi bước của khuôn dùng bước chính liền trước hay liền sau, cái nào
     bóng hình giống hơn (trước 06/12 luôn liền trước: Đào Tiên nhảy lên đỉnh muộn 2 bước);
   - bước thở của dáng đứng = nén nửa trên 2 px (`breathe`);
   - vùng tối > 17 % ở khung nào thì nâng mọi điểm V < 0,3 lên một hệ số chung cho cả hai tấm (`lift_darks`).
   - **khớp cả tấm** (`fit_sheet`, sau khi cắt, trước `lift_darks`): khung lệch nhẹ khoảng quái gốc thì một hệ số cho cả tấm
     (không nhấp nháy giữa các bước): thân V > 0,83 → nhân V vùng sáng về 0,82 (Đào Tiên 0,84); thân S < 0,40 → nhân S về
     0,42 (Báo Gấm 0,39); viền S < 0,60 → nhân S dải 2 px sát nền về 0,63 (Báo Gấm, Sơn Dương 0,58); vùng tối < 2 % →
     `deepen_darks` (Hồ Tiên đi bộ, k 0,5). Bỏ qua khung vệt chém (thân V cao hơn trung vị tấm > 0,04).
5. **Đóng tấm**: `.fx` chép của khuôn (động tác, hộp, neo, nhịp giữ nguyên), chỉ thay danh sách khung và `(khung, dx, dy)`;
   `write_fx` khớp từng byte với 172 tấm gốc (`mob_build.py roundtrip`). Đi bộ: bước i dùng dáng then chốt gần nhất phía trước.
6. **Kiểm** (bắt buộc, mục 3.1). **Không làm bản đổi màu** (người dùng 05/12: "ko lấy rework từ các con cũ"): con nào cũng
   vẽ mới; mượn dáng và nhịp của quái gốc thì được.
7. **Gắn vào game** (chỉ khi người dùng bảo): chép `n.png`, `(n+9).fx.bytes`, `(n+8).png`, `(n+8).fx.bytes` vào
   `games/Assets/GameAssets/mobs`, `npm run export:entities`, thêm `[[mob]]` (`sprite = n`) và `[[spawn]]` ở
   `game-server/data/world.toml`.

**Xoá bóng Codex** (`strip_shadow`, 1/4 đáy hình): Codex luôn vẽ một elip bóng của nó, màu khác nhau mỗi lần (xám đen trung
tính, xám ám hồng, hay nâu tía chép bóng khuôn). Luật:
- điểm tối (V < 0,3) hay còn ám magenta, nằm xa mọi điểm sáng quá 4 px → xoá (viền tối của bàn chân sát thân nên còn);
- `_shadow_kind` 'always' = xám trung tính tối (S < 0,12, V < 0,4) hay nâu tía đậm (sắc 0,85–0,965, S ≥ 0,45): xoá cả khi sát
  thân, **chỉ trong elip bóng của khuôn** (nới 1,3 rx + 6, ry + 3; toạ độ bóng khuôn là toạ độ hộp, cộng PAD). Ngoài elip,
  xám tối là tô bóng của chùy đá, giáp (Khỉ Đá) nên phải giữ;
- 'far' = tối ám hồng tím S thấp: không tính là sáng, xoá khi xa thân (móng xám xanh Sơn Dương có bóng đổ màu này);
- **bóng màu riêng của khuôn** (`shadow_colour`: chỉ khi bóng khuôn có màu rõ, S ≥ 0,15: 101010 ô liu (74, 72, 53), báo
  100440 (75, 64, 58)): Codex chép bóng đó, cao hơn elip của ta. Mảng cùng sắc (`_like_shadow`: hue ±0,08, S ±0,15, V ≤ 0,45)
  **liền khối ≥ 15 % diện tích elip** trong elip nới lên 3,5 ry và rộng ×1,5 (`LIKE_WIDE`) → xoá; rồi xoá mép (ít màu và tối, mờ xám, hồng tím tối,
  cùng sắc) trong 15 px quanh chỗ đã xoá. Khối nhỏ cùng sắc là đồ vật (đồng xu bạc Báo Gấm) nên giữ. Bóng xám trung tính
  (tấm đi bộ heo, cáo: (61, 59, 58)) không dùng luật này: thử thì ăn móng Sơn Dương và chân Heo.
Thiếu các luật này còn **hàng gạch xám đứt quãng quanh chân** và nét xám dưới bụng (Heo, Sơn Dương bản đầu).

**Lấp lỗ** (`fill_holes`): tấm trận gốc gần như không có lỗ trong suốt nhỏ trong thân (0–3 lỗ một tấm); bản Codex có hàng chục
(lông lốm đốm, sương tím bị tách nền cùng magenta). `outline()` tô viền quanh mỗi lỗ thành ô vuông tối có chấm sáng giữa.
Lấp lỗ < 6 px; lỗ tới 40 px nếu viền một sắc (lỗ thủng lông Gấu); khe thật giáp nhiều màu (lưỡi + nanh rắn, chân + bóng) giữ.

**Quái là người của một NPC** (quái tỷ thí 306–309, `ai/duel.py`, 06/12): dáng đứng bằng `mob_job.py npcstrip duel <key>`
(dải 4 ô: NPC đứng + chân dung NPC = là ai; khuôn tô xám = chỉ dáng, cỡ, mặt đất; ô trống) → Codex với
`prompts/npc_mob_stand.txt` (`strip_in.png` → `stand_out.png`) → `stripcut` → `standcut`; rồi `grids`/`build` như thường. Tuỳ
chọn mới trong SPECS (đều tắt mặc định, con cũ dựng lại khớp từng byte):
- `strip_key` `'magenta'|'green'`: nền dải (NPC đỏ thẫm / tím thì nền lục);
- `shadow_runs=(r, g, b)`: tìm elip bóng khuôn theo màu (±40) thay luật hai đầu tối: đao 100660, đại đao 101060 nằm ngang bóng
  kéo elip ra tận mũi đao / chọn nhầm elip nhỏ; tấm đi bộ thì vẽ hợp các elip (`union_shadow`) sau khung;
- `shadow_grow=(dx_trái, dx_phải)`: nới elip khuôn (vẽ thêm ngoài bề ngang cũ, `base_feet` không đổi) khi người mới đứng dạng
  chân rộng hơn bóng khuôn;
- `fill_v`: đích V thân riêng cho con mặc đồ đen (Hắc Sơn 0,45 như quái gốc tối 100750 / 100780) thay 0,58; `fit_s` /
  `fit_v=False` tắt nhân S / gamma của `fit_sheet` (Hàn Quang bạc trắng + tóc chàm: S × 1,28 làm tóc, bóng giáp tím; Hắc Sơn:
  gamma làm giáp đen thành xám);
- `ink_edges`: sau `outline_lit`, nối nét viền đứt (`rim_ink`: điểm sát nền còn sáng mà hai bên dọc mép có viền tối → màu viền)
  và mép nửa trong suốt lấy màu điểm đặc tối nhất kề bên (`fringe_ink`, V ≥ 0,22). Người dùng 06/12: AI nhận ra qua viền
  gợn / đứt; lưỡi kiếm bạc Hàn Quang thành nét gạch sau key + thu nhỏ;
- `sharpen=(r, %, ngưỡng)`, `sharpen_passes`: làm nét UnsharpMask từng tấm khi dáng đầu < 0,95 × độ nét khuôn, lặp tới khi
  đạt (tối đa `sharpen_passes`, mặc định 3); nền trong suốt tô màu viền kề (MinFilter) trước để không ra quầng sáng ngoài viền,
  bóng giữ nguyên màu, sạn > khuôn + 0,5 thì `smooth_flat`. Hắc Sơn để 2 lượt: 3 lượt nét 77 nhưng đoạn ngắn 7,2/1000 (gốc p90 6,2);
- `sat_coloured=(×S, S tối thiểu, (sắc từ, sắc tới))`: nhân S chỉ điểm đã có màu trong khoảng sắc, không đụng viền (V < 0,35);
- `full_key=(ô, …)`: ô lưới trận có vệt chém nửa trong suốt dùng key đầy đủ dù `key_edges`, rồi bỏ ám tím hồng (sắc
  270–335°): `key_tight` để vệt xám trắng Tàn Binh thành hồng cánh sen;
- `clean=(T, lượt)`: dọn nét giữ nguyên hình, khung, hộp, chân, bóng (`mob_build.clean_lines`, chạy SAU bước làm nét):
  tách bóng, `inner_specks` (chấm ≤ 8 điểm lệch trung vị 7×7 > 28 trong thân), `surface_blur` (trung bình nặng 1 − |ΔL| / T:
  sạn, tóc loang thành mảng đậm → nhạt mượt, nét giữ), `smooth_alpha` (bóng hình bo ở 4×, hết răng cưa), `reink` (viền ngoài vẽ
  lại theo màu thân phía trong, dày theo hướng sáng như `outline_lit`, liền một nét), `fringe_ink`; vùng vệt nửa trong suốt giữ
  điểm cũ. Duel: (36, 3); Hắc Sơn (44, 4) sau làm nét (1,5, 80, 4) 1 lượt. Làm nét sau khi dọn thì sạn và chấm tối quay lại
  (đoạn ngắn 12,5/1000);
- `stripcut` lấy tâm bóng Codex = tâm dải tối dài nhất ở 8 hàng đáy (min/max điểm tối bị chùy Hắc Sơn kéo lệch).

### Nét như người vẽ (`soft_ink`, `flat`; M34, 31/12)

Quái cấp thấp (Gà Điên, Heo Mọi, Sơn Tặc, Sói Xám) nhìn như tay người vẽ vì: mỗi mảng mang màu nét của chính nó (thân vàng viền nâu cam, bờm
hồng viền tím, ngà viền xám), nét chỗ dày chỗ mảnh và vuốt nhọn, nhiều nét trong bỏ lửng, mép viền chuyển mềm. Ba bước dựng cũ làm mất điều đó:

- `postfix.defringe` trộn màu thân vào từng điểm mép: viền liền của Codex thành đường chấm chấm;
- `outline_lit` tô đậm theo ngưỡng cứng sau khi thu nhỏ: mép viền thành bậc thang, màu gần đen (V ~0,25, gốc ~0,40);
- `clean_lines` + `sharpen`: viền một độ dày, mất nét trong mảnh.

`soft_ink: True` bỏ hai bước đầu, thay bằng `mob_build.colour_ink` chạy trên ảnh Codex trước khi thu nhỏ; `flat: (2, 22, 2)` thay `clean` và
`sharpen`. Quái mới dùng cặp này. Nét của bản vẽ sai (hình, vũ khí, vệt chém) thì vẫn phải vẽ lại bằng Codex.

### 3.1 Kiểm (màu, bóng, chỗ đứng, chân, chuyển động, trong game)

| Kiểm | Cách | Đạt |
|---|---|---|
| Màu từng khung | `build` in bảng `mob_build.report` (đích quanh p25–p75 của quái gốc; p10–p90 thật: viền V 0,17–0,79, thân V 0,46–0,93, S 0,23–0,87) | viền V 0,20–0,60 S ≥ 0,6; thân V 0,56–0,83 S 0,40–0,72; tối 2–18 %; 800 – max(2500, 1,1 × màu của khuôn); bóng alpha ≥ 200. Khung có vệt chém trắng lệch thân V/màu là bình thường. **Quái trắng** thân V ~0,9 S ~0,13 cũng bình thường: hổ trắng 100570 (0,80 / 0,0), người tuyết 101040 (0,98 / 0,28), hạc 101020 (0,92 / 0,39) |
| Nét | ảnh cạnh quái gốc cùng cỡ, phóng ×3 | viền có màu (không đen sì), nét trong mảnh, đốm bóng to, mắt to; không hạt, không viền lấm tấm magenta |
| Bề dày viền | quét từ nền vào, đếm điểm tối hơn nửa đường giữa nét và thân (trái, phải, trên; bỏ 15 % dưới vì bóng) | giữa 2 px, 15–35 % chỉ 1 px; bên phải (lưng) dày hơn bên trái/trên như gốc; không đều 3 px khắp nơi |
| Độ nét | đo mỗi tấm so khuôn: nét = trung bình 10 % gradient mạnh nhất trên điểm đặc (alpha ≥ 250: tấm đi bộ gốc là alpha 254), khử răng cưa = điểm alpha bán phần / điểm biên, sạn = \|L − mờ 1 px\| trên điểm phẳng | nét ≥ khuôn (05/12: bộ M17 đều đạt); sạn trong khoảng gốc p10–p90 0,75–4,7 (trung vị 2,7); ô 0 trong ảnh Codex giữ cỡ 1,00 (khác là Codex đổi tỉ lệ) |
| Chỗ đứng | `preview.py <out> <n> <khuôn> <ra>` → `board_battle.png`, `board_walk.png` (hàng trên khuôn, hàng dưới quái mới, khung tím = hộp, vạch đỏ = đáy hộp) | chân và bóng ngang khuôn ở mọi bước; không khung nào bị cắt (trừ chỗ khuôn tự bị cắt) |
| Chân | `feet.png` (cùng lệnh: 60 hàng đáy mọi khung ×2) | không gạch xám, chấm tối, ô vuông đốm quanh chân; móng còn nguyên; một elip bóng đặc |
| Chuyển động | `battle_<động tác>.gif`, `walk.gif` (nhịp 40 ms theo bảng nhịp) | không giật hình giữa các bước, đầu và giáp giữ y, chỉ chân và vũ khí đổi |
| Trong game | cả bộ: `mirror_set.py <ra> [khoá…]` (kèm Gà Điên, ghép `so_dung_*.png`, `so_lao_*.png`); một con: `mob_job.py build <bộ> <key> 100000 <thư mục>` rồi `mirror_check.sh <thư mục> <ra>`: tạm đè Gà Điên trong mirror, chụp `battle`, `battle-mobattack:2…14`, `battle-attack:6/14`, `world:M1`, rồi trả tấm gốc | đứng đúng mặt đất, bóng đậm như Heo Mọi và nhân vật, vệt chém hướng về người chơi, cỡ hợp với nhân vật |

Đổi `mob_build` thì dựng lại MỌI con làm bằng nó và so `feet.png` trước/sau: luật xoá bóng theo màu từng ăn mất chùy xám
của Khỉ Đá (mép dưới vào 1/4 đáy) và móng xám của Sơn Dương trước khi được khoanh vào elip.

### Sửa 17 quái map mới (21/12)

Lỗi của M16, M17, M30, M31, Luyện Ngục 5 và 6 (chân cụt, vạch đen dưới chân, viền hồng, mảng bị gặm) đều do bước cắt; bản Codex vẽ thì
lành. Cách cắt mới, bật riêng từng con trong SPECS nên con khác dựng lại không đổi:

| Khoá | Việc |
|---|---|
| `own_shadow='fit'` + `ai/<quái>/shadow_ells.json` | bóng mới đặt đúng chỗ Codex vẽ bóng. File đo bằng `shadow_arc.py`; bóng cũ gỡ bằng `flood_shadow` (loang theo màu bóng, không đụng quần, giày) |
| `matte` | tách nền chỉ gỡ 3 px sát nền: hồng, tím bên trong giữ nguyên (`key_matte`) |
| `hue=[(từ, tới, xoay, ×S, ×V)]` | đổi sắc theo khoảng độ. ×S từ 0,5 tới 1 = hạ rực, làm sau cùng và **không** tính vào `tone_to_stand` (không thì phép khớp màu bơm bù ×1,4) |
| `shadow_band`, `shadow_h`, `navy`, `bleed`, `more_pad`, `crumbs` | dải loang phía trên bóng, độ dày bóng, dải chàm Codex tô thừa, lấy lấn sang ô bên, nới lề, bỏ vụn quanh chân |
| `codex_<battle,walk>_ns.png` | tấm Codex đã tự xoá bóng (cùng bố cục). Có thì dùng tấm này; bóng lấy từ `shadow_ells.json`, ô ghi null thì lấy chỗ khác nhau giữa hai tấm (Sơn Dương) |

Bốn lỗi chỉ thấy khi phóng to 2–4 lần hoặc đo từng bước (bảng nhỏ không lộ), đã sửa trong công cụ:

- **Cả con nhảy lên xuống khi đi** (Mặt Tuồng 12 px, Hắc Viêm Ma 24 px): bóng quái gốc nằm yên một mức, nhưng mũi quạt, mũi kiếm che
  bóng bị đọc thành đáy bóng. Lưới đi bộ giờ lấy một mức chung (`cut(level=True)`).
- **Quần đen loang mảng tối** (Huyết Xích): bước tô lại bóng nhận cả chỗ tối của quần. Giờ chỉ tô ở các hàng thật có elip bóng.
- **Dáng đi bè ngang** (Phán Quan): Codex trả tấm lệch tỉ lệ khung; tấm `_ns` phải nắn cùng số đo với tấm gốc (`fix_aspect(paint=…)`,
  ra `codex_<which>_ns_nan.png`).
- **Bóng lúc hẹp lúc rộng khi đi** (Vệ Xích 104–208 px): chênh hai tấm dính bụi, lưỡi đao hoặc chỉ còn nửa bóng. Dùng số đo sẵn.

**Độ rực** (chủ game hỏi "có bị chói quá không"): đo chroma Lab. Bản gốc có p90 ≈ 61 (trung vị), 83 (cao); phần vừa sáng vừa rực (C > 70,
L > 45) trung vị 2 %, cao 24 %. Vệt chém tím chàm và xanh điện hay vượt, hạ bằng `hue`.

### Boss lang thang vẽ lại (18/12)

Chủ game cho vẽ lại hai boss lang thang, giữ cấp, máu, chỗ ra: **Chằn Tinh** thay Hổ Tinh (quái 286, tấm 102410/102418,
khuôn Hổ Tinh 100180, chằn tinh cầm rìu đồng) và **Hà Bá Tướng** thay Tam Đầu Ma Cẩu (quái 287, tấm 102420/102428, khuôn
100220, tướng đầu cá chép cầm đinh ba vàng). Cấu hình `ai/roam.py`; `python3 mob_job.py build roam <con>` rồi
`python3 ai/roam_fx.py apply <con>` (build chỉ ghi động tác 0–4, `apply` phải chạy sau mỗi lần build).

- **Đi bộ 16 dáng** (`walk16`): khuôn có 24 bước, 8 dáng then chốt nhìn giật. `mob_job.py grids2 roam <con>` dựng lưới thứ
  hai (ô 1 = dáng đứng, 8 ô = dáng khuôn ở bước 2, 4, 8, 10, 14, 16, 20, 22); Codex vẽ vào `codex_walk2.png`, `build` trộn
  với 8 dáng cũ thành 16. Chọn bản mà vũ khí theo đúng dáng cũ hai bên, không thì vũ khí nháy.
- **Ô hiệu ứng** (`ai/roam_fx.py`): `prep` dựng lưới 2×2 (dáng đứng + 3 khung hiệu ứng của khuôn tô xám, mỗi ô phóng riêng),
  `cut` cắt và thu về cỡ khung khuôn, `apply` xếp lại tấm và thêm động tác 5–7 của khuôn với khung mới. Bước vung chỉ có
  khung nổ (khuôn 100220: động tác 1 bước 3 chỉ là vòng bọt, thân quái biến mất) được thay bằng thân bước trước, vì vòng nổ
  giờ hiện ở người chơi ([quái ném](../app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6)).
- Sửa tay, cú chém: cho Codex sửa đè lưới đã chọn (`g_fix_*/prompt.txt`: chỉ nêu ô và chỗ cần sửa), giữ bản cũ
  `codex_battle_v1.png`.
- Production: bản sửa `mobs` của admin ghi cả tên quái, nên sau deploy phải đổi tên 286, 287 trong admin; hình theo
  `world.toml` (không nằm trong bản sửa).

## 4. Còn mở

- Động tác 5–7 (hiệu ứng riêng của 21 tấm): `sqea.v` vẽ ở đâu chưa giải. Remake tự vẽ từ 18/12: 5 bay tới người chơi, 6 nổ
  ([battle-fighters](../app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6)); khuôn có 8 động tác
  làm được từ 18/12 bằng `ai/roam_fx.py` (5 = hiệu ứng ném, 6 = nổ).
- Bộ M16 (102070–102130) và M17 (102000–102060) đã gắn vào game (mục 5), chưa chạy trên server thật / máy thật; cần deploy
  server + Game publish cùng lúc. Chưa có đồ rơi.
- Đi bộ 8 dáng then chốt (khuôn 12–24 bước): nhìn trong game ổn, chưa so ảnh động cạnh quái gốc trên máy thật.
- Gấu Ngựa: mép lông chân hơi lởm chởm vài sợi tối (Codex vẽ lông xù), ở cỡ game 1 px.

## 5. Gắn vào game (`design/mob-art/wire.py`, 05/12)

Người dùng chọn 05/12: cấp nội suy theo quái gốc, ~35 con mỗi map, hồi 15 s, chưa có đồ rơi, Ngọc Sư là quái to ít con.

| Map | Con (cấp, hệ, kiểu) | Số con |
|---|---|---|
| M16 Thiên Môn (mở cấp 150) | Tiên Hạc 150 Thủy nhanh, Đào Tiên Tinh 152 Lôi, Thiên Đăng Yêu 155 Hỏa nhanh, Ngọc Thố Thiên Tướng 158 Lôi, Hồ Tiên Kiếm 161 Thủy nhanh, Kỳ Lân Lửa 164 Hỏa trâu: 5 con mỗi loại; Ngọc Sư Gác Cổng 168 Lôi to: 3 con trên đảo có cổng | 33 |
| M17 Mẫu Sơn (mở cấp 170) | Họa Mi Đào 170 Lôi nhanh, Khỉ Đá 172 Hỏa, Rắn Lục Sương 175 Thủy nhanh, Sơn Dương 178 Lôi, Heo Rừng Hồi 181 Hỏa trâu, Báo Gấm 185 Lôi nhanh, Gấu Ngựa 190 Thủy trâu: 5 con mỗi loại | 35 |
| M30 Tuyết Lĩnh (mở cấp 190, 08/12) | Tuyết Hồ 192 Thủy nhanh, Băng Tước 194 Lôi nhanh, Sói Tuyết 196 Thủy, Tuyết Nhân 199 Lôi trâu, Băng Tinh 201 Thủy, Gấu Băng 204 Hỏa trâu: 4 con mỗi loại (ít đất phẳng); Hàn Binh Băng Giáp 207 Thủy to: 3 con trên đỉnh trước Băng Môn | 27 |
| M31 Hỏa Diệm Sơn (mở cấp 210, 08/12) | Hỏa Hồ 212 Hỏa nhanh, Nham Thạch Quái 214 Lôi trâu, Hỏa Nha 216 Hỏa nhanh, Xích Diệm Xà 219 Hỏa, Hắc Diệm Binh 221 Lôi, Dung Nham Tê 224 Hỏa trâu: 2 con mỗi loại, mỗi loại một mặt đất 12–17 cột; Hỏa Môn Vệ 227 Hỏa to: 3 con trên đỉnh trước Hỏa Môn | 15 |
| M33 Vạn Độc Trạch (mở cấp 230, 30/12) | Độc Thiềm 232 Thủy, Xích Hoàn Xà 234 Hỏa, Ngạc Đầm Lầy 236 Thủy trâu, Nấm Độc Yêu 239 Lôi, Độc Phong 241 Lôi nhanh, Cổ Độc Sư 244 Hỏa: 2 con mỗi loại; Nê Thủy Quái 247 Thủy to: 3 con trên đỉnh trước Độc Môn; boss Vạn Độc Xà Vương 248 Lôi (quái 346, ô sinh 820) | 16 |
| M34 Bích Hải Đảo (mở cấp 250, 30/12) | Hải Âu Tặc 252 Lôi nhanh, Rái Cá Xiên Cá 254 Thủy, Bạch Tuộc Mực 256 Thủy trâu, Sứa Điện 259 Lôi nhanh, Cá Nóc Gai 261 Hỏa, Sa Ngư Đao Khách 264 Hỏa trâu: 2 con mỗi loại; Dạ Xoa Long Cung 267 Lôi to: 3 con trên đỉnh trước cổng Long Cung; boss Ngư Long Vương 268 Thủy (quái 356, ô sinh 840) | 16 |
| M22 Luyện Ngục 5 Huyết Ngục (12/12) | Huyết Liên Yêu 160 Hỏa, Quỷ Mặt Tuồng 170 Lôi: 5 con mỗi loại; tướng Huyết Xích Ma Tướng 180 Hỏa: 6 con ở đáy | 16 |
| M23 Luyện Ngục 6 U Minh (12/12) | Ma Trơi 190 Thủy, Cốt Binh U Minh 200 Lôi: 5 con mỗi loại; tướng U Minh Phán Quan 210 Thủy: 6 con ở đáy | 16 |

M30 (08/12): tấm 102190–102250, boss Hàn Băng Long 102260 (`ai/m30.py`, `ai/m30_cel.py`; boss chép ảnh tay như Vệ Xích
Hóa Ma, không qua `wire.py`). `wire.py` có thêm `BLOCKS` (mỗi khối map một cặp dòng đánh dấu và id đầu: M30 quái 313–319,
ô sinh 697–723) và `AVOID` (ô NPC ± 2 cột không cho làn quái đi qua); khối M16/M17 ra y hệt từng byte.

M31 Hỏa Diệm Sơn (08/12): tấm 102270–102330, boss Hắc Viêm Ma 102340 (`ai/m31.py`; boss viết tay trong `world.toml` sau
khối wire như Hàn Băng Long). Khuôn: Hỏa Hồ cáo 100370, Nham Thạch Quái 101010 × 0,62 (như Tuyết Nhân), Hỏa Nha gà trống
sừng 100200, Xích Diệm Xà rắn hổ mang 100280, Hắc Diệm Binh kiếm khách 100640, Dung Nham Tê heo rừng 100160, Hỏa Môn Vệ
100480, boss `190750` = ma kiếm khách 100750 × 1,25 (`mob_sheets.SCALED`, như Vệ Xích Hóa Ma). Tuỳ chọn mới `soft_s` (đích
S thân riêng thay `SOFT_S`): đỏ cam ở 0,48 thành hồng cá hồi (cáo, rắn, người đá nhìn hồng phấn), bộ lửa dùng 0,60; con khác
không đặt nên không đổi. `wire.py` có thêm `ZONES` (M31: mỗi loại một mặt đất cho trước, chia đều thành `số con` làn cách
2 ô, hay `ô cách` thứ tư: Hỏa Hồ, Hỏa Nha cách 1 ô vì chừa NPC 185, 186 ± 2 cột chỉ còn 11 cột) và khối thứ ba trong `BLOCKS`
(quái 323–329, ô sinh 731–745, chèn sau boss Hàn Băng Long); khối M16/M17 và M30 ra y hệt từng byte. `AVOID` M31 = chỗ để
trống cho NPC theo README map cộng NPC thật 184–188 ± 2 cột.

M33 Vạn Độc Trạch (30/12, `ai/m33.py`): tấm 102440–102500, boss Vạn Độc Xà Vương 102510 (trận 102510, đi 102518; chép tay
như Hắc Viêm Ma, không qua `wire.py`). Khuôn: cóc 100050, rắn 100530, cá sấu 100100 (8 động tác, có ném), nấm 100130, ong
100230, thầy cúng 100730, quái bùn 100470 (8 động tác, có ném), boss `191050` (rắn to, `mob_sheets.SCALED`). Chủ game chọn
tô **mờ ba tông** (không bóng nhựa) sau lượt "màu AI": `STYLE` riêng trong `m33.py`, nên số "màu" của `report` dưới 800 ở mọi
con là do kiểu tô, không phải lỗi. Hai con ném có thêm động tác 5–7 bằng `ai/roam_fx.py` (`ngac_dam` quả nước độc + vỡ tung,
`ne_thuy_quai` cục bùn + bắn bùn); khuôn nấm 100130 có động tác 5 nhịp `[-1]` nên không cần. Sửa tay sau Codex, chạy lại được:
`nam_doc_yeu/fix_trail.py` (bóng thừa dưới vệt chém), `co_doc_su/walk_bottle.py` (bình thuốc bản đi bộ về đúng màu, chạy
trước build), `xa_vuong/fix_tail.py` (viền đỏ cam ở đuôi, đốm tím hồng ở mũi chĩa), `ngac_dam/fx_shadow.py` (bóng xám của
hiệu ứng thành elip đặc, chạy trước `roam_fx.py apply`), `ngac_dam/fix_pink.py` (điểm hồng mờ quanh quả nước độc, sau
`apply`), `ne_thuy_quai/fix_walk_shadow.py` (vẽ lại bóng đặc cho 8 bước đi) và `ne_thuy_quai/fix_pink.py`
(mép hồng của tia bùn, chạy sau `roam_fx.py apply`), `truc_diep_thanh/fix_bits.py` (mẩu đuôi rời ở bước đi cuối). Ô vung đòn
của Độc Phong lấy từ lượt Codex 2 (`run_battle2`), các ô khác từ lượt 1: `codex_battle.png` là ảnh đã ghép.
Tuỳ chọn mới của `mob_job.py`: `grid_tone` (bỏ đo tông theo lưới, dùng số cho sẵn: thân xám than của Xà Vương bị S × 1,33
đẩy sang chàm tím); `shadow_floor` (với `own_shadow='fit'`: màu bóng Codex phải tối hơn 40, ô khuôn không có bóng thì elip phải
nằm ở đáy hình; thiếu nó `fit_shadow` lấy mặt dưới thân than làm bóng và `lift_shadow` khoét thủng tay, đuôi Xà Vương). `wire.py` có `HIT_BANDS` (chính xác / né theo mốc 10 cấp của production: 231–240 là 3113 / 1318, 241–250
là 3248 / 1375); thiếu hai dòng này quái lấy mặc định 250 / −250. Chép khối quái sang `tests/measured-world.toml`
(test chuỗi nhiệm vụ đọc bản đó) thì né × 10/7 như mọi quái cũ trong bản đo (1204 → 1720).

M34 Bích Hải Đảo (30/12, `ai/m34.py`): tấm 102520–102580, boss Ngư Long Vương 102590 (trận 102590, đi 102598; chép tay
như Xà Vương). Khuôn: hải âu 100190, rái cá 100380, bạch tuộc 100470 (8 động tác, có ném), sứa 100230, cá nóc 100110, cá mập
búa 100290 (`scale=0.8`: khuôn gấu to hơn con canh), Dạ Xoa 100480, boss `191050`. Không con nào mang ốc, sò, sao biển, san hô
(chủ game chê trên map). Chủ game duyệt dáng đứng rồi bảo nhận xét màu và tô "như vẽ tay": nhận xét ở `ai/m34_review_mau.md`,
tô lại cả dáng đứng bằng `prompts/stand_tay.txt` (cách tô tay của skill icon-art: nét mực, hai tông phẳng, vàng đất, bảng màu
từng con ở `TAY`), rồi một lượt sửa có đích `prompts/stand_fix.txt` (`FIX`: viền đôi Sa Ngư, vệt bóng Sứa/Bạch Tuộc/Rái Cá,
sét giống nhau, cán giáo Dạ Xoa đâm trước váy, găng trắng của Long Vương thành tay rồng). Lưới trận / đi có câu `_HAND` để
mọi ô tô cùng kiểu. Tuỳ chọn mới: `white` (`mob_build.cap_white`: trắng tinh S < 0,08 nén về V cho trước, ngực Hải Âu, râu
Long Vương); `hue` dùng để kéo vàng chanh V 0,96–0,98 về vàng đất, đổi tay ném xanh ngọc của Bạch Tuộc (Codex lấy câu
"poison TEAL-GREEN" của `_NOVIOLET`) thành mực xanh than, vệt chém tím nhạt của Long Vương thành xanh nước; `ink_hue` cho Sa
Ngư (viền tô tay V 0,13). Số "màu" dưới 800 là do tô hai tông phẳng. Bạch Tuộc có động tác 5–7 bằng `ai/roam_fx.py`
(`bach_tuoc`: cục mực bay + mực bắn; chạy `apply` sau mỗi lần `build`). Cá Nóc: một đầu gai ám hồng ở khung bị đánh, kéo về kem bằng `hue`. Khăn Rái Cá hồng ở ô đứng, cam ở ô đánh, san hô ở lưới đi: tô
lại cả hai lưới Codex về đỏ gạch #C2473A. `shadow_fill` (`mob_build.close_shadow`): lấp đốm nền 1–2 điểm lọt ở mép bóng (Cá Nóc). `wire.py`: `ZONES[34]`, `GUARD` Dạ Xoa, `AVOID[34]` (NPC 195–199), `HIT_BANDS` 251–260
3383 / 1432, 261–270 3518 / 1489, khối quái 349–355, ô sinh 821–835. Chạy `--write` chỉ cho M34 (thu `WIRE`, `BLOCKS` về
M34 rồi gọi `main`) để không đụng ảnh và khối của map khác.

**Bản đang dùng của M34 là lượt tô lại 31/12** (đoạn trên là các lượt trước; `white`, `hue`, `soft_s` nay bị gỡ ở cuối `ai/m34.py`): chủ game
thấy hai tông phẳng "ko cách điệu như game cũ", chọn lối tô có mảng đậm và hoa văn trên thân (`prompts/to_mau_goc.txt`, `hoa_van_goc.txt`,
`luoi_goc.txt`). `raw_tone`: bản dựng giữ nguyên màu Codex; mọi lưới được kéo về cùng màu dáng đứng bằng `match_stand.py`. `shadow_out`:
`shadow_key.py` đo và xoá bóng Codex vẽ trước khi cắt, ghi số đo elip cho `cut`; lưỡi đao đè lên bóng (Ngư Long Vương, Sa Ngư chém) hay ô là dải nhiều hình
(Sứa Điện) thì ghi khoảng ngang ở `ai/<khoá>/shadow_span.json`. `walk_scale`: một hệ số cho cả lưới đi (Bạch Tuộc 0,95, Ngư Long 0,97), vì co từng
ô theo cao dáng làm đầu to nhỏ theo bước. Con to (Sa Ngư, Ngư Long) và lưới có dải nhiều hình (Sứa Điện trận): hình trong lưới nhỏ hơn cỡ trong
game nên nét bệt; tách lưới thành tấm 2×2 (ô 1 = dáng đứng, 3 dáng), Codex vẽ to rồi ghép về lưới gấp đôi.

**Bản đang dùng của M33 cũng là lượt tô lại 31/12**, cùng cách với M34 nhưng nhạt hơn (chủ game: "đừng đậm quá"; `prompts/to_mau_goc_nhe.txt`), boss
đổi từ xám than sang xanh lam. Các đường chỉnh màu cũ bị gỡ ở cuối `ai/m33.py`. Sau `build`: `doc_phong/fix_streak.py` (vệt gió ngả tím),
`truc_diep_thanh/fix_bits.py`; hai con ném chạy `python3 ai/roam_fx.py apply <khoá> ai/<khoá>/out <n>` rồi `fix_pink.py` (Nê Thủy Quái: bùn bay về màu cam
đất của bùn trên tay). `nam_doc_yeu/fix_trail.py`, `co_doc_su/walk_bottle.py`, `xa_vuong/fix_tail.py`, `ne_thuy_quai/fix_walk_shadow.py` thuộc bản cũ,
không chạy trên bản này. Hoa văn M34, M33 gần như con nào cũng xoắn ốc; chủ game dặn lần sau vẽ kiểu khác (bảng gợi ý trong skill mob-art). `shadow_out='rim'` chừa viền chân, đuôi nằm trên bóng; `shadow_span.json` nhận cả elip bốn số.

**Bản đang dùng của M31 là lượt tô lại 31/12**, cùng cách với M33 (`prompts/to_mau_goc_nhe.txt`): giữ dáng và mặt cũ, thêm mảng bóng đổi sắc, mỗi
con một kiểu hoa văn (lưỡi lửa, vân đá, vảy lông, quả trám, tia sét, yên lưng, nửa mặt trời trống đồng, vết cào). Hắc Diệm Binh về đúng thép đen, Hắc
Viêm Ma tím chàm, bỏ hàng đinh tán trên vàng. Các đường chỉnh màu cũ bị gỡ ở cuối `ai/m31.py`. Bước riêng từng con:
- Trước `build`: `hac_diem_binh/chinh_mau.py` (lưới trận, đi về màu dáng đứng; chạy một lần trên lưới Codex vừa trả).
- Sau mỗi lần `build`: `hoa_ho/fix_pink.py`, `dung_nham_te/fix_pink.py` (vệt gió ngả hồng ở khung lao tới); `hac_viem_ma/fix_vien.py` (chấm đinh còn sót trên viền mũ, mũi vệt kiếm ngả hồng).
- `shadow_span.json`: `shadow_key.py` tự đo hay ra bóng dày gần gấp đôi khi viền chân dính vào bóng; đo lại ở cột không dính thân rồi ghi elip bốn số.
  Số thứ năm là x chỗ lấy màu bóng, dùng khi mép trái elip bị lưỡi đao hay chân che (không có thì bóng cũ xoá sót, viền nâu quanh bóng mới).
- `cut` đổi elip theo hai tỉ lệ ngang và dọc riêng: lưới Codex trả về hay lệch tỉ lệ vài % so với lưới gửi đi, dùng chung một tỉ lệ thì bóng tụt xuống.
- Hắc Viêm Ma vẽ theo tấm 2×2: Codex trả hai tấm đi có tỉ lệ khác tấm gửi đi, kéo thẳng về cỡ cũ thì người bè ngang. Dán từng hình về đúng khung hình của
  tấm gửi đi rồi mới ghép.
- Xích Diệm Xà `more_pad=40, bleed=24`: đuôi mũi tên lửa thò sang khe giữa hai ô, bản trước bị xén cụt.

**Bản đang dùng của M30 cũng là lượt tô lại 31/12.** Tuyết Hồ, Sói Tuyết đổi màu và hoa văn như M31. Sáu con nhiều chi tiết (Băng Tinh, Hàn Binh, Tuyết Nhân,
Băng Tước, Gấu Băng, Hàn Băng Long) giữ nguyên hình, màu và mọi hoa văn của bản đầu, chỉ chỉnh cách tô (`prompts/giu_chi_tiet.txt`): thử đầu bỏ bớt hoa
văn thì chủ game chê đơn giản. Các đường chỉnh màu cũ bị gỡ ở cuối `ai/m30.py`. Bước riêng từng con:
- Trước `build`, một lần trên lưới Codex vừa trả: `tuyet_ho/chinh_mau.py` (lòng tai), `soi_tuyet/chinh_mau.py` (khăn đỏ ngả hồng bị tách nền ăn mất),
  `han_bang_long/chinh_mau.py` (ngọc tím ở chuôi đao).
- Sau mỗi lần `build`: `tuyet_ho/fix_rim.py`, `bang_tinh/fix_bong.py`, `gau_bang/fix_bong.py`, `tuyet_nhan/fix_bong.py` (bóng dưới chân), cuối cùng
  `hong.py m30` cho cả tám con (điểm mép còn ám hồng của nền).
- `shadow_span.json`: đáy elip nâng 3 px (Băng Tước, Gấu Băng: cả tấm trận; Hàn Băng Long: chỉ ô đứng, nâng ở ô chém thì mép dưới răng cưa) để chân chạm đáy bóng như khuôn (`feet_gap.py` ≤ 2).
- Hàn Binh, Tuyết Nhân (lưới trận) và Hàn Băng Long (cả hai lưới) vẽ theo tấm 2×2; Codex đổi tỉ lệ lưới của Tuyết Hồ nên phải kéo về tỉ lệ lưới gửi đi trước khi đo bóng.

**Bản đang dùng của M16 là lượt tô lại 01/01**, theo cách của M30. Tiên Hạc, Hồ Tiên Kiếm, Ngọc Thố, Kỳ Lân Lửa, Ngọc Sư Gác Cổng giữ nguyên hình và mọi hoa
văn, chỉ chỉnh cách tô; Đào Tiên Tinh thêm hoa đào với cánh rơi, Thiên Đăng Yêu thêm dải răng cưa trống đồng. Các đường chỉnh màu cũ bị gỡ ở cuối `ai/m16.py`.
- Trước `build`, một lần trên lưới Codex vừa trả: `ngoc_tho/chinh_mau.py` (lông ngả tím bị coi là nền, tai thành sọc), `dao_tien/chinh_mau.py` (thân ngả san
  hô), `thach_su/chinh_mau.py` (khăn lưng ngả hồng ở vài bước đi).
- Sau mỗi lần `build`: `ho_tien/fix_pink.py`, `ngoc_tho/fix_pink.py` (đuôi vệt chém ám hồng), `thien_dang/fix_rim.py` (viền má), `ky_lan/fix_vun.py` (gạch đỏ dưới
  vệt lửa), rồi `hong.py m16` và `vun.py m16` cho cả bảy con (điểm mép ám hồng; điểm đen sót và vụn rời quanh bóng).
- `shadow_ells.json` cũ của Tiên Hạc, Ngọc Thố bị xoá: file đó đè lên bóng đo mới và bôi đen khe giữa hai chân.
- `shadow_span.json`: ô là dải nhiều hình (Thiên Đăng bay đánh, 4 hình) ghi danh sách elip, mỗi hình một elip; chỉ đo một elip thì các hình sau giữ bóng đen của Codex.
- Kỳ Lân bản đầu có hai bước đi chóp đuôi xanh thò ra sau ngọn lửa: lưới gửi đi sai thì Codex chép cả lỗi, phải nói rõ ô nào sai và sai gì trong prompt.
- Ngọc Sư vẽ theo tấm 2×2, `shadow_h=20`.

**`wire.py --write` còn làm mất dữ liệu** (30/12): nó ghi lại ảnh của mọi quái 102000–102430 từ thư mục `out/` cũ trong
`design/` và viết lại khối `world.toml` của map khác, bỏ các dòng `accuracy`/`evasion` thêm tay; `npm run export:entities`
không có `captures/` thì xoá số đo của `MapEntities.json`. Chạy xong phải `git checkout` ảnh quái cũ, so khối `world.toml`
với bản trước và chỉ giữ phần mới.

Luyện Ngục 5, 6 (12/12, `ai/ln56.py`, dáng đứng `ai/ln56_stands.py`): 6 con vẽ mới, tấm 102350–102400, khuôn Quỷ Đèn
Lồng/Huyết Liên 100130, Mặt Tuồng 100660, Xích Ma Tướng 101010, Ma Trơi `190110` = 100110 × 1,3 (`mob_sheets.SCALED`, chủ
game muốn to hơn), Cốt Binh 100400, Phán Quan 100770. Dáng đứng vẽ lại cho màu lì (`prompts/stand_matte.txt`, chủ game "làm
cho màu nó ko AI"). Lưới Codex lần này sạch sẵn (sạn ~1,5) nên `clean` của M31 (36, 3) / (44, 4) làm nhoè: mất gân cánh
sen, nan quạt, nét mặt tuồng, râu xám nhoè vào áo tím (chủ game: "đừng làm cho nó mờ"). Bộ này dùng `CLEAN_LIGHT` (20, 1);
riêng Xích Ma Tướng (28, 2) vì xích và chùy sắt giữ ~2.700 màu ở (20, 1), soi 2× không mờ hơn. Độ đo `nét` không bắt được
kiểu nhoè này (viền mũ lấn át), phải đặt dáng đứng cạnh khung dựng mà soi. Phán Quan: `fit_v=False` (gamma 0,79 của
`fit_sheet` làm bạc râu, viền) và `shadow_runs=(45, 55, 39)` (chổi của khuôn 100770 thò dưới bóng nên luật hai đầu hàng
không thấy bóng: bước đi 0, 1, 10, 12 mất giày và lơ lửng). Lưới trận Xích Ma Tướng phải nhắc hai lần "chùy gai có ở mọi
ô", lần đầu Codex bỏ chùy từ ô 2. Gắn: `wire.py` khối thứ tư (quái 331–336, ô sinh 761–792, `LN_STATS` theo luật chỉ số
Luyện Ngục thay `stats()`), `LEFT_AT` 0 và `AVOID` bục tượng cổng (hàng 0–6, cột 0–7) vì map Luyện Ngục không có biển ở mép
trái, `ROWWISE`: map dọc nên cấp tăng từ trên xuống, tướng ở đáy. Worktree không có `captures/`, `node_modules` nên
`--write` dừng ở `npm run export:entities`: link tạm hai thư mục đó từ repo chính; export đọc lại lời NPC từ `captures/` và
đổi ngược "Kim" về "Lượng" trong `MapEntities.json`, nên trả file đó về (chỉ giữ MapEntityArt.asset).

Dáng đứng M31 qua ba bản (08/12). Bản 1 theo câu STYLE chung (skill art-style) bị chủ game chê "hơi AI": câu đó đòi "gold
filigree ... cloud swirls" nên Codex rải xoắn vàng khắp thân đá, giáp, mũ, thêm huy hiệu, đĩa hoa văn vô nghĩa; Hắc Viêm Ma
tối đục, khói tím mờ. Bản 2 dùng `STYLE` riêng của bộ (`ai/m31.py`, thay đoạn STYLE ở cả dáng đứng lẫn lưới qua
`mob_job.with_style`): ít mảng to, vàng chỉ là dải trơn ở mép thật, cấm huy hiệu, hoa văn, khói; được khen đúng hướng nhưng
"hơi trơn". Bản 3 (được duyệt) = bước mới `mob_job.py detail`: Codex sửa đè dáng đứng bản 2 (`stand_plain.png`, prompt
`prompts/stand_detail.txt` + `detail` của từng con), giữ hình, chỉ thêm lớp sáng thứ hai, dải vàng có một nét khắc hay một
hàng đinh tán, chất liệu riêng (túm lông, vết nứt dung nham, lông xếp lớp, đai vảy bụng, tấm giáp viền vàng). Codex vẽ bóng
xám ô liu nhạt dưới Nham Thạch, Hắc Diệm Binh (cắt nền ăn lỗ chỗ) nên hai con này tả thêm bóng đặc màu tối (`_SHADOW`).
Bảng so: `ai/m31_stands_v2.png`, `ai/m31_stands_v3.png` (`ai/m31_stands.py`).
Khung cắt từ bản 3: bóng dưới thanh kiếm thấp của Hắc Diệm Binh lỗ chỗ khi tìm bóng theo dải tối, nên `shadow_runs` nhận
thêm màu bóng của khuôn (100640 xám 98,98,98) rồi hợp bóng đi bộ; Hắc Viêm Ma thử màu khuôn (32,62,38) thì Codex để lại vệt
bóng dưới kiếm nên giữ `True` (bóng ba khung đứng mờ, khuất dưới kiếm). Ô 0 của lưới Codex (dáng đứng) được dán lại từ
`*_in.png` khi Codex vẽ lệch. `wire.py` có `PENDING`: tên thư mục trong đó mà chưa đủ 4 tệp `out/` thì bỏ qua làn, ảnh,
`[[mob]]`/`[[spawn]]` nhưng vẫn giữ mã quái và mã ô sinh; có `out/` rồi chạy lại `--write` là vào game, mã khác không đổi
(dùng khi Codex hết lượt giữa chừng; hiện để trống). Xem: `ai/m31_tong.png`, `ai/m31_dang_dung.png`, `ai/m31_xem/*.gif`
(`ai/m31_board.py`).

- Chỉ số: máu 4400 + 14·(cấp − 150), đánh 850 + 6·(cấp − 150), thủ 75 + (cấp − 150)/4 (khớp Ngưu Ma Thống Lĩnh 150,
  Heo Tinh 154, Thỏ Tím 167, Tê Giác Tinh 185, Thủy Linh 190); nhanh máu ×0,85 đánh ×1,25, trâu máu ×1,2 đánh ×0,8, to ×1,5
  cả hai và thủ +10. EXP theo cấp như mặc định `[battle]`. `[[mob]]` id 288–301, `[[spawn]]` id 628–695, nằm giữa hai dòng
  đánh dấu trong `world.toml`; chạy lại thì thay khối đó.
- Làn quái: map vẽ mới có lớp 3 toàn 1 nên quái không đi được. `wire.py` cắt mặt đất phẳng (cờ Ground, không thang, không
  dốc, chừa 8 cột mép trái) thành đoạn 6–10 ô cách nhau 2–3 ô như map gốc (`oooSooo`), chọn các đoạn xa nhau nhất, ô sinh
  là ô thứ 4; cấp thấp bên trái (chỗ vào map). Server `mob_lane` và client `MobLanes` đọc cùng lớp này; test
  `every_spawn_walks_a_lane_around_its_cell` kiểm mọi ô sinh.
- Ảnh: 4 tệp mỗi con vào `games/Assets/GameAssets/mobs/` với .meta như tấm gốc (GUID = md5 tên tệp), rồi
  `npm run export:entities` (MapEntityArt.asset thêm 28 tấm). `--write` tự chạy bước này và dừng nếu thiếu tấm: màn đánh
  (`FighterView`) và map đều tìm hình quái trong MapEntityArt.asset; 06/12 lần chép ảnh đầu quên bước này (mirror không lộ
  vì `mirror_check.sh` mượn số tấm 100000 của Gà Điên). `data/maps.json` là bản đồ của game gốc nên không thêm M16/M17:
  client chơi online lấy tên, cấp, tấm từ server.
- Vẽ lại map (`m16_ai.py` / `m17_ai.py` ghi lớp 3 toàn 1) thì chạy lại `wire.py --write` để có làn và ô sinh mới.
- Commit (06/12): `design/mob-art/` (không gồm `ai/*/check/`, `ai/*/run_*/`: `.gitignore`), skill, doc, tấm 102xxx + .meta,
  `M16.bin`/`M17.bin`, MapEntityArt.asset (chỉ các dòng `id: 102…`), và trong `world.toml` chỉ các đoạn `wire.py` ghi (khối
  giữa hai dòng đánh dấu + ghi chú map M16/M17): `world.toml` và `MapEntities.json` hay có việc chưa commit của người khác,
  nên stage từng đoạn (`git diff -U0` → chọn hunk → `git apply --cached --unidiff-zero`). Trước khi commit xoá thư mục chạy
  Codex, bản nháp bị loại và script dùng một lần.
