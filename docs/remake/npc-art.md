# NPC mới: M16 Thiên Môn và M17 Mẫu Sơn (110400–110470)

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Vẽ 05–06/12 cho chuỗi nhiệm vụ 63–80 (NPC 171–178 trong `game-server/data/world.toml`). **Chưa gắn vào game** (mục 5):
`REMAKE_NPCS` trong `src/cli/export-map-entities.ts` vẫn mượn tấm gốc.

**Bản 2 (06/12).** Bản 1 người dùng bỏ cả 8 ("vẽ lại nhân vật khác … nhìn rất AI", "ko dùng nhân vật cũ"): mỗi NPC bản 1 là
Codex sửa đè một NPC gốc nên mặt, dáng thừa hưởng nhân vật cũ (Bạch Vân giống ông lão 110320, Hàn Quang mặt Lê Viễn 110340), và
nét có dấu AI: râu tóc nhiều sợi, nếp nhăn, giáp vảy, thêu dày, nét vụn. Bản 1 đã xoá (06/12).
Bản 2: **mỗi NPC là nhân vật mới** (mặt, tóc, dáng, áo, đồ cầm riêng); NPC gốc chỉ làm **mẫu nét** trong
một dải ảnh, không bao giờ là ảnh bị sửa; NPC "khuôn" chỉ cho cỡ, đáy chân, nhịp thở, `.fx`.

Công cụ ở [design/npc-art/](../../design/npc-art/):

| Tệp | Việc |
|---|---|
| `npcs.py` | khai báo từng NPC: số tấm, khuôn (cỡ), `refs` (3 NPC gốc làm mẫu nét), tả tiếng Anh, bản Codex đã chọn (`pick`), cao `h` |
| `npc_art.py` | `stand` / `standcut` / `cands` (dáng đứng), `portrait` / `portraitcut` (chân dung), `build` (tấm + .fx + chân dung), `rebuild` (dựng lại từ bản Codex đã chọn), `report`, `roundtrip` |
| `lines.py` | mật độ nét trong (nét, đoạn, đoạn ngắn, biên gắt), `originals` = bảng 39 NPC gốc; `simplify` (bỏ nét vụn, chưa phải dùng) |
| `npc_check.py` | `board` (×3 cạnh khuôn + GIF thở), `lines` (×3 cạnh 3 NPC gốc, để xét nét), `contact`, `numbers` |
| `queue.sh`, `codex_run.sh`, `prompts/` | gọi Codex; một hàng chạy lần lượt, **hai hàng song song** (người dùng 06/12: "vẽ song song 2 nhân vật 1 lần") |
| `mirror_npc.py` | chụp trong bản sao Unity trên M16/M17 + hộp thoại, rồi trả bản sao như `games/` |
| `wire.py` | `.meta` + gắn vào game (`--write`, chưa chạy) |

Ảnh làm việc ở `design/npc-art/ai/<khoá>/`: `codex_stand.png`, `codex_portrait.png` (bản Codex đã chọn), `stand_hi.png`,
`portrait_hi.png`, `out/` (tấm, chân dung, .fx, .meta). `npc_art.py rebuild <khoá>` dựng lại `out/` từ hai ảnh Codex.
`run_*/`, `check/`, `ai/mirror*/` không vào git (`.gitignore`).

## 1. Định dạng NPC (đo 39 tấm gốc `games/Assets/GameAssets/npcs`)

