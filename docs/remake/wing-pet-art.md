# Ảnh cánh và thú cưng: định dạng, style và cách thêm cánh / thú mới

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Viết 05/12 sau khi đọc hết ảnh cánh và thú cưng trong `games/Assets/GameAssets/pets-wings` (2 cánh, 3 thú), code Unity và
dữ liệu server. Mục đích: vẽ vài cánh và thú mới cùng style, theo cách đã làm cho quái ([mob-art.md](mob-art.md)). Chưa vẽ gì.

Cách game vẽ cánh, thú (đã đo bằng code native, không nhắc lại ở đây): [character-sprites.md#cánh-sau-lưng](../app/character-sprites.md#cánh-sau-lưng),
[#thú-cưng](../app/character-sprites.md#thú-cưng). Luật chỉ số: [items.md#cánh](../../game-server/docs/rules/items.md#cánh),
[smith.md#linh-thú](../../game-server/docs/rules/smith.md#linh-thú).

Nhãn: **[Đo]** = đo trên tệp / chạy script; **[Code]** = đọc code repo; **[Đoán]** = suy ra, chưa kiểm.

Script đo và ảnh tổng hợp (tạm, chưa đưa vào repo): `wingpet.py` trong scratchpad của phiên 05/12, ra `contact_wings.png`,
`contact_pet_<mã>.png`, `contact_scale.png`, `contact_icons.png`, `stats.txt`. Đọc `.fx` bằng `parse()` của
[design/mob-art/mob_sheets.py](../../design/mob-art/mob_sheets.py): **cánh dùng đúng định dạng `.fx` của quái**, đọc hết tới byte cuối.

## 1. Có những gì

| Thứ | Tệp | Số lượng | Ghi chú |
|---|---|---:|---|
| Tấm cánh | `pets-wings/<g>.png` + `<g+99>.fx.bytes`, `g` = `graphic` của món loại 4 | 2: 130000 Cánh Tiên (512×278), 130100 Cánh Quỷ (512×206) | 6 khung mỗi tấm; 393–395 dùng 130000, 396–398 dùng 130100 [Đo] |
| Tấm thú | `pets-wings/pet_<id>.png` + `pet_<id>.pet.bytes` (JSON), id 9300–9399 | 3: 9300 Chồn nhỏ (578×902, 49 khung), 9301 Dơi nhỏ (768×778, 39), 9302 Slime (800×382, 41) | Món 424, 425, 423 [Đo] |
| Icon túi / cửa hàng | `items/i<icon>.png` 96×96, **khung ô vẽ liền trong icon** | Cánh: i163, i164; thú: i239 Chồn, i240 Dơi, i241 Slime | Icon cánh dùng khung xanh xám chung với i188–193, i209; icon thú dùng khung tím chung với 82 icon i210…~i291 [Đo: so 6 px viền] |
| Icon Cẩm nang | `pets-wings/i-wing.png` 88×88 | 1 | Chỉ cho Cẩm nang (`HudGuideSpec.Icon`), không phải icon món [Code] |
| Món không có hình | 627 Linh Điểu, 628 Thần Ưng, 629 Phượng Hoàng, 630 Thần Long (loại 5, `graphic` −1, icon mượn 239–241); Huyết Châu 399–401 (loại 5, không hình) | | Chỗ tự nhiên cho thú mới (mục 3) [Đo `data/items.json`] |

- Không có ảnh đổi màu (`m<g>.png` như lớp nhân vật) và không có shader đổi màu cho cánh / thú: mỗi màu là một tấm riêng. Không
  có hiệu ứng sáng riêng; hào quang (9110–9112) là thứ khác, tính theo cấp cường hoá. Viền mềm 6–10 % điểm bán trong suốt chỉ là
  khử răng cưa, không có vầng sáng [Đo].
- Bản ×2: cánh vẽ ×0,5 như lớp nhân vật; tọa độ `.pet` là đơn vị ×1, ảnh repo đúng gấp đôi `size` (k = 2), Unity chia UV theo
  `size` nên ảnh có thể là bội bất kỳ [Code `PetView.Render`].
- `.meta` Unity của các tệp này có GUID ngẫu nhiên (không phải md5 tên tệp như tấm quái mới) [Đo].

## 2. Định dạng

### 2.1 Cánh (`.fx` v2, như quái)

Khung chung 168 × 162 = khung của lớp nhân vật, neo 0 (trên-trái), toạ độ (dx, dy) tính từ góc trên-trái khung, đơn vị tấm ×2.
Hình nhân vật nhìn **trái**; quay phải thì game lật cả khung 168 (`dx' = 168 − dx − w`) [Code].

| Động tác | Khi nào (bản đồ) | Trong trận | Bước (khung, dx, dy) 130000 | Bảng, giữ |
|---|---|---|---|---|
| 0 dang | đứng (và mặc định) | mọi trạng thái khác | (0, 100, −24) + (1, −36, −24) / (2, 100, −32) + (3, −30, −32): hai nửa trái phải, bước 1 cánh nâng 8 px | `0,1`, 8 tick mỗi ô → vỗ 0,64 s (bản làm lại: thêm 3 dáng giữa, `0,2,3,4,1,4,3,2`, 2 tick, `flap_mid.py`) |
| 1 xếp | chạy | lao (2), về (5), 9 | (4, 68, 50) cánh xếp thấp sau lưng / (5, 58, −66) một cánh dựng | `0,1`, 8 tick |
| 2 một cánh | chém | vung (1) | (5, 74, −60) / (5, 54, −60): cùng khung, lệch 20 px | `0,1,1,0`, 2 tick |
| (ẩn) | nhảy, rơi, thang | không ẩn | | |

130100 cùng cấu trúc, toạ độ khác: dang (0/1, 106/−28, 18), (2/3, 106/−36, 20); xếp (4, 72, 70), (5, 68, −12); một cánh
(5, 72/56, −16). Giữ = byte cao của trường `extra` (2048 → 8, 512 → 2) [Đo + Code `WingSpec`, `RigDecor`].

- **4 bức vẽ mỗi cánh**: khung 1 là ảnh lật của khung 0, khung 3 của khung 2 (130000 trùng từng điểm; 130100 lệch vài điểm) [Đo].
  Tức là: nửa cánh dang thấp, nửa cánh dang cao, cánh xếp nghiêng, một cánh dựng đứng.
- Thứ tự vẽ: cánh **trước** năm lớp thân (nằm sau lưng), hào quang sau cùng. Không có bóng dưới chân.
- Chỗ so với nhân vật (×2, khung 0..168 × 0..162; nhân vật mẫu 99000 + 78000 + 60000 + 50000 + kiếm 89900 ở động tác 0 bước 0: x 24..162 (kiếm), thân trần x 60..142, y −6..164):

| Cánh | Dang | Xếp (1.0) | Một cánh (2.x, 1.1) |
|---|---|---|---|
| 130000 Tiên | x −36..228, y −32..114: 132×73 đv, rộng 1,9× nhân vật, đỉnh cao hơn đầu 9–13 đv, đáy ngang eo | x 68..202, y 50..146 (67×48 đv) | x 54..160, y −60..100 (43×80 đv), vượt đầu 27 đv |
| 130100 Quỷ | x −36..228, y 18..122: 132×51 đv, đỉnh thấp hơn đầu 12 đv | x 72..196, y 70..162 | x 56..200, y −16..94 (64×55 đv) |

### 2.2 Thú cưng (`.pet` JSON)

Bảng trường đầy đủ ở [character-sprites.md#thú-cưng-tệp](../app/character-sprites.md#thú-cưng-tệp). Mỗi khung là một
**bức vẽ nguyên con** (không ghép bộ phận), có neo riêng `ax, ay` (chân / điểm treo), `hold` tick 40 ms.

| | 9300 Chồn (walk) | 9301 Dơi (fly) | 9302 Slime (walk) |
|---|---|---|---|
| base (đứng thở) | 3 khung, hold 3 (khung 0 hold [45,110]) | 4, hold 3 | 4 (0,1,0,2), hold 5 |
| variant | stand1: 8 khung, hold 4, nặng 3 | blink 4 (hold 3, nặng 5, gap [50,125]); echo 3 (hold 4, nặng 2) | blink 4; bounce 4; melt 3 (hold 8) |
| sleep | rest0: 6 khung, hold 8 | 4, hold 10 (treo trên giá gỗ có chân) | 4, hold 10 |
| move | 3, hold 4 | 4, hold 3 (bay vỗ cánh) | = khung bounce, hold 3 |
| jump / fly / hang | 1 / 2 (hold 5) / 1 | không có (thú bay chỉ dùng move) | 1 / 2 / 1 |
| emote (chỉ cái có `idle_flavor` mới chạy) | 12: chat, cry, love, eat, dung, hungry, irrelevant, no, rise, stunned, warn, alert, angry | 6: chat, love, cry, dizzy, hungry, eat | 6: như Dơi |
| Cỡ khung (đv ×1) | 36–69 × 32–62; base 53×39 | 42–85 × 46–60; base 68×51 | 34–61 × 25–56; base 36×30 |

- Thú nhìn **phải** (ngược quái); quay trái thì lật ảnh trong cùng hộp [Code]. Không có bóng dưới chân (khác quái) [Đo, xem ảnh].
- Trang trí của emote **vẽ liền trong khung**: tim hồng, nước mắt, giọt mồ hôi, chữ zZ tím, sao vàng + mắt xoắn, bong bóng nghĩ có quả
  táo, bụi khói (giống vệt chém của quái).
- Thú bay vẽ ở chân chủ − 20; đậu xuống đất khi ngủ; thú đi bám đất, treo dưới chân chủ khi leo thang [Code, đã đo native].
- Khung có thể ghi `"lift": n` (đv ×1, mặc định 0, **chỉ bản làm lại**): khung vẽ cao hơn n đv, trên bản đồ và trong trận, để thú nhảy
  theo vòng cung khi đi theo chủ (cóc); ba thú gốc không có [Code `PetSheet.Parse`, `Pet.DrawLift`].
- `a0` (bảng khung ~2/3 cỡ) chỉ cho tầng ảnh khác của client gốc; Unity **không đọc** `a0` [Code `PetSheet.Parse`].
- Unity cần tối thiểu: một trạng thái `idle/base` và một trạng thái tên `move` (thiếu thì `PetView` không vẽ). Thiếu `jump`, `fly`,
  `hang` thì dùng `move`; thiếu ngủ thì không ngủ; emote tuỳ chọn [Code `PetAnimator`, `PetView`].
- Hiện ở: bản đồ (mình và người khác), trận (đứng sau lưng, cũng ngủ). **Không** hiện ở Bản thân / Xem thông tin (chỉ
  `MapPlayers`, `FighterView` tạo `PetView`) [Code]. Cánh hiện ở bản đồ, trận, Bản thân, Xem thông tin; bị tắt ở chân dung HUD
  và hộp VS [Code `HudInfo`, `VsDialogView`].

## 3. Từ mã món tới hình, và cần thêm gì

Đường đi [Code]:

1. Client: `ItemCatalog.txt` (sinh từ `data/items.json` bằng `npm run export:items`) cho mỗi món loại, icon, `graphic`.
   `WornLook.Wing` = `graphic` của món loại 4 đang mặc; `WornLook.Pet` = `graphic` của món loại 5 nếu trong 9300–9399. Món không
   có trong catalog thì client chỉ biết tên (`ItemCatalog.Remember`): không icon, không phải trang bị, không hình.
2. Server: `[[item]]` trong `game-server/data/world.toml`, `equip.slot = "wing"` + `graphic` (bắt buộc > 0) hay
   `slot = "pet"` + `pet` (9300–9399). `items::look` gửi cho người khác trong đuôi PlayerInfo / PlayerLook:
   `u16 thú, … i32 cánh, i32 hào quang` (`packets/players.rs` `write_look`).
3. Ảnh: `CharacterExtraArt.asset` (`games/Assets/Games/Content`, Addressable nhóm `GameArt`, tải sau khi cài): `effects`
   `{id = g + 99, image, fx}`, `pets` `{id, image, json}`, tham chiếu bằng GUID trong `.meta`. **Không có script sinh asset này**
   (viết tay từ a160f3cd).
4. Test `items_are_the_original_games` (`crates/core/src/data/tests.rs`) đối chiếu từng dòng `data/items.json` với `world.toml`
   (tên, ô, cấp, độ bền, `graphic` / `pet`).

**Thêm một cánh mới** (ví dụ tấm 130200):

| Bước | Tệp |
|---|---|
| Ảnh + `.fx` | `pets-wings/130200.png`, `pets-wings/130299.fx.bytes` (chép `.fx` của khuôn, đổi mã tấm, cỡ tấm, khung; `mob_build.write_fx` viết được vì cùng định dạng [Đoán: chưa chạy trên cánh]) + hai `.meta` (TextureImporter như `130000.png.meta`, TextScriptImporter cho `.fx`) |
| Asset | thêm `- id: 130299` vào `effects` của `CharacterExtraArt.asset` với GUID ảnh và `.fx` |
| Icon | `items/i341.png` (+ `.meta`), khung xanh xám của i163/i164; số icon kế tiếp là 341 (hiện 0–340) |
| Món | dòng mới trong `data/items.json` (id ≥ 733, `type` 4, `icon` 341, `graphic` 130200, `level` 101, `durability` 300, `g` 5, `elementBits` 7, `gender` 2, `stack` 1), thêm mã vào `WINGS` của `src/cli/export-item-art.ts` (cánh đeo từ cấp 51, luật 07/12) → `npm run export:items` (ItemCatalog.txt, ItemArt.asset) |
| Server | `[[item]] id … equip = { slot = "wing", level = 51, graphic = 130200, durability = 300, hammers = 5 }`; 3 dòng chỉ số tự bốc theo `[gear.wing]` (chung mọi cánh); nguồn: `[[craft]]` (như id 13/14), cửa hàng, quà, rơi |
| Phát hành | deploy server + Game publish (ItemCatalog + nhóm Addressable `GameArt` có ảnh mới) cùng lúc |

**Thêm một thú mới** (ví dụ 9303):

| Bước | Tệp |
|---|---|
| Ảnh + JSON | `pets-wings/pet_9303.png` (×2) + `pet_9303.pet.bytes` (`format` 1, `id`, `type` walk/fly, `size` = ảnh / 2, `idle`, `states`, `frames`; `a0` không cần cho Unity) + `.meta` |
| Asset | thêm `- id: 9303` vào `pets` của `CharacterExtraArt.asset` |
| Icon | `items/i34x.png`, khung tím của i239–241 |
| Món | dòng `data/items.json` loại 5, `graphic` 9303, `level` 1, `durability` 0, `g` 0 → `npm run export:items`. Hoặc **cho 627–630 một `graphic`** (đã có tên, mô tả, trứng cùng tên): sửa `graphic` −1 → 9303… trong `data/items.json` và thêm `equip = { slot = "pet", pet = 9303, … }` cho món đó trong `world.toml` (test đối chiếu cả hai) |
| Server | `[[item]] equip = { slot = "pet", level = 1, pet = 9303, <2 dòng %>, fixed = true, durability = 0 }`; Khai Linh tự nhận mọi món ô pet, dòng `pierce` chỉ cho `pets = [423, 425]` trong `[smith.spirit]` |
| Phát hành | như cánh |

Ngoài repo game: `data/icons/i<N>.webp` là icon của app desktop (Tauri), không cần cho Unity.

## 4. Style (số đo)

Đo bằng cùng cách như `mob_sheets.py stats` (viền = điểm đặc sát nền; trong = còn lại; V, S theo HSV; tối = V < 0,25; màu = số
màu 5 bit; dày = số điểm tối hơn nửa đường viền–thân, quét từ nền vào, tấm ×2) [Đo]:

| Tấm | Viền: V, S, màu giữa | Trong: V (p25–p75), S (p25–p75) | Tối | Màu | Dày viền (trái/phải/trên) |
|---|---|---|---:|---:|---|
| 130000 Cánh Tiên | 0,75, 0,70, xanh (62, 111, 191) | 0,95 (0,87–0,98), 0,23 (0,07–0,45) | 0 % | 315–390 một khung | 3–4 px, gần như không chỗ 1 px |
| 130100 Cánh Quỷ | 0,14, 0,83, nâu đen (35, 21, 10) | 0,76 (0,22–0,95), 0,36 (0,27–0,68) | 29 % | 270–680 | xương cánh nâu đen 10–14 px; viền màng ~3 px |
| 9300 Chồn (mọi khung) | 0,18 (0,16–0,20), 0,84, nâu đỏ sẫm (47, 9, 9) | 0,60 (0,29–0,80), 0,67 (0,40–0,73) | 20 % (sọc đuôi) | 245–730, giữa 495 | 4–6 px |
| 9301 Dơi | 0,11 (0,09–0,15), 1,0, tím đen (30, 0, 16) | 0,46 (0,34–0,67), 0,40 (0,23–0,49) | 11 % | 490–800, giữa 620 | 2–3 px, 16–27 % chỉ 1 px |
| 9302 Slime | 0,29 (0,22–0,55), 0,81, xanh rêu sẫm (12, 70, 60) | 0,60 (0,40–0,70), 0,69 (0,59–0,73) | 3 % | 180–660, giữa 427 | 2–4 px, trái/trên 28–37 % chỉ 1 px |
| Quái gốc (so) | 0,40 (0,28–0,53), 0,83 | 0,69 (0,56–0,83), 0,54 (0,43–0,71) | 9 % | 832–1866 | giữa 2 px, không đều |

Nhận xét (xem `contact_*.png`):

- **Cánh = bức vẽ phẳng mịn, ít màu**: Cánh Tiên lông vũ trắng chuyển xanh lam ở mép, viền xanh đậm đều, nhiều mảng trắng bóng
  (V > 0,92 & S < 0,18: 14–28 % thân), không vùng tối. Cánh Quỷ kiểu dơi: xương nâu đen dày, màng cam đào chuyển sáng, móng trắng
  nhọn ở khớp. Cả hai: gradient mềm dọc lông / màng, khử răng cưa, không bóng đổ, không hiệu ứng.
- **Thú = kiểu "sticker" chibi**: đầu to, mắt to có điểm sáng, má hồng, viền **tối hơn quái** (V 0,11–0,29 so 0,40), vẫn có màu
  (nâu đỏ, tím, xanh rêu), không đen tuyền. Ba con khác nhau rõ: Chồn tông phẳng, ít chi tiết; Dơi chi tiết hơn (lông tai, màng
  cánh), viền mảnh; Slime bóng thạch, đốm sáng trắng lớn. Ít màu hơn quái vì hình nhỏ hơn nhiều (Slime base 72×59 px so quái
  trung vị 158 px cao) [Đoán: ba con có thể không cùng một người vẽ].
- **Cỡ so với nhân vật** (`contact_scale.png`; nhân vật mẫu 69×85 đv, thân trần 41×79): Chồn ≈ 0,46 chiều cao nhân vật, Dơi
  ≈ 0,6 (sải cánh 68 đv), Slime ≈ 0,35. Cánh dang rộng gần gấp đôi nhân vật.
- **Icon**: hình món đặt trong khung 96×96 vẽ sẵn (khung riêng cho cánh và cho thú); icon thú là mặt cận cảnh, icon cánh là một cánh
  nghiêng.

## 5. Khuôn đề xuất và vướng

| Vẽ mới | Khuôn | Vì sao |
|---|---|---|
| Cánh lông vũ (tiên, phượng, thiên thần màu khác) | 130000 Cánh Tiên | 4 bức vẽ, khung 1/3 chỉ là lật 0/2 (vẽ 4, lật 2); `.fx` giữ nguyên, chỉ đổi khung nếu cỡ khác |
| Cánh màng / quỷ / rồng | 130100 Cánh Quỷ | cùng 6 khung, dáng màng + xương |
| Thú bay (Linh Điểu, Thần Ưng, Phượng Hoàng, có thể Thần Long) | 9301 Dơi | `type` fly chỉ cần base, move, ngủ (đậu đất); emote tuỳ chọn |
| Thú đi bốn chân | 9300 Chồn | đủ jump / fly / hang; nhiều emote (bỏ bớt được) |
| Thú tròn nhỏ, ít khung | 9302 Slime | move dùng lại khung variant; ít bức vẽ nhất |

Bộ tối thiểu một thú mới: base 3–4 + move 3–4 + sleep 4 (+ jump 1, fly 2, hang 1 với thú đi) ≈ 10–16 bức vẽ; giữ `hold`, `gap`,
`loops`, `idle` của khuôn.

**Vướng**:

- Pipeline quái (`mob_build`) giả định nhìn trái + bóng elip dưới chân + tấm trận / tấm đi bộ. Thú nhìn **phải**, không bóng, neo
  riêng từng khung (JSON, không phải `.fx`): phải viết bước đóng tấm riêng (xếp khung, ghi `frames` với `ax, ay`). Cánh dùng được
  `.fx` của quái nhưng không có bóng, ảnh chia đôi trái / phải và phải khớp lưng nhân vật ở khung 168×162: kiểm bằng ghép với
  nhân vật như `contact_wings.png`.
- Emote vẽ liền trong khung (tim, nước mắt, zZ, sao, bong bóng): khó giữ đồng nhất giữa nhiều ô Codex; nên bỏ emote ở bản đầu.
- Dơi ngủ treo trên giá gỗ (đạo cụ vẽ trong khung, neo `ay` ở đáy giá): thú bay mới cần một dáng ngủ có giá / cành tương tự hay đậu đất.
- `CharacterExtraArt.asset` không có script sinh: thêm tay (hoặc viết exporter); ảnh nằm trong nhóm Addressable nên chỉ tới tay
  người chơi qua Game publish. Server phải deploy cùng lúc (món mới, `graphic` mới).
- Gắn thú vào 627–630 là sửa bảng gốc `data/items.json` (`graphic` −1 → mã mới): hợp test nếu sửa cả `world.toml`, nhưng lệch
  bảng game gốc; hỏi người dùng trước.
- Chưa so trên điện thoại: cỡ, chỗ đậu, ngủ của thú chỉ đo bằng giả lập native (xem character-sprites.md "Còn mở").

## 6. Hai cánh mới: Phượng Hoàng (130200), Thanh Long (130300)

Vẽ 05/12 bằng Codex, công cụ ở [design/wing-art/](../../design/wing-art/) (`wing_art.py`, `wings.py`, `mirror_check.sh`,
`mirror_board.py`, `wire.py`, `prompts/`). **Chưa gắn vào game**, chờ người dùng duyệt hình. Codex chạy từng lần một.

| | 130200 Cánh Phượng Hoàng | 130300 Cánh Thanh Long |
|---|---|---|
| Khuôn | 130000 Cánh Tiên | 130100 Cánh Quỷ |
| Ý tưởng | lông vũ: gốc kem nhạt (chỗ trắng của Tiên), giữa cam, ngọn đỏ thẫm, đầu lông vàng; 2 đốm mắt vàng | vây rồng phương Đông (bản 2, vẽ mới, không theo dáng dơi của Quỷ): 3 xương vàng đồng cong cuộn mây ở đầu, vây ngọc mép cuộn mây, vảy vàng–ngọc ở gốc, sừng ngà nhỏ; mặt sau (khung xếp) ngọc sẫm |
| Lần Codex chọn | lần 2 / 3 (lần 1 nhiều lông nhỏ, S 0,77) | bức vẽ: lần 2 / 3; khung xếp từ lưới lần 1; khung một cánh dựng: dáng lần 1 |
| Icon túi | `ai/icons/i341.png` (từ i163) | `ai/icons/i342.png` (từ i164) |
| Món đề xuất | 734 | 735 |

Cách làm (`wing_art.py`, chạy lại: `cut <khoá> <lần>` rồi `build`, `check`):

1. **Lưới 2 × 2** bốn bức vẽ của khuôn ×3 trên magenta (khung 0 dang thấp, 2 dang cao, 4 xếp, 5 một cánh), tỉ lệ ảnh nới về
   1:1 / 3:2 để Codex không đổi tỉ lệ. Prompt [`prompts/grid.txt`](../../design/wing-art/prompts/grid.txt): giữ cách vẽ của hoạ sĩ,
   chỉ đổi thiết kế và màu; phải nói rõ "cùng số lông / xương, cùng logic sáng–màu của khuôn" (lần 1 Phượng Hoàng không nói thì ra
   lông nhỏ vụn, màu gắt).
2. **Cắt**: bỏ magenta, thu BOX về cỡ khung, căn vào bóng hình khuôn (IoU 0,88–0,95); Codex vẽ to hơn khuôn 2–8 % nên thu nhỏ
   đều cho vừa khung có lề 1 px (0,92–0,98). Khung, toạ độ, `.fx` **giữ nguyên của khuôn**, chỉ đổi mã tấm (đã so: frames + acts
   trùng khuôn). Khung 1 = lật khung 0, khung 3 = lật khung 2.
3. **Viền vẽ lại** (`outline_clean`): nét Codex thu về cỡ tấm chỉ 1,5–2 px, răng cưa, chỗ đứt; khuôn có viền đều 3 px, 0 % chỗ
   1 px. Làm ở ×4: bóng hình làm trơn, dải ≤ 2,1–2,4 px sát nền tô màu viền, thu BOX về ×1 (mép mềm ~2 px như khuôn). Phượng
   Hoàng: màu viền nhạt dần theo S của thân kề bên (như viền xám xanh cạnh lông trắng của Tiên). Thân hạ S × 0,85–0,88.
4. **Thanh Long bản 2 (dáng mới, `draw_first`)**: bản 1 (tô lại hình dơi của Quỷ) bị người dùng bỏ ("vẽ khác đi chứ đừng đổi
   màu"), đã xoá. Bản 2: `drawin` (khung 0 của Quỷ chỉ làm chỗ giữ cỡ, góc, gốc; prompt
   [`prompts/draw.txt`](../../design/wing-art/prompts/draw.txt)) → 3 lần Codex → `drawpick` (lần 2) = `cell0.png`. Lưới
   (`grid2.txt`) vẽ lại 4 khung từ bức này thì thu nhỏ và khung dựng không dựng, nên `derive`: khung 0, 2 = cùng bức vẽ
   (khung 2 xoay −2°, rộng × 1,06), khung 4 (xếp) lấy ô lưới lần 1, mọi khung lấp đầy khung khuôn (`fill_frame`). Khung 5
   (một cánh dựng): xoay +30° chỉ phủ 45 % khung (Quỷ 60 %), sừng nằm ngang, nên `posein`/`posecut` + `codex_pose.sh`: tấm 3:2,
   trái bức vẽ đã duyệt, phải khung 5 của Quỷ làm chỗ giữ dáng ([`prompts/pose.txt`](../../design/wing-art/prompts/pose.txt)),
   1 lần: góc trục −41,5° (Quỷ −39,3°), phủ 49 %. Viền dày 2,6. `.fx` của Quỷ, khung giữ nguyên; riêng động tác 0 (dang)
   dời lên 6 px (`shift={0: (0, -6)}` trong `wings.py`): vây rủ thấp hơn cánh dơi, không dời thì xương trên ngang mắt và vây
   che tay.
5. **Kiểm**: `check` (tấm so 1× / 3× mới cạnh khuôn, ghép lên nhân vật 3 động tác × 2 bước × 2 hướng), `mirror_check.sh` (bản sao
   Unity, đè tạm ô 130000 / 130100, trả tệp gốc, cmp), `mirror_board.py`.

Số đo (`wing_art.py`, mọi khung; trong = điểm cách nền > 2 px):

| Số đo | 130000 Tiên | 130200 Phượng Hoàng | 130100 Quỷ | 130300 Thanh Long |
|---|---|---|---|---|
| Viền V / S | 0,75–0,77 / 0,69–0,75 | 0,75 / 0,71 | 0,10–0,16 / 0,62–0,92 | 0,20 / 0,62 |
| Màu viền giữa | (62, 111, 191) | (190, 74, 56) | (35, 21, 11) | (20, 52, 52) |
| Thân V giữa (p25–p75) | 0,91–0,96 (0,87–0,99) | 0,98 (0,95–0,99) | 0,27–0,93 (0,20–0,96) | 0,58–0,75 (0,37–0,88) |
| Thân S giữa (p25–p75) | 0,23–0,44 (0,07–0,60) | 0,55–0,57 (0,30–0,63) | 0,23–0,41 (0,16–0,79) | 0,44–0,51 (0,29–0,65) |
| Tối (V < 0,25) | 0 % | 0 % | 24–44 % | 4–8 % |
| Mảng trắng | 13–28 % | 6–13 % | 0–2 % | 1–2 % |
| Số màu / tông (≥ 0,5 %) | 315–390 / 55–63 | 427–486 / 40–59 | 268–676 / 32–46 | 797–950 / 43–52 |
| Dày viền (px, % chỗ 1 px) | 3, 0–1 % | 3, 0–1 % | 3–11 (xương), 0–7 % | 3, 0–1 % |
| Sạn | 0,82–1,35 | 1,09–1,37 | 1,06–2,40 | 4,7–10,1 |
| Mép mềm (điểm bán trong suốt / điểm viền) | 3,2–3,3 | 2,6–2,8 | 3,4–3,5 | 2,55–2,72 |

Còn khác khuôn (tự nhận):

- **Phượng Hoàng tươi hơn Tiên** (S 0,56 so 0,23–0,44): màu lửa vốn đậm hơn trắng–xanh, đã hạ S × 0,88; ít mảng trắng hơn
  (6–13 % so 13–28 %). Hai đốm mắt vàng là vòng tròn hơi "dán" so với lông.
- **Thanh Long bản 2**: dáng khác hẳn Quỷ (xương cong cuộn mây, vây mép mây) nên mảng tối ít (4–8 % so 24–44 %) và nhiều màu
  hơn (797–950 so 268–676) vì vây ngọc chuyển màu mịn. Sạn 4,7–10,1 (Quỷ ≤ 2,4) không phải lốm đốm: số đo chỉ còn ~280 điểm
  "phẳng" mỗi khung và chúng nằm dọc nét gân vây, nét xương (bản đồ sạn); mảng vây phẳng sạch. Khung 0 và 2 là cùng một bức
  vẽ (2 bước vỗ cánh chỉ khác ±2° và rộng 6 %, Quỷ thì hai bức khác nhau), nhìn vỗ cánh nhẹ hơn Quỷ. Khung 5 (dựng) phủ 49 %
  khung so 60 % của Quỷ, trọng tâm lệch trái (0,44 so 0,51): trong trận (động tác 2) cánh khuất sau đầu nhiều hơn Quỷ. Gốc
  sừng trong khung 4 (xếp) nằm trên trái, Quỷ thì giữa trái.
- **Icon Thanh Long bản 2** (`i342.png` lần 1 / 2): cùng bố cục chéo của i164; nét gân mảnh hơn gốc (46 % chỗ 1 px, sạn 15,9 so
  9,55), vành vàng đưa về (250, 226, 52).
- **Icon**: vành vàng Codex đưa về màu vành gốc (250, 226, 52); vành gốc mềm hơn, toả rộng hơn chút. Cánh trong icon Phượng
  Hoàng hẹp hơn cánh trong i163.
- Chưa xem trên điện thoại / bản build thật.

Ảnh (trong `design/wing-art/ai/`, git bỏ qua `check/`, `mirror*/`, `cand_*/`, `run_*`):

| Ảnh | Đường dẫn |
|---|---|
| Tấm so (khuôn trên, mới dưới) | `check/sheet_<khoá>_1x.png`, `check/sheet_<khoá>_3x.png` |
| Ghép lên nhân vật, mọi động tác, hai hướng | `check/on_character_3x.png`, `check/on_character_1x.png` |
| Các lần Codex cạnh khuôn ×3 | `phuong/cands_1_2_3.png`; Thanh Long: `thanhlong/draws_1_2_3.png` (3 bức vẽ), `thanhlong/cands_D_P1.png` (khung chọn) |
| Trong game (bản sao Unity): bản đồ đứng, chạy, chém, đi hai hướng, trận vung / lao / trúng đòn / niệm | `mirror_phuong/board.png`, `mirror_thanhlong/board.png` |
| Icon ×3 / ×1 cạnh gốc | `icons/icons_<khoá>_3x.png`, `icons/icons_<khoá>_1x.png` |
| Icon trong Bản thân (túi, ô đeo) | `mirror_icons/board_icons.png` |

### 6b. Cánh Tinh Hà (130400, món 736, icon 346), 07/12

Phong cách chung mới ([art-style](../../.claude/skills/art-style/SKILL.md)). Thiết kế: bản B đã duyệt (cánh dựng, lông trời sao
chàm → tím → hồng, khung vàng dọc xương), lưu ở `design/wing-art/ai/tinhha/ref.png`, đưa Codex làm ảnh thứ hai
(`codex_run.sh` tự thêm `-i ref.png` khi `ai/<khoá>/ref.png` có). Khuôn 130000 (khung, .fx giữ nguyên). Lưới: lần 1 / 2
(lần 2 nhiều xoáy rối). `key_tight=True` trong `wings.py`: đầu lông hồng gần magenta, `P.key` xoá mất (lần cắt đầu chỉ còn
viền); `B.key_tight` chỉ xoá nền nối mép. Icon `ai/icons/i346.png` dựng thẳng từ ô khung 2 của lần 1 (cỡ, tâm như i163,
quầng vàng 2 px (250, 226, 52)), không qua Codex. Đã gắn (`wire.py --only=tinhha --write --world`, export:items, tests 326).
Chưa xem trong bản sao Unity (bản sao đang bị khoá cho phiên khác), chỉ ghép lên nhân vật (`check/on_character_3x.png`).
Chưa có nguồn món (như 734, 735): chỉ phát qua admin.

Gắn vào game: [design/wing-art/wiring.md](../../design/wing-art/wiring.md).

### 6c. Cánh Liên Hoa (130500, icon 459) và Điệp Vương (130600, icon 460), 22/12

Đã gắn (`wire.py --only=lienhoa --only=diepvuong --write --world`, export:items): món **841 Cánh Liên Hoa**, **842 Cánh
Điệp Vương**, đeo từ cấp 51 như mọi cánh, 3 dòng chỉ số bốc theo bảng chung `[gear.wing]` (bảng riêng sửa ở admin Trang bị ›
Cánh). Chưa có nguồn món: chưa thêm vào Rương Thiên Dực 747 hay cửa hàng, chỉ phát qua admin.

**Lên ý tưởng trước, vẽ khung sau.** Năm lượt đầu (Băng Tinh, Hồ Điệp và ba lượt ý tưởng) bị chê: cùng một khuôn lông với
cánh cũ, hoặc mảnh và trơn. Chủ game muốn mỗi cánh **một loại cánh khác** (như Tiên = lông, Quỷ = màng dơi, Phượng = lông
lửa, Thanh Long = vây rồng, Tinh Hà = sao trời) nhưng **cùng độ chi tiết và không to hơn** cánh cũ. Cách đã được duyệt
(`ai/astra/v5/`, model `gpt-6.3-astra`):
- `idea.py` ghép cả 5 cánh cũ làm ảnh mẫu (`style_in.png`); `head.txt` đòi khối đặc nhiều lớp, khung xương, độ dày như
  Thanh Long và Tinh Hà; `c1–6.txt` mỗi tệp một loại cánh. Sáu bản ra ở `board.png`; chủ game chọn số 4 (cánh hoa sen,
  `w4.png`) và số 2 (cánh bướm, `w2.png`), giữ nguyên màu gốc của bướm (ba bản đổi màu dịu hơn không được chọn).
- Một cánh từ `w*.png`, đặt trên nền magenta, thành `ai/<khoá>/ref.png`; rồi chạy lưới 4 tư thế như 6b
  (`CODEX_MODEL=gpt-6.3-astra ./codex_run.sh <khoá> <n>`). Liên Hoa lấy cả 4 khung từ lần 2, Điệp Vương từ lần 3.

**Màu gần magenta.** Viền mận của bướm bị `P.key` xoá; với `key_tight=True` viền còn nhưng Codex tô ra tím hồng rực (S 0,97).
Tuỳ chọn `hue_fix=(h0, h1, vmax, s_mul, v_mul, h_to)` trong `wings.py` kéo riêng dải sắc đó về mận xỉn (như bản duyệt,
khoảng (123, 67, 83)); cam, vàng, ngọc giữ nguyên. `min_k` (mặc định 0,87) cho phép thu nhỏ thêm khi dáng khác khuôn
(bướm 0,75) để vừa khung.

**Icon**: `icon_from_cell.py <khoá> <lần> <icon> 0` dựng thẳng từ ô khung 0 (áp cùng `hue_fix`/`tone` như tấm), quầng vàng
bằng `icon_glow.py`. Đã so cạnh i163, i341, i342, i346 ở 3×.

**Đã kiểm**: `check` (tấm 1×/3×, ghép lên nhân vật mọi động tác, hai hướng) và bản sao Unity (`mirror_check.sh`, đứng, chạy,
chém, đi, trong trận vung, trúng đòn, niệm), bản sao trả về khớp `games/`.

Bản nháp bị loại ở `/Volumes/D/TEST/gear-art-drafts/wing-art-2212/` (ngoài repo).
