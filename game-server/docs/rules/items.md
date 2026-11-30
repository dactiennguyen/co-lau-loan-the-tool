# Vật phẩm, túi đồ, tiền, trang bị, độ bền

Thay cho các mục của `README.md`: đoạn **Túi đồ** của mục Luật, **Vật phẩm, trang bị, chỉ số, cửa hàng** (trừ cửa
hàng), **Tiền và thuộc tính của món**, **Vật phẩm thật của game gốc**, **x2 EXP**, **Độ bền**, Vứt bỏ, Sắp xếp. Code:
`crates/core/src/items/`, `inventory/`, `wallet/`, `stats/` (phần đồ cộng). Công thức chỉ số theo hệ và tiềm năng:
[characters.md](characters.md#chỉ-số). Định dạng `[[item]]`: [world-data.md](world-data.md#vật-phẩm).

Nhãn: **[Đo]** số đo trên game gốc (mã capture như I1, K3), **[Suy luận]**, **[Đoán]**; "project đặt" là luật riêng
của server này.

## Túi đồ

- 42 ô như túi trong game (bản 1.1.1). Nhân vật mới có sẵn `start_items`, mỗi món một ô từ ô 0.
- **Thêm đồ**: dồn vào ô cùng loại còn chỗ trước (cùng mã, cùng cờ khoá, cấp cường hoá, hệ, phẩm chất; bình máu xếp
  tới 99), rồi sang ô trống nhỏ nhất. Không đủ chỗ cho tất cả thì không thêm gì.
- **Trừ đồ** (bước đưa đồ của nhiệm vụ): lấy món "rẻ" trước, tức chưa cường hoá, phẩm chất thấp, đã khoá, rồi tới ô
  có số thứ tự lớn [project đặt].
- Server gửi gói BagSlots với các ô đổi (món, số lượng, độ bền, thuộc tính khác, hay ô vừa trống) thay cho cả túi.
- **Vứt bỏ** (DropItem): huỷ cả ô như `c2s/1186` action 2 của game gốc: món bị huỷ, không rơi xuống đất [Đo K3].
- **Sắp xếp** (SortBag, nút Sắp xếp `c2s/1257` của game gốc): dồn về đầu túi, đánh số lại ô từ 0, giữ thứ tự, không
  gộp chồng [Đo I1; game có gộp chồng không thì chưa đo].
- Không mặc/cởi đồ, cộng điểm, học kỹ năng, mua bán, sửa, vứt, sắp xếp túi khi đang trong trận.

## Tiền

Ba loại tiền như game gốc ([15-shops](../../../docs/app/events/15-shops.md),
[16-upgrade](../../../docs/app/events/16-upgrade.md)):

| Tiền | Có từ | Dùng cho |
|---|---|---|
| Xu | thưởng trận, bán đồ | cửa hàng [Xu], phí Chợ trời |
| Xu khóa | nhặt từ quái, quà nhiệm vụ ngày, boss | cửa hàng [Xu khóa] (đồ mua bị khoá), phí Pháp sư; thiếu thì lấy cả Xu ("không đủ sẽ sử dụng cả Xu") |
| Lượng | tiền nạp của game gốc; ở đây chỉ có qua thư quà | Nâng cấp [Cẩn thận], cửa hàng [Lượng], đổi ra Xu ở Hương Lão |

- Trong thư và đồ trên đất, tiền là vật phẩm như game gốc (`s2c/1216`, đồ rơi `#41`) [Đo]: Xu `#40`, Xu khóa `#41`,
  Lượng `#42`, số tiền ở số lượng; `[[item]]` không được dùng ba mã này.
- Loại tiền trong gói tin: 0 Xu, 1 Xu khóa, 2 Lượng (loại 2 = Lượng như game gốc).
- Thiếu tiền thì server trả câu của game gốc "Không đủ Xu để thực hiện" (hay Xu khóa, Lượng) [Đo].
- Phí Pháp sư: trừ Xu khóa trước, thiếu thì lấy cả Xu; cả hai cộng lại không đủ thì không trừ gì.
- Mỗi loại tiền tối đa 1.000.000.000.000 (`XU_MAX`): nhận thư, nhặt tiền, đổi Lượng hay bán đồ mà vượt mức thì server
  từ chối (món, thư vẫn còn đó) thay vì cắt bớt. Câu từ chối do project đặt (game gốc chưa đo).
- Số tiền viết như game: "1.639" (dấu chấm mỗi ba chữ số).

## Thuộc tính của món

Mỗi món trong túi và trên người mang bốn thuộc tính riêng (migration 0012), gửi cuối bản ghi món trong Bag, BagSlots,
Equipment:

- **Khoá giao dịch** (`field1` = 0 của game gốc): đồ mua bằng Xu khóa, đồ rơi, quà, và **mọi món đã mặc** (game gốc
  khoá khi mặc lần đầu; đồ đang mặc từ trước migration coi như đã khoá). Món khoá không bán ở Chợ trời được. Cùng loại
  mà khác cờ khoá thì không chung ô.
- **Cấp cường hoá** +0…+16: mỗi cấp thêm 20% chỉ số gốc của món (làm tròn), ít nhất +1 mỗi cấp với chỉ số khác 0
  (`stats::plus_stat`). Gần đúng số đo, lệch tối đa 1: Giáp Đại Tướng 16 → 19 → 23 (công thức cho 19, 22), Nhẫn Quỷ
  17 → 20 → 24 (đúng cả hai) [Đo,
  [16-upgrade](../../../docs/app/events/16-upgrade.md#chỉ-số-sau-khi-nâng)]. Công thức thật chưa tìm ra [Suy luận].
- **Hệ** (1 Hỏa, 2 Lôi, 4 Thủy) và **phẩm chất** (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi): chỉ để hiện, chưa cộng gì.

**Đá nâng cấp**: `stone = k` ở `[[item]]` (Đá cấp 1…12, mã 411–422, chồng 999); Đá cấp k bằng 4^(k−1) Đá cấp 1
([16-upgrade](../../../docs/app/events/16-upgrade.md#các-loại-đá)) [Đo].

## Chỉ số từ đồ

Chỉ số không lưu mà tính mỗi lần từ hệ, cấp, điểm và đồ đang mặc, nên đổi công thức hay chỉ số đồ là mọi nhân vật đổi
theo. Đồ cộng vào tiềm năng (`power`, `agility`, `inner`, `vitality`, rồi tính ra chỉ số theo hệ) hoặc cộng thẳng
(`attack`, `defense`, `hp`, `accuracy`, `evasion`, `crit`), như các mã chỉ số của đồ trong game. Mỗi chỉ số của món
nhân theo cấp cường hoá của món đó. Món hỏng (độ bền 0) không cộng gì. Công thức theo hệ:
[characters.md](characters.md#chỉ-số).

## Chỉ số trang bị

Bảng `it1` của client không có chỉ số: chỉ số do server gốc bốc cho từng món. Số dưới đây rút từ 697 bản ghi món thật có mã riêng (túi, ô trang bị, đồ trên đất, Nâng cấp, Chợ trời `s2c/1192`), 471 trang bị trong header `gear` trước trận (`app/cllt.db`, F3) và khoảng của cửa hàng `s2c/1190`. 122/160 trang bị còn dùng có ít nhất một số đo. [Đo]

- **Chỉ số chính theo loại**: Nón, Áo, Giày là phòng thủ; Vũ khí, Nhẫn, Dây chuyền là sức tấn công (trừ nhẫn Luyện Ngục: chỉ 50 sinh lực).
- **Khoảng chính phẩm Hiếm +0**, giống nhau cho mọi món cùng loại và bậc (không bản ghi Hiếm nào ra ngoài):

  | Loại | Bậc 1 | Bậc 21 | Bậc 51 |
  |---|---|---|---|
  | Vũ khí (tấn công) | 7–11 | 12–20 | 20–34 |
  | Nón, Giày (phòng thủ) | 3–5 | 7–11 | 11–19 |
  | Áo (phòng thủ) | 5–9 | 8–14 | 12–20 |
  | Nhẫn, Dây chuyền (tấn công) | 5–9 | 8–14 | 11–19 |

  Bậc 101 (đo 30/11 trên 145 món +0 ở Chợ trời, `s2c/1192`, nick cấp 121; Quý, Sử Thi quy về Hiếm): Vũ khí 22–38, Nón, Giày 27–45, Áo 38–64, Nhẫn, Dây chuyền 17–28.

- **Phẩm chất** nhân cả khoảng: Quý × 1,15, Sử Thi × 1,30, làm tròn (638/638 bản ghi khớp; 1,1 và 1,2 bị số đo loại trừ). Đồ cấp 1 rơi ra đều Hiếm.
- **Số dòng**: bậc 1, 21, 51 có chính + 1 phụ, riêng Vũ khí bậc 51 chính + 2 phụ; bậc 101 Nón, Nhẫn 3 dòng, Vũ khí 4 dòng. Chỉ số phụ bốc từ bộ mã theo loại: Nón {cường lực, nội lực, thân pháp, thể lực, chí mạng, sinh lực}, Áo {cường lực, nội lực, thân pháp, thể lực, sinh lực}, Vũ khí {cường lực, nội lực, thân pháp, thể lực, phòng thủ, chí mạng}, Nhẫn {cường lực, nội lực, thân pháp, thể lực, chí mạng}, Dây chuyền {cường lực, nội lực, thân pháp, chí mạng, sinh lực}, Giày {thân pháp, thể lực, chí mạng, sinh lực} (mẫu ít).
- **Bậc 101**: Nón, Áo, Giày, Nhẫn, Dây chuyền 3 dòng (chính + 2 phụ; nón, áo, giày thường có sinh lực ~170–360, nhẫn, dây chuyền luôn có 2–5% chí mạng), Vũ khí 4 dòng (chính + 3 trong cường lực, nội lực, thân pháp, thể lực, chí mạng).
- **Cường hoá cộng một số cố định** theo bậc món và loại chỉ số, không theo chỉ số gốc (log app, header trước trận) [Đo]: bậc 51, tổng thêm ở +1 / +3 / +4 / +5 / +6: tấn công – / 13 / – / 28 / 37; phòng thủ 3 / 12 / 18 / 24 / 31; cường lực, nội lực, thân pháp, thể lực – / 9 / 14 / 20 / 27; sinh lực 25 / 90 / 140 / 195 / 255; chí mạng +5: 3%, +6: 4%. Bậc 21: dây chuyền tấn công +5: 24, +6: 31; bậc 101: vũ khí tấn công +5→+6 thêm 11, +6→+10 thêm 64. Server hiện vẫn cộng 20% chỉ số gốc mỗi cấp (mục Thuộc tính của món): cần đổi theo bảng này khi đủ số +1…+16.

**Server hiện dùng chỉ số cố định** cho mỗi món, chưa bốc ngẫu nhiên: chỉ số chính = giữa khoảng Hiếm +0 (như cửa hàng), chỉ số phụ = mẫu hay gặp nhất trên đồ thật (trung vị, về Hiếm). Bậc 101: giữa khoảng đo (Vũ khí 30, Nón, Giày 36, Áo 51, Nhẫn, Dây chuyền 22), chỉ số phụ theo mẫu Chợ trời của món. Sinh bằng `tools/items-from-data.py` từ `tools/item-stats-observed.json`. Bốc ngẫu nhiên theo khoảng, phẩm chất và chỉ số phụ cần lưu chỉ số riêng từng món (migration mới): chưa làm.

Danh mục đủ 731 món của game, ý nghĩa, cách dùng và server đã dùng được chưa: [item-catalog.md](item-catalog.md).

## Dùng vật phẩm

- Chỉ món có `use`; hồi tới mức tối đa, HP đã đầy thì báo "HP đã đầy" và không mất bình.
- Bình nội lực chỉ dùng trong trận (nội lực không giữ qua trận); Tăng Kinh Nghiệm chỉ ngoài trận.
- Trong trận: ở lượt mình, dùng xong mất lượt.

**Vật phẩm thật của game gốc** (phần trên của `data/world.toml`, giữ mã 1–4 của bộ mẫu): Hoàn Linh Dược (mã 0), Kim
Đan Dược (10001), Búa Sửa Chữa (10002), Tăng Kinh Nghiệm (7); mã của game, trừ hai món trùng mã 1, 2 của bộ mẫu thì
lấy 10000 + mã game. Lái Buôn bán chúng ở Dược phẩm. Số đo ở
[12-skills-items](../../../docs/app/events/12-skills-items.md#đo-lại-2911) [Đo]:

| Món | Dữ liệu | Game gốc (đo) |
|---|---|---|
| Hoàn Linh Dược | `use = { hp_percent = 25 }`: hồi ⌊25% HP tối đa⌋ | Mô tả ghi 30% nhưng 344/344 lần dùng trong trận (F3) hồi đúng ⌊25%⌋: +36 ở 145, +140 ở 561, +170 ở 682 |
| Kim Đan Dược | `use = { mp = 25 }` | +25 nội lực mỗi viên (A1), tức 25% của 100 |
| Tăng Kinh Nghiệm | `use = { exp_hours = 24 }` | x2 EXP 24 giờ, trôi cả lúc offline (`s2c/84`: 86.400.000 ms); dùng thêm khi còn hiệu lực thì **cộng dồn**: monoko dùng lúc còn 8 giờ 23 phút thì thành 32 giờ 23 phút |
| Búa Sửa Chữa | `repair = true` | 1 búa sửa 1 món về đầy (0/60 → 60/60; 1.995/1.999 lần "Đã sửa" của app, trận sau độ bền 60), không tốn Xu |

## x2 EXP

- `characters.exp_x2_until` (ms Unix) lưu lúc hết hạn; dùng thêm thì `max(hết hạn, bây giờ) + 24 giờ`.
- Thắng trận khi còn hiệu lực: EXP (gốc theo chênh cấp + sao, giọt nước) × 2, Xu giữ nguyên
  ([07-auto-battle](../../../docs/app/events/07-auto-battle.md)) [Đo].
- Gói Effects báo còn bao lâu; Notice "Đã dùng Tăng Kinh Nghiệm: x2 EXP còn 24 giờ 00 phút" (cách viết thời gian như
  nhật ký của app với game gốc).
- Món vừa hồi máu, nội lực vừa x2 EXP thì bị từ chối trong dữ liệu: x2 EXP chỉ bật ngoài trận, dùng trong trận sẽ mất
  phần x2.

## Mặc đồ

- Đủ cấp, đúng giới tính: đồ có `gender` (Nón Nam, Giáp Nữ… của game gốc; 0 nam, 1 nữ, là lựa chọn Giới Tính lúc tạo
  nhân vật): "Áo Lụa chỉ dành cho nhân vật nữ".
- Ô trang bị đang có đồ thì đồ cũ về đúng ô túi vừa trống. Cởi đồ cần một ô trống (ô trống nhỏ nhất).
- Cởi đồ làm HP tối đa giảm thì HP bị giới hạn lại (vào game cũng vậy, khi công thức đổi).
- Độ bền đi theo món: mặc món hỏng vẫn được, như game gốc, nhưng nó không cộng gì; cởi món hỏng rồi mặc lại vẫn hỏng.
- Ô trang bị trong gói tin và database: 0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền.

## Bán cho NPC

- Phải đứng gần NPC có cửa hàng (3 ô), như nói chuyện ([movement.md](movement.md#không-có-báo-cáo-từ-xa)).
- Bán lại cho NPC theo giá `sell` [project đặt: game gốc không có]; tối đa 999 món một lần.
- Món khoá (mua bằng Xu khóa, đồ rơi, quà, đã mặc) bán ra Xu khóa, để không đổi được đồ khoá thành Xu [project đặt].

## Độ bền

Trang bị có `equip.durability` (mặc định 60 như 451/731 món của game gốc trong `data/items.json`; đồ cao cấp 300;
0 là không hỏng). Món mới luôn đầy. Đo trên 3.672 trận của F3 (header `gear` trước trận so với `s2c/36` cuối trận,
21.000 món-trận; [12-skills-items](../../../docs/app/events/12-skills-items.md#độ-bền)) [Đo]:

- Sau **mỗi trận** (thắng, thua, bỏ chạy, cả khi thoát giữa trận; B1: đầu hàng cũng mòn) mọi món đang mặc còn độ bền
  **mất 1**: vũ khí mất đúng 1 ở 96% số trận; nón, áo, nhẫn, giày, dây chuyền mất 1 ở 72%, 2 ở 22%, 3 trở lên ở 4%
  (1–2% không mất, chưa rõ vì sao).
- Thêm 1 theo xác suất: vũ khí `wear_skill_chance` = 10% cho mỗi lần dùng kỹ năng (game: +0,098 mỗi kỹ năng, +0,009
  mỗi lần đổi viên); các món khác bốc riêng `wear_hit_chance` = 4% cho mỗi lượt của quái (game: +0,031 đến 0,039 mỗi
  lượt quái; thua thêm ~0,25). Trung bình mỗi trận vũ khí mất ~1,08, món khác ~1,32, như game. Hai số ở `[battle]`.
- Xuống tới 10% độ bền tối đa (6/60) thì Notice "**X sắp hỏng, hãy sửa**" (1.500/1.503 câu của game đến đúng trận từ
  ≥ 7 xuống ≤ 6); về 0 thì "**X đã hỏng**" (1.497/1.497 câu đến đúng trận về 0).
- Món độ bền 0 **không cộng chỉ số** nào (HP bị giới hạn lại ngay) tới khi sửa [Đo Q6: món về 0 thì HP tối đa và sức
  đánh tụt ngay trận đó].
- Sửa: gói Repair, 1 Búa Sửa Chữa (`repair = true`, lấy ở ô số lớn nhất) cho 1 món về đầy, không tốn Xu; `nơi` 0 là đồ
  đang mặc (như `c2s/48 (0, ô)` của game gốc), 1 là món trong túi (game có biến thể `c2s/48` 3 tham số, chưa đo). Món
  còn nguyên độ bền thì từ chối, khỏi mất búa (game chưa đo).
- Database (migration `0008_durability_exp_x2.sql`): cột `durability` của `equipment`, `bag_items`; món có từ trước
  coi như đầy (server chặn về tối đa lúc vào game), món không có độ bền lưu 0. Món dữ liệu hiện không có thì giữ nguyên
  độ bền, để khi món được khai lại không bị coi là hỏng.