Cách vẽ trên map và hộp thoại: [map-entities.md](../app/map-entities.md#npc-sqkv).

| Thứ | Gốc |
|---|---|
| Tệp | `n.png` (tấm trên bản đồ) + `(n+9).fx.bytes` + `(n+1).png` (chân dung hộp thoại); `n = 110000 + 10·k` |
| Tấm | ×2 (game chia 2), 2 khung xếp dọc, rộng tấm 128 / 256 / 512 |
| `.fx` | 1 động tác, 2 bước, neo 0 (trên-trái), nhịp 18 tick `{0×10, 1×8}`; định dạng như quái (`mob_sheets.parse`; `npc_art.py roundtrip` ghi lại 39 tấm khớp từng byte) |
| Thở | khung 1 = khung 0 nén dọc 1–3 px (đầu, vai hạ; chân giữ nguyên), rộng thêm 0–4 px; vẽ lại cả hình, không phải ghép |
| Hộp động tác | ≈ cỡ khung 0; đáy chân thấp hơn đáy hộp 0–10 px tuỳ tấm; tên căn giữa hộp, `A = jn.d + (48 − C)/2` |
| Bóng | không có (khác quái) |
| Chân dung | ~200 × 230, nửa người nhìn gần như thẳng, cắt thẳng ở đáy |
| Cỡ | lão nhân 138–172 px cao, tướng/lính 194–208, cô gái 154–174 |

Style (số đo `npc_art.py report` trên khung 0, `ai/numbers.txt`): viền ngoài đều ~3 px (tấm ×2; ít chỗ 1 px), màu thân đậm lại rất
bão hoà (S 0,67–1,0), V 0,07–0,15 với tướng giáp, 0,20–0,45 với dân thường; râu trắng viền xám (110020, 110320); tô 2–3 tông
mềm, chấm bóng trắng; sạn (grain) dáng đứng 0,3–7,7.

## 2. Tám NPC (bản 2)

Ba phe nhìn là nhận ra (cốt truyện: Vệ Xích thua ở Cổ Phong, chạy lên Thiên Môn cướp Thiên Ấn, trốn vào sương Mẫu Sơn):
Thiên Môn trắng-vàng-ngọc bích, phe Vệ Xích đỏ thẫm-đen, dân Mẫu Sơn chàm.

| NPC | Tấm | Khuôn (cỡ) | Mẫu nét | Bản chọn | Nhân vật |
|---|---|---|---|---|---|
| 171 Bạch Vân Tiên Ông | 110400 | 110120 | 110280, 110370, 110150 | stand1 | tiên ông cao gầy, tóc trắng thẳng dài, chòm râu dê trắng một mảng, mũ đạo vàng hạt ngọc, áo vàng nhạt cổ ngọc, quạt lông hạc |
| 172 Mạc Uy | 110410 | 110170 | 110270, 110280, 110340 | stand1 | không râu quai nón, ria ngắn, mũ vàng chóp lửa, giáp trắng viền vàng, vai mặt sư tử, váy ngọc, đại đao |
| 173 Hàn Quang | 110420 | 110340 | 110220, 110350, 110150 | stand1 | tướng trẻ, tóc đuôi ngựa cao xanh đen, vương miện bạc nhỏ, giáp bạc-lam, khăn quàng xanh trời bay, kiếm chúc xuống |
| 174 Lính Thiên Môn | 110430 | 110330 | 110230, 110360, 110180 | stand2 | mũ tròn trắng viền vàng núm ngọc, áo giáp trắng hình cổng vàng, tay áo và quần xanh ngọc, giáo cờ đuôi nheo xanh |
| 175 Già Làng Nông Thạch | 110440 | 110320 | 110120, 110370, 110060 | stand2 | ông già lùn, mập, mặt lo, búi tóc xám, râu dê xám, vòng cổ bạc to, áo chàm hai dải đỏ-vàng, tẩu thuốc, dép rơm |
| 176 Thợ Săn A Sương | 110450 | 110070 | 110040, 110290, 110310 | stand1 | tóc ngắn hai bím, khăn chàm buộc lệch, khuyên bạc, áo chàm dải đỏ, cung gỗ, ống tên |
| 177 Phó Tướng Hắc Sơn | 110460 | 110190 | 110200, 110100, 110090 | stand1 | to con, đầu cạo búi tóc đen, bịt mắt, râu lởm chởm (một mảng màu), giáp đen viền đỏ thẫm, chuỳ gai vác vai |
| 178 Tàn Binh Vệ Xích | 110470 | 110180 | 110300, 110350, 110230 | stand1 | lính gầy mệt, mũ tròn đỏ móp, băng đầu, tay trái treo băng, áo đỏ rách gấu, giáp đen nứt, chống cán giáo gãy |

Mẫu nét chọn khác vai với NPC mới (lão tiên không có ông già nào trong dải, tướng không có tướng râu 110170…) để Codex khỏi chép.
Bản bị loại ghi lý do trong `npcs.py` (`pick`). Số 110400–110470 chưa ai dùng (grep 06/12).

## 3. Cách vẽ (bản 2)

1. **Dáng đứng** (`npc_art.py stand <khoá>`): dải 4 ô 1680 × 1120 (3:2 như ảnh Codex ra) trên nền phẳng (magenta; xanh lá cho
   NPC đỏ thẫm, chàm): ô 1–3 là khung 0 của 3 NPC gốc `refs` ×3, cùng đất; ô 4 trống. Prompt
   [`prompts/stand.txt`](../../design/npc-art/prompts/stand.txt): vẽ MỘT nhân vật mới vào ô 4, "do NOT copy the face, hair, …
   of any reference, take only the ART STYLE", rồi tả nét gốc: ít nét, nét dài trơn, mảng kín; viền đậm đều màu tối của mảng;
   mặt đơn giản, không nếp nhăn; tóc râu lông là vài mảng to, tối đa 1–3 nét trong, không sợi; nếp áo 1–2 nét; giáp là bản to,
   không vảy, không hoa văn dày; tô 2–3 tông, một chấm bóng mềm. 2 bản mỗi NPC, lần lượt trong một hàng, hai hàng song song.
2. **Tách** (`standcut`): bỏ nền từ giữa ô 3 tới mép phải, giữ các mảng có tâm bên phải ranh ô 3/4 (Codex hay cho đao, cung chồm
   sang ô 3), lấp lỗ, thu về ×3 tấm: cao `h` (px tấm) trong `npcs.py` nếu có, không thì giữ cỡ Codex vẽ so với mẫu.
3. **Chân dung** (`portrait`): dải 4 ô, ô 1 = NPC mới, ô 2–3 = chân dung của 2 mẫu đầu ×2, ô 4 trống; prompt
   [`prompts/portrait.txt`](../../design/npc-art/prompts/portrait.txt), cùng luật nét; `pnote` thêm ý riêng (Mạc Uy: không vẽ đao).
   `portraitcut` cắt như dáng đứng.
4. **Dựng** (`build`):
   - viền ngoài tô lại (`recolor_outline`): dải 4 px tấm từ mép, điểm tối pha về màu rất tối, rất đậm của mảng nó ôm (V = 0,26 ×
     V mảng, trong 0,10–0,24, S ≥ 0,8), như NPC gốc (nâu đỏ quanh da, ô liu quanh vàng); thay viền gần đen hay ám nền xanh của
     Codex (Già Làng bản thử: viền (2, 9, 1), V 0,04);
   - nới viền 2 px ở ×3 (`grow_outline`, × 0,85), thu về tấm bằng BOX, mép `pet_art.clean_edge`, khử chấm;
   - màu giữ như Codex (`tone` 1; bản 1 kéo màu về khuôn, nay khuôn chỉ cho cỡ);
   - khung 1 (thở), `.fx`, chân dung như bản 1 (cùng đáy chân, nhịp, hộp; chân dung cao bằng hình chân dung khuôn).

## 4. Kiểm

| Kiểm | Cách | Ảnh |
|---|---|---|
| ×3 cạnh khuôn | `npc_check.py board` | `ai/<khoá>/check/board.png` (trên: khuôn ×3, mới ×3, khuôn ×1, mới ×1; dưới: chân dung khuôn, mới ×1, mới ×2) |
| Thở | cùng lệnh | `ai/<khoá>/check/idle.gif` (khuôn trái, mới phải, ×2, 40 ms/tick) |
| Nét ×3 | `npc_check.py lines` | `ai/lines_3x_m16.png`, `ai/lines_3x_m17.png` (110120, 110170, 110320 rồi 4 NPC mới mỗi map, đứng trên, chân dung dưới) |
| Mật độ nét gốc | `lines.py originals` | `ai/lines_originals.txt` |
| Cả bộ | `npc_check.py contact` | `ai/contact_1x.png`, `ai/contact_3x.png` (3 NPC gốc 110120, 110170, 110320 rồi 8 NPC mới) |
| Số đo | `npc_check.py numbers` | `ai/numbers.txt` |
| Trong game | `mirror_npc.py ai/mirror` | `ai/mirror/board_world.png` (map M16/M17 quanh từng NPC), `board_talk.png` (hộp thoại có chân dung) |

Mock đặt NPC ở chân = (x + 16, y + 32) của world.toml như gói Map (`cell_feet`), camera `cx = 1,5·x − 600`,
`cy = 1,5·y − 380`. Sau khi chụp, bản sao được trả lại: 4 tệp đụng tới `cmp` khớp `games/`, không còn tệp 1104* trong `npcs/`.

SỐ ĐO: xem mục 6.

## 5. Gắn vào game (chưa làm, chờ người dùng duyệt hình)

`python3 design/npc-art/wire.py --write`:

1. chép `n.png`, `(n+1).png`, `(n+9).fx.bytes` của 8 NPC từ `ai/<khoá>/out/` vào `games/Assets/GameAssets/npcs/` cùng `.meta`
   (chép của 110160 / 110169, GUID = md5(`cllt-npc-<tên tệp>`));
2. trong `REMAKE_NPCS` (`src/cli/export-map-entities.ts`) đổi `sheet` của id 171–178 sang 110400…110470 (`portrait` = sheet + 1
   tự tính);
3. `npm run export:entities` (ghi `MapEntities.json` + `MapEntityArt.asset`, thêm 16 tấm), rồi kiểm `MapEntityArt.asset` có đủ
   `n` và `n + 1`.

Client tìm tấm và chân dung NPC theo id trong `MapEntities.json` (gói Map của server không mang số tấm), nên **không cần deploy
server**, chỉ cần **Game publish**. `MapEntityArt.asset` thuộc nhóm Addressables GameArt, tấm mới đi theo nó.

### M30 Tuyết Lĩnh (08/12, đã gắn)

5 NPC 179–183 (`npcs_m30.py`, `m30.py`): Đồn Trưởng Tạ Băng 110480, Sư Cô Tịnh Tuyết 110490, Thợ Săn Lạc Hồ 110500,
Đô Úy Bạch Phong 110510, Hộ Quân Tuyết Lĩnh 110520. Đồn biên đỏ son-vàng, quân biên ải xanh băng-bạc. Gắn bằng tay: chép
`out/` vào `games/Assets/GameAssets/npcs/`, thêm 5 dòng `REMAKE_NPCS`, `npm run export:entities` (MapEntityArt.asset thêm
10 tấm). Bảng duyệt `ai/m30/review_phone.png`. Còn để ý: Lạc Hồ mặt hơi hài (mũi đỏ); chân dung Tạ Băng lưỡi kích cạnh đầu.

### M31 Hỏa Diệm Sơn (đã gắn)

5 NPC 184–188 (`npcs_m31.py`, chạy qua `m30.py` như M30; tên tạm): map đá nâu đỏ, dung nham nên NPC lấy màu nổi trên nền đỏ.

| NPC | Tấm | Khuôn (cỡ) | Mẫu nét | Nhân vật |
|---|---|---|---|---|
| 184 Đồn Trưởng Lý Viêm | 110530 | 110170 | 110160, 110080, 110370 | nữ chỉ huy Tiền Đồn, tóc đuôi ngựa cao, giáp xanh ngọc viền vàng, kiếm bên hông, cuộn bản đồ |
| 185 Thợ Rèn Mạc Thiết | 110540 | 110060 (h 170) | 110050, 110230, 110300 | thợ rèn già lùn, đầu hói khăn lam, ria trắng, tạp dề da nâu, búa rèn vác vai, kìm |
| 186 Đạo Sĩ Xích Tùng | 110550 | 110120 (h 180) | 110160, 110290, 110010 | đạo sĩ trung niên, búi tóc mão sen vàng, râu dê đen, áo trắng viền đỏ son, phất trần, bùa vàng, hồ lô |
| 187 Võ Sư Liệt Hỏa | 110560 | 110340 | 110060, 110290, 110120 | võ sư trẻ cơ bắp, búi tóc khăn cam bay, áo võ đen cổ cam, côn đỏ đai vàng |
| 188 Hỏa Vệ Binh | 110570 | 110330 | 110370, 110300, 110050 | lính trại luyện võ, mũ sắt đen chóp lửa vàng, giáp hắc diện thạch đen tím, váy cam, rìu chiến |

Mỗi NPC một bản Codex (stand1, portrait1), đều dùng được ngay. Gắn bằng `wire.py m31 --write` (`wire.py` thêm nhóm `m31`:
NPC chưa có dòng `REMAKE_NPCS` thì thêm dòng, tên và lời lấy ở `world.toml`); `MapEntityArt.asset` thêm 10 tấm. Chỗ đứng:
[quests.md](../../game-server/docs/rules/quests.md) mục M31. Bảng duyệt cỡ thật (`m31_board.py`): `ai/m31/review_world.png`
(M31 quanh từng NPC, phóng 2 như màn 2400×1080, NPC gốc 110170 cạnh Lý Viêm để so cỡ), `ai/m31/review_talk.png` (khung
đứng 0/1 và chân dung). Chưa chạy bản sao Unity (`mirror_npc.py` chỉ biết M16/M17).
Số đo (`m30.py npc_art report`): viền V 0,19–0,23, sạn đứng 2,9–6,9 (gốc ≤ 7,7); đoạn ngắn đứng 2,6–6,9, riêng Xích Tùng
**8,4** (trên max gốc 7,6: chữ trên bùa vàng và hoa văn viền áo), chân dung 1,5–4,4.

### M34 Bích Hải Đảo (đã gắn)

5 NPC 195–199 (`npcs_m34.py`, chạy qua `m30.py`; gắn bằng `wire.py m34 --write`). Chủ game muốn kiểu **vẽ tay**: sau bản Codex
đầu, cả dáng đứng và chân dung qua một lượt tô lại (nét mực nâu đen đậm nhạt, mỗi phần hai tông phẳng, vàng đất, không bóng,
không gradient; câu `pnote` trong `npcs_m34.py`). Không vẽ ốc, sao biển, san hô (chủ game chọn cho cả map).

| NPC | Tấm | Khuôn (cỡ) | Mẫu nét | Nhân vật |
|---|---|---|---|---|
| 195 Lão Ngư Ông Hải | 110710 | 110020 (h 175) | 110320, 110380, 110120 | ông lão trưởng làng chài, nón lá, áo bà ba lam, cần câu, giỏ đeo vai |
| 196 Chị Lái Đò Sương | 110720 | 110040 | 110070, 110310, 110160 | cô lái đò trẻ, bím tóc dây đỏ, áo bà ba xanh ngọc, khăn đỏ, mái chèo |
| 197 Bà Từ Lăng Ông | 110730 | 110030 (h 165) | 110020, 110400, 110130 | bà cụ giữ Lăng Ông, hiền, biết chuyện biển xưa |
| 198 Nữ Hiệp Sóng Bạc | 110740 | 110310 | 110300, 110350, 110070 | nữ kiếm khách trẻ, tỷ thí ở trại bờ biển (×3 lượt) |
| 199 Hải Khấu Râu Đỏ | 110750 | 110330 | 110090, 110370, 110060 | thủ lĩnh hải khấu vạm vỡ, râu đỏ, canh trại tỷ thí |

Giỏ của Lão Ngư: Codex tô lỗ đan màu đỏ rượu, đã đổi sang nâu sẫm (bản gốc giữ ở `stand_hi_fix_raw.png`, `portrait_hi_raw.png`).

### Làng Thanh Khê M1 vẽ lại (24/12, đã gắn)

Chủ game cho đổi tên (phương án A) và vẽ lại 7 NPC map 1 (`npcs_m1.py`, chạy qua `m30.py` như M30/M31, gắn bằng `wire.py m1 --write`).
Mỗi NPC là nhân vật mới; tấm gốc giữ nguyên vì 110330 còn dùng cho 16 tướng ở map khác và 110120 cho Quân Sư Trại. NPC gốc có trong gói
s2c/11 nên tấm mới và tên đặt ở `REMAKE_LOOKS` (`src/cli/export-map-entities.ts`), không ở `REMAKE_NPCS`; tên của bản đồ offline ở
`REMAKE_NAMES` (`src/cli/export-maps.ts`). Game hiện tên server gửi (`name` trong world.toml).

Cỡ (`h` trong `npcs_m1.py`): chủ game chê cỡ bằng NPC gốc (lão nhân 133–170) là nhỏ, vì nhân vật người chơi kiểu mới đầu to,
cao ~162 điểm tấm. Chọn cả 7 to hơn người chơi: ông lão, bà già 173–182, cô gái 200, đàn ông 215–231 (24/12, bảng so 3 cỡ, chọn +15 %).

| NPC | Tên cũ | Tấm | Khuôn | Cao (điểm tấm) | Nhân vật |
|---|---|---|---|---|---|
| 102 Già Làng Trần Bá | Hương Lão Trần Bá | 110590 | 110020 | 182 | ông lão tóc trắng khăn nâu, râu trắng, áo nâu đai lá, gậy gỗ hồ lô |
| 106 Lái Buôn Hai Lộc | Lái Buôn | 110600 | 110060 | 215 | lái buôn béo vui, áo xanh ngọc đai cam, gùi hàng, bàn tính, bình thuốc |
| 103 Thợ May Bà Tư | Bà Tư Hạnh | 110610 | 110030 | 173 | bà trung niên tròn, búi tóc lược gỗ, áo tứ thân chàm, kéo, xấp lụa đỏ |
| 161 Thợ Rèn Lão Thiết | Pháp sư | 110620 | 110120 | 217 | thợ rèn già cao gầy, ria xám rủ, tạp dề da nâu đỏ, búa cán dài, soi đá ngọc |
| 104 Chủ Chợ Ngọc Nga | Ngọc Nga | 110630 | 110040 | 200 | cô gái nón lá, tóc tết, áo cam đào đai xanh ngọc, chùm chìa khoá kho, sổ thẻ tre |
| 111 Đội Trưởng Lê Dũng | Vệ Binh Lê Dũng | 110640 | 110330 | 225 | đội trưởng trẻ, mũ chàm viền đồng chóp đỏ, giáp chàm, giáo cờ đỏ, khiên gỗ (stand2: stand1 bị cắt mép phải) |
| 129 Thành Chủ Nguyễn Khang | (giữ tên) | 110650 | 110280 | 231 | quan trung niên râu đen, mũ cánh chuồn đen, áo đỏ son, đai ngọc, kiếm |

Mô tả vật phẩm "Dùng ở Pháp Sư" (data/items.json, ItemCatalog.txt) giữ như game gốc; admin vẫn gọi mục là "Pháp sư".

### Cây Thông Noel (17/12, đã gắn)

NPC 900 của [sự kiện Noel](../../game-server/docs/rules/snow.md), tấm 110580 (chân dung 110581). Là vật, không phải người, nên có công cụ
riêng `design/npc-art/noel.py` (thứ tự lệnh ở đầu tệp). Cây thông bốn tầng phủ tuyết, chuông vàng, hộp quà, bóng đỏ, sao vàng trên ngọn; bên
phải là người tuyết cao bằng nhân vật, đứng riêng (chủ game 17/12: bản đầu vẽ nhỏ, dính vào gốc, nhìn như hai NPC). Cả hai là một tấm, một NPC,
bấm vào đâu cũng được. Cây cao 338 điểm tấm (NPC thường 190–205, cây Noel của game gốc 1.2.1 là 294). Hai khung, 15 + 15 tick như
cây gốc: khung 1 nghiêng ngọn 3 điểm và đồ vàng sáng lên, gốc cây và người tuyết đứng yên. Không có ở `world.toml [[npc]]`: server gửi chỗ đứng trong
SnowInfo. Chỗ mặc định (496, 640) ở Làng Thanh Khê, bãi phẳng cạnh Hương Lão, cái thang ở giữa cây và người tuyết (chủ game chọn).

## 6. Số đo và còn khác gốc

Số `npc_check.py numbers` (khung 0 tấm ×2, `ai/numbers.txt`; chân dung trong tệp). Đoạn ngắn = đoạn nét trong ≤ 12 điểm trên
1000 điểm thân (`lines.py`): đo đúng cái người dùng gọi "nét AI" (sợi râu tóc, nếp nhăn, chấm vụn). 39 NPC gốc: đứng 1,4–7,6
(p50 4,0, p90 6,4), chân dung 0,6–4,6 (p50 2,8). Bản 1 đứng lên tới 12,3 (Già Làng) và 11,7 (Tàn Binh).

| NPC | Khuôn cỡ: cao · viền V/S · đoạn ngắn đứng / chân dung | Mới: cao · viền V/S · đoạn ngắn đứng / chân dung | Bản 1 đứng |
|---|---|---|---|
| 110400 Bạch Vân | 171 · 0,43/0,88 · 1,4 / 1,4 | 190 · 0,21/0,77 · 0,5 / 0,4 | 6,5 |
| 110410 Mạc Uy | 204 · 0,13/0,95 · 2,7 / 2,0 | 236 (cả đao) · 0,21/0,79 · 2,6 / 2,2 | 6,9 |
| 110420 Hàn Quang | 194 · 0,07/0,67 · 6,1 / 3,1 | 204 · 0,20/0,80 · 4,1 / 2,6 | 3,8 |
| 110430 Lính Thiên Môn | 201 · 0,21/0,94 · 4,1 / 4,2 | 206 · 0,18/0,75 · 2,5 / 1,6 | 8,6 |
| 110440 Già Làng | 138 · 0,24/0,91 · 2,1 / 1,8 | 150 · 0,20/0,80 · 1,9 / 2,0 | 12,3 |
| 110450 A Sương | 174 · 0,19/1,00 · 7,6 / 4,1 | 161 · 0,19/0,80 · 4,1 / **5,0** | 6,4 |
| 110460 Hắc Sơn | 204 · 0,10/0,67 · 4,0 / 2,3 | 202 · 0,17/0,81 · 2,6 / 2,1 | 4,1 |
| 110470 Tàn Binh | 201 · 0,13/0,33 · 3,3 / 2,6 | 190 · 0,18/0,80 · 2,8 / 2,1 | 11,7 |

Viền ngoài mọi NPC mới V 0,17–0,21, S 0,75–0,81 (gốc V 0,07–0,45, S 0,33–1,0), dày ~3 px như gốc; sạn đứng 2,2–7,4 (gốc
≤ 7,7). Trong game (bản sao, `ai/mirror/board_world.png`, `board_talk.png`): cả 8 đứng đúng đất, cỡ hợp người chơi, chân
dung hiện đúng trong hộp thoại.

Còn khác gốc, chờ người dùng xem:

- **Hai ông già trông trẻ**: Bạch Vân và Già Làng mặt trơn (prompt cấm nếp nhăn theo yêu cầu 06/12), tuổi chỉ đọc qua tóc
  trắng/xám, râu, lông mày; NPC gốc 110320 có 2 nét trán.
- **A Sương chân dung** đoạn ngắn 5,0, trên max gốc 4,6: chấm sáng tối li ti trong tóc đen và mép khăn (không phải sợi);
  `lines.simplify` chỉ hạ còn 4,6 nên không dùng.
- **Tàn Binh** mắt mí sụp (nét mí dưới), vẻ mệt; bản stand2 có quầng mắt rõ hơn nên bỏ.
- **Màu trắng ám tím**: mũ, áo của Lính Thiên Môn, quần Hàn Quang tô trắng bóng tím nhạt (prompt "whites shaded soft
  grey-lavender"); Mạc Uy giáp trắng xám.
- **Hắc Sơn** giáp đen nên viền lẫn vào mảng đen (đo dày 7, chân dung 10); ít màu (574) vì phần lớn là đen + đỏ.
- **Cỡ**: Mạc Uy cao 236 kể cả lưỡi đao (thân ~205); Bạch Vân 190 kể cả mũ hạt ngọc (lão nhân gốc 138–172).
- Chân dung đặt cùng chiều cao hình với chân dung khuôn; Bạch Vân có mũ cao nên mặt nhỏ hơn chút.
- Độ cao chân trên map dựa vào `feet()` của server (+32); mock khớp, chưa xem trên bản build thật.
