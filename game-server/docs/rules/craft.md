# Chế tạo

Luật thuần ở `crates/core/src/craft/` (bảng `[[craft]]`), gói ở `crates/server/src/packets/craft/`, nối với kết nối ở
`crates/server/src/handlers/craft.rs`. Điều tra: [16-upgrade.md](../../../docs/app/events/16-upgrade.md#chế-tạo-sau-cập-nhật-cr1)
(bản game gốc sau cập nhật, đo CR1 ngày 03/12; các bảng J3, O1 phía trên trong file đó là bản cũ tháng 11).

Nhãn: **[Đo CR1]** đọc trên game gốc ngày 03/12 (menu, phí, chữ cửa sổ, lời từ chối; **chưa chế thật**), **[Đo O1]**
chế thật tháng 11 (trước cập nhật), **[Đoán]**; **project đặt** / **OPEN** là luật riêng của server này khi game gốc chưa
đo được.

## Menu

Pháp sư → Chế tạo ([menu](npc-menu.md#thợ-rèn)): Chế tạo trang bị ("Cậu muốn chế tạo món gì?" → Nón, Áo, Vũ khí, Nhẫn, Giày, Dây
chuyền → Bậc I (Lv 21), Bậc II (Lv 51), Bậc III (Lv 101)), Chế tạo cánh, Chế Băng Kiếm, Ghép Nhẫn Luyện Ngục, Ghép bùa [các mục theo CR1, xếp lại 29/12]. Menu ở `data/world.toml` (NPC 161);
client bắt các nút lá, tự hiện menu bậc và mở cửa sổ từ bảng CraftList.

**Mọi loại có thêm Bậc IV (Lv 151)** [project đặt; game gốc không có]: Vũ khí từ 11/12 (mã 23), Nón, Áo, Nhẫn, Giày, Dây chuyền
sau đó (mã 24–28, đồ của 6 bộ cấp 151): menu mỗi loại có 4 nút Bậc I–IV. Server không cần đổi menu NPC: client dựng nút bậc từ
các công thức cùng tên loại trong CraftList ("Nón Bậc IV", xếp theo cấp cần), nên thêm hay bỏ dòng `[[craft]]` Bậc IV của một
loại là menu loại đó đổi theo.

Hai dòng tiếp theo của menu, **Đổi hệ trang bị** và **Ghép Nhẫn Luyện Ngục** (04/12), là việc của Pháp sư (gói 116, 117,
cửa sổ 2 ô): [smith.md](smith.md#chế-tạo). Dòng tiếp theo, **Linh thú** (Khai Linh, Tẩy Linh, Phóng sinh, 04/12, gói 118), cũng là
việc của Pháp sư với luật project đặt: [smith.md](smith.md#linh-thú). Dòng cuối, **Tẩy cánh, cải trang** (gói 124): [smith.md](smith.md#tẩy-cánh-cải-trang). Lời cửa sổ đã đo ở [16-upgrade.md](../../../docs/app/events/16-upgrade.md#chế-tạo-sau-cập-nhật-cr1).

**Đổi Băng Tâm lấy bình rỗng** (8 Băng Tâm → 1 Bình Huyết Linh (Rỗng), công thức 16 cũ) không còn ở menu Chế tạo của game
gốc [Đo CR1] nên đã bỏ khỏi server và client. Chưa biết game gốc chuyển việc này đi đâu hay bỏ hẳn (OPEN). Mã 16 để trống:
client cũ gửi Craft 16 thì nhận "Không có công thức này".

## Công thức

| Mã | Món | Nguyên liệu mỗi lần | Phí Bậc I / II / III | Cấp cần | Tỉ lệ | Món ra |
|---|---|---|---|---|---|---|
| 1–3 | Nón Bậc I, II, III | 24 Da + 24 Linh Thạch Bậc 1, 2, 3 | 1.710 Xu / 18.900 Xu / 64.300 Xu | 21, 51, 101 | 100% | một Nón ngẫu nhiên cấp 21, 51, 101 |
| 24 | Nón Bậc IV (project đặt) | 48 Da Bậc 4 + 48 Linh Thạch Bậc 4 | 300.000 Xu (chỉ Xu) | 151 | 100% | một Nón cấp 151 đúng giới của 6 bộ 151 (750–797) |
| 4–6 | Áo Bậc I, II, III | 24 Da + 24 Gỗ | 1.890 Xu / 20.800 Xu / 70.700 Xu | như trên | 100% | một Áo |
| 29 | Áo Bậc IV (project đặt; mã 25 trước 12/12) | 48 Da Bậc 4 + 48 Gỗ Bậc 4 | 300.000 Xu (chỉ Xu) | 151 | 100% | một Áo cấp 151 đúng giới của 6 bộ 151 |
| 7–9 | Vũ khí Bậc I, II, III | 24 Quặng + 24 Gỗ | 2.400 Xu / 26.500 Xu / 90.000 Xu | như trên | 100% | một Vũ khí |
| 23 | Vũ khí Bậc IV (project đặt 11/12; số theo admin production 13/12) | 48 Quặng Bậc 4 + 48 Gỗ Bậc 4 | 300.000 Xu (chỉ Xu) | 151 | 100% | một vũ khí ngẫu nhiên cấp 151 như Bậc I–III |
| 10–12 | Nhẫn Bậc I, II, III | 24 Quặng + 24 Linh Thạch | 2.140 Xu / 23.700 Xu / 80.400 Xu | như trên | 100% | một Nhẫn |
| 26 | Nhẫn Bậc IV (project đặt) | 48 Quặng Bậc 4 + 48 Linh Thạch Bậc 4 | 300.000 Xu (chỉ Xu) | 151 | 100% | một Nhẫn cấp 151 của 6 bộ 151 (chung hai giới; không ra Nhẫn Luyện Ngục 748, 749) |
| 17–19 | Giày Bậc I, II, III | 24 Da + 24 Gỗ | 1.890 Xu / 20.800 Xu / 70.700 Xu | như trên | 100% | một Giày |
| 27 | Giày Bậc IV (project đặt) | 48 Da Bậc 4 + 48 Gỗ Bậc 4 | 300.000 Xu (chỉ Xu) | 151 | 100% | một Giày cấp 151 đúng giới của 6 bộ 151 |
| 20–22 | Dây chuyền Bậc I, II, III | 24 Quặng + 24 Linh Thạch | 2.140 Xu / 23.700 Xu / 80.400 Xu | như trên | 100% | một Dây chuyền |
| 28 | Dây chuyền Bậc IV (project đặt) | 48 Quặng Bậc 4 + 48 Linh Thạch Bậc 4 | 300.000 Xu (chỉ Xu) | 151 | 100% | một Dây Chuyền cấp 151 của 6 bộ 151 (chung hai giới) |
| 13, 14 | Cánh Tiên, Cánh Quỷ | 1 Lông Vũ / Vuốt Quỷ + 100 Kim Thạch + 100 Huyết Thạch | không | | 100% (chủ game chọn; game gốc 50%) | Cánh Tiên / Cánh Quỷ |
| 25 | Băng Kiếm (mã 15 trước 12/12, đổi theo admin production) | 50 Huyết Thạch + 50 Kim Thạch + 50 Băng Tâm (project đặt 12/12; trước đó 20 + 30 + 30) | không | | 100% | Băng Kiếm Sử Thi, hệ nhân vật, chỉ số cố định theo hệ (tấn công 32, chỉ số hệ 22, bốn chỉ số còn lại 1) |

Mã nguyên liệu: Da 592–595, Quặng 598–601, Gỗ 604–607, Linh Thạch 610–613 (Bậc 1, 2, 3, 4); Kim Thạch 9, Huyết Thạch 10,
Lông Vũ 13, Vuốt Quỷ 14, Băng Tâm 21.

- Trang bị [Đo CR1 menu]: 6 loại, phí khác theo loại như bảng (Áo và Giày cùng phí, Nhẫn và Dây chuyền cùng phí), nguyên
  liệu Giày như Áo, Dây chuyền như Nhẫn. Cấp 51, 101 của Bậc II, III đo được khi chế (O1: "Cần đạt cấp 51 mới chế tạo được
  Áo Bậc II"); Bậc I chỉ có nhãn "Bậc I (Lv 21)" [Đo CR1], lời từ chối dưới cấp 21 chưa đo. Server lấy đúng 24 mỗi loại,
  cộng mọi chồng trong túi.
- **Phí**: mọi bậc chỉ trả Xu; thiếu Xu thì từ chối như thiếu nguyên liệu. Game gốc cho Bậc I trả bằng một loại tiền khoá
  riêng (khi đó món ra khoá) hoặc Xu [Đo CR1 menu và cửa sổ]; bản này đã bỏ loại tiền đó.
- **Khoá**: món ra khoá theo `lock_rate` (hay `locked`) của công thức, hoặc khi lấy phải bản khoá của nguyên liệu trong
  `lock_from`; không có thì ra chưa khoá [Đo O1: trả Xu thì món ra chưa khoá]. Bậc I của world.toml đặt `lock_rate = 7000`
  (chủ game). Nguyên liệu trang bị đang khoá có làm món ra khoá không: chưa đo (OPEN, server: không).
- Món ra: một trang bị ngẫu nhiên của ô đó ở cấp mặc của bậc, **đúng giới tính** nhân vật [Đoán], hệ ngẫu nhiên, phẩm
  chất Hiếm 40%, Quý 40%, Sử Thi 20% cho Bậc I–III (`quality_weights = [0, 4000, 4000, 2000]`, chủ game chọn trong admin,
  world.toml theo từ 12/12; trước đó Quý [Đoán: một mẫu O1 Quý] hay 10% Sử Thi = `[0, 0, 90, 10]`), Bậc IV cũng vậy (cả
  sáu công thức, admin production 13/12), có mã bốc chỉ số riêng ([items.md](items.md#chỉ-số-riêng-từng-món)). Món giày,
  dây chuyền bốc trong các món không cố định của ô `shoes`, `necklace` ở cấp 21, 51, 101 có trong bảng vật phẩm (Giày
  676–699, Dây chuyền 703–715). Món có công thức riêng (Băng Kiếm 292) không nằm trong danh sách bốc của Vũ khí Bậc II
  [project đặt 05/12 theo yêu cầu người dùng]. **Vũ khí Bậc IV** (mã 23) [project đặt 11/12; số theo admin production, world.toml
  theo từ 13/12]: 48 Quặng Bậc 4 + 48 Gỗ Bậc 4 (601, 607; 12/12 dùng Bậc 3 600, 606), món ra khoá khi nguyên liệu khoá
  (`lock_from`), 300.000 Xu (chỉ Xu như Bậc II, III), cần cấp 151; ra một vũ khí
  ngẫu nhiên cấp 151 như Bậc I–III (không có `output.items`, nên mọi vũ khí cấp 151 không cố định đều có thể ra). Trước đó
  (commit 66cbfba2, chưa lên production) công thức chỉ bốc 5 vũ khí 738, 740–743 mỗi món 20%, không ra Bảo Liên Đăng 739,
  nguyên liệu Bậc 4. Hệ ngẫu nhiên, phẩm chất như Bậc I–III, chỉ số bốc theo bảng bậc 151 (số chủ game chọn
  trong admin, trước 13/12 là bậc 101 × 1,3; [items.md](items.md#chỉ-số-riêng-từng-món)). **Bậc IV của Nón, Áo, Nhẫn, Giày, Dây chuyền** (mã 24–28) [project đặt]:
  như Bậc III của loại đó, nguyên liệu đổi sang Bậc 4 cùng họ (Da 595, Quặng 601, Gỗ 607, Linh Thạch 613; Nón Da + Linh
  Thạch, Áo, Giày Da + Gỗ, Nhẫn, Dây chuyền Quặng + Linh Thạch) × 48, 300.000 Xu như Vũ khí Bậc IV, cần cấp 151, phẩm chất
  và `lock_from` như Bậc III (chủ game chọn 13/12; trong admin production ngày 13/12 có vài giờ dùng nguyên liệu Bậc 3);
  sáu công thức Bậc IV đứng liền nhau sau Vũ khí Bậc IV như production; ra một món
  cấp 151 của 6 bộ 151 (Long Khải, Hỏa Phượng, Dạ Liên, Lạc Hồng, Nhật Nguyệt, Âu Cơ; món 750–797, [items.md](items.md#chỉ-số-riêng-từng-món)):
  Nón, Áo, Giày đúng giới nhân vật (`pick_gear` lọc `gender`), Nhẫn, Dây Chuyền chung hai giới; Nhẫn Luyện Ngục 748, 749 (cấp
  151, `fixed`) không nằm trong danh sách bốc. Test `tier_four_gear_gives_the_level_151_set_items_of_the_right_gender`. Món ra sau cập nhật (giới tính, phẩm chất, thưởng hệ, thưởng bộ) chưa đo lại. Game gốc:
  "Đồ chế tạo: có cơ hội có thưởng hệ và thưởng bộ" [Cẩm nang] (O1: "+5% chỉ số trang bị" đúng hệ). Server có cả hai qua
  luật chung của trang bị ([items.md](items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ)): món chế ra phẩm Quý nên có "+5%" khi trùng hệ
  nhân vật và tính vào bộ cùng hệ; "có cơ hội" là hệ bốc ngẫu nhiên [Suy luận 04/12].
- Cánh [Đo CR1 lời cửa sổ]: thất bại mất 1 mảnh + 50 Kim Thạch + 50 Huyết Thạch (thay cho cả nguyên liệu). "Kim Thạch, Huyết Thạch
  khoá dùng trước, có dùng thì cánh khoá giao dịch": server lấy bản khoá trước (mọi nguyên liệu, `items::remove`), lấy phải
  Kim Thạch hay Huyết Thạch khoá thì cánh ra khoá. Cánh mặc vào ô cánh (ô `wing`, [items.md](items.md)).
- Băng Kiếm [Đo CR1 lời cửa sổ]: "Kim Thạch, Huyết Thạch khoá dùng trước, có dùng thì Băng Kiếm khoá giao dịch", như cánh. Băng Tâm
  khoá không làm Băng Kiếm khoá (lời chỉ nói Kim Thạch, Huyết Thạch; OPEN). **Món ra** [project đặt 12/12 theo yêu cầu người dùng;
  game gốc chưa chế thật, bảng vật phẩm chỉ có Băng Kiếm hệ Lôi]: luôn Sử Thi (`quality_weights = [0, 0, 0, 10000]`), hệ
  của nhân vật chế (`output.own_element`). world.toml (từ 12/12, theo admin production, mã công thức 25) lưu chỉ số kiểu
  `output.element_lines`: mỗi hệ 6 dòng cố định, tấn công 32, chỉ số hệ 22 (Hỏa cường lực, Lôi thân pháp, Thủy nội lực),
  bốn chỉ số còn lại 1. Server còn đọc được kiểu `output.slots` (dòng cố định / theo hệ / ngẫu nhiên): bản 2324a71a dùng
  dòng 1 tấn công 32, dòng 2 theo hệ 22, dòng 3 ngẫu nhiên một chỉ số 22 khác hai dòng trên [dòng ngẫu nhiên theo yêu cầu
  chủ game sau khi thấy kiếm 6 dòng cố định]; chủ game chưa lưu kiểu đó trên production. Số là số người chơi thấy ở +0, không nhân phẩm chất; cường hoá cộng như mọi vũ khí cấp 51. Mã bốc của món: byte
  cao `0xFF`, byte thấp là hệ, 16 bit giữa là hạt giống dòng ngẫu nhiên (`gear::seeded_roll`); nên mỗi thanh giữ dòng ngẫu
  nhiên của nó, Đổi hệ đổi dòng theo hệ sang hệ mới mà giữ hạt, và sửa dòng trong admin thì mọi thanh đã chế đổi theo. Nhân
  vật chưa có hệ (hệ 0) thì bốc hệ như cũ. Admin thêm vào túi hay gửi thư một Băng Kiếm có hệ cũng ra chỉ số như món chế,
  kèm hạt mới (`gear::roll_for`); thư không chọn hệ bốc như cũ. Thanh chế lúc chỉ có dòng cố định mang mã `0xFFFFFF00 +
  hệ` (`gear::fixed_roll`, hạt `0xFFFF` = chưa có hạt): vào túi hay lúc nạp nhân vật (`items::normalize`) được bốc hạt một
  lần khi công thức có dòng ngẫu nhiên (`gear::ensure_roll`).
  Thanh chế trước 12/12 (mã bốc ngẫu nhiên) giữ chỉ số bốc cũ. 05/12–12/12: 20 Băng Tâm + 30 Kim + 30 Huyết, hệ ngẫu nhiên, chỉ số bốc như vũ khí cấp 51 (tấn công 20–34 và 2
  dòng phụ), Quý hay 10% Sử Thi. Trước 05/12: không hệ, chỉ số cố định của bảng (tấn công 27, thể lực 16, nội lực 13).

## Luật

| Luật | Server |
|---|---|
| Chỗ | Đứng gần Pháp sư (như mọi việc của Pháp sư), không trong trận |
| Số lần | Mỗi gói Craft một lần (`số lần` phải là 1, số khác: "Không có công thức này") |
| Thiếu nguyên liệu hay phí | Trang bị: "Cần chọn đủ 2 loại nguyên liệu và Xu" [Đo O1, phần sau dấu … chưa đọc được]; Băng Kiếm thiếu Băng Tâm: "Cần 20 Băng Tâm (đang có 2)" [Đo CR1, số là Băng Tâm cả túi]; Băng Kiếm thiếu Kim Thạch, Huyết Thạch và cánh: "Cần … để chế tạo …" (project đặt). Không mất gì |
| Thiếu cấp | "Cần đạt cấp N mới chế tạo được X" [Đo O1], không mất gì |
| Thành công | Mất nguyên liệu và phí, món vào túi; "Bạn vừa nhận được Nhẫn Thái Cực" [Đo O1] |
| Thất bại | Mất `fail_lose` (rỗng thì mất nguyên liệu); "Chế tạo X thất bại, mất …" (project đặt; lời game gốc chưa đo). Cửa sổ cánh của client ghi sẵn "Thất bại mất 1 mảnh + 50 Kim Thạch + 50 Huyết Thạch" (gói CraftList không gửi `fail_lose`), ẩn dòng này khi tỉ lệ 100% |
| Túi đầy | Nguyên liệu lấy ra trước, rồi mới thêm món: hết chỗ thì "Rương đồ không đủ ô trống" và không đổi gì |

Mọi bước chạy trong transaction của nhân vật (`act`). Số ngẫu nhiên: một số từ `Rng` của kết nối làm seed cho cả lần
chế (tỉ lệ, chọn món, hệ, mã bốc), chỉ lấy khi công thức cần (tỉ lệ dưới 100% hay ra trang bị ngẫu nhiên).

## Cửa sổ ở client

Game gốc giữ cửa sổ ở server (`c2s/97` đặt chồng, `s2c/92` trả chữ và cờ sẵn sàng); server này chỉ có CraftList và
Craft, nên client (`games/…/Core/Craft/CraftBench.cs`) tự dựng chữ và cờ theo luật game gốc:

- Số ô [Đo CR1]: trang bị 2, cánh 5, Băng Kiếm 5.
- Chữ lúc mở đếm **tổng mọi chồng** trong túi ("Nón Bậc II\nDa Bậc 2: 2997/24\nLinh Thạch Bậc 2: 3996/24\nXu: 18.900");
  Bậc I cũng ghi "Xu: 1.710". Sau khi đặt một chồng, nguyên liệu đó ghi số của **chồng đã đặt** ("Da Bậc 2:
  999/24"), nguyên liệu chưa đặt vẫn ghi tổng [Đo CR1, cửa sổ trang bị]. Cánh, Băng Kiếm dùng cùng cách (OPEN: CR1 chỉ
  đặt chồng ở cửa sổ trang bị).
- Đặt thêm một chồng cùng loại khi các chồng đã đặt đủ số: "Đã đủ nguyên liệu cần thiết\n" + chữ cửa sổ [Đo CR1]. Khi chồng
  đã đặt còn thiếu thì client cho đặt thêm và cộng dồn (project đặt, OPEN: CR1 chưa đo trường hợp này).
- Cửa sổ Băng Kiếm: đặt Băng Tâm khi cả túi chưa đủ số công thức (50 từ 12/12) thì "Cần 50 Băng Tâm (đang có 2)" [Đo CR1
  lời, khi đó công thức cần 20] và không đặt
  (project đặt: CR1 chỉ thấy `s2c/1256`, không biết chồng có vào ô không).
- Sẵn sàng: mỗi nguyên liệu có các chồng đã đặt cộng lại đủ số, và đủ Xu cho phí. Nút "Chế tạo" (game gốc "Kết hợp") chỉ sáng
  khi sẵn sàng (project đặt, `CraftBench.StartLit`): thiếu thì nút tắt, chữ cửa sổ đã ghi phần thiếu.
- Lời menu một loại [Đo CR1]: "Chế tạo Nhẫn cần:\nBậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.140 …\nBậc
  II: … 23.700 Xu\nBậc III: … 80.400 Xu" (game gốc ghi thêm cách trả Bậc I bằng tiền khoá và câu về đồ ra khoá; bản này bỏ,
  Bậc I ghi "2.140 Xu"). Menu mỗi loại thêm dòng Bậc IV
  trước dòng cuối (Vũ khí "Bậc IV: Quặng Bậc 4 x48, Gỗ Bậc 4 x48, 300.000 Xu", Nhẫn "Bậc IV: Quặng Bậc 4 x48, Linh Thạch Bậc 4
  x48, 300.000 Xu"…) và nút "Bậc IV (Lv 151)"; cửa sổ ghi "Vũ khí Bậc IV\nQuặng Bậc 4: N/48\nGỗ Bậc 4: N/48\nXu: 300.000"
  (project đặt, cùng cách dựng chữ như các bậc đo được; test
  `CraftTests.Gear_types_have_a_fourth_tier_that_opens_the_tier_four_window`).

## Cấu hình

Sửa lúc chạy: khoá cấu hình `crafts` của trang quản trị (cả danh sách `[[craft]]`, màn **Chế tạo**, [admin.md](admin.md#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)). Giữ `id`: client gửi mã công thức; người đang mở bảng công thức cũ mà công thức bị bỏ thì nhận Notice như công thức không có.

```toml
[[craft]]
id = 10
group = 0                                  # 0 trang bị, 1 cánh, 2 Băng Kiếm
name = "Nhẫn Bậc I"
inputs = [[598, 24], [610, 24]]            # [mã, số] mỗi lần
xu = 2140                                  # phí mỗi lần, trả Xu
level = 21                                 # cấp nhân vật cần
output = { slot = "ring", level = 21 }     # hay { item = 393, qty = 1 }, hay { item = 292, roll = true }
quality_weights = [0, 0, 90, 10]           # trọng số Thường, Hiếm, Quý, Sử Thi (tỉ lệ = trọng số / tổng)
# rate = 50, fail_lose = [[13, 1], [9, 50]], lock_rate = 10000, lock_from = [9, 10]
```

- `locked = true`: món ra luôn khoá (bản cũ của `lock_rate`).
- `output.items = [[mã, trọng số], …]` (project đặt 10/12 theo yêu cầu người dùng): trang bị ngẫu nhiên chỉ bốc trong các
  món này, tỉ lệ = trọng số / tổng của các món **đúng giới tính** nhân vật hay món chung (admin lưu mỗi giới tính cộng
  10 000; trọng số 0 là không ra). Trống (mặc định): chia đều mọi trang bị cùng ô, cùng cấp, đúng giới tính như cũ; giới
  nào không còn món > 0 trong danh sách cũng bốc đều như cũ. Món phải là trang bị cùng ô `slot`, cùng cấp `output.level`,
  không cố định (server kiểm khi nạp cấu hình).
- `lock_rate = 3000` (project đặt 10/12 theo yêu cầu người dùng): tỉ lệ món ra khoá, phần vạn (10 000 = luôn khoá, 0 =
  không khoá). Trống thì theo `locked`. Chỉ bốc khi tỉ lệ lưng chừng và chế thành công, nên công thức luôn khoá / không
  khoá giữ nguyên chuỗi số ngẫu nhiên. Lấy phải bản khoá của `lock_from` thì vẫn luôn khoá.
- `quality_weights = [Thường, Hiếm, Quý, Sử Thi]` (project đặt 10/12 theo yêu cầu người dùng): khi chế thành công, trang bị
  ra bốc phẩm chất theo trọng số, tỉ lệ = trọng số / tổng (admin lưu theo điểm phần vạn, 100% = 10 000). Bốc từ phẩm cao
  xuống bằng một số dưới tổng trọng số; chỉ lấy số ngẫu nhiên khi có hơn một phẩm chất. Toàn 0 (hay không khai): dùng bản cũ
  `quality` + `epic_rate`% Sử Thi, bốc y như trước (`[0, 0, 90, 10]` cho cùng kết quả với `quality = 2, epic_rate = 10`).
- `output.roll = true`: món cố định là trang bị sáu ô có hệ nhưng vẫn bốc hệ, chỉ số, phẩm chất (`quality_weights`)
  như trang bị ngẫu nhiên (Băng Kiếm); server kiểm món bốc được và `qty` 1.
- `lock_from = [mã, …]`: lấy phải bản khoá của các nguyên liệu này thì món ra khoá (cánh, Băng Kiếm: Kim Thạch 9, Huyết
  Thạch 10).
- Chỉ với `output.roll = true` (project đặt 12/12 theo yêu cầu người dùng, Băng Kiếm): `output.own_element = true` lấy hệ
  của nhân vật chế thay cho hệ ngẫu nhiên. `output.slots` thay chỉ số bốc bằng các dòng do công thức đặt, theo đúng thứ tự
  hiện (`craft::LineSlot`, tối đa 10 dòng vì gói chỉ số món gửi tối đa 10):
  - `{ kind = "fixed", stat = "attack", value = 32 }`: mọi hệ cùng một dòng.
  - `{ kind = "element", lines = [{ element = 1, stat = "power", value = 22 }, …] }`: mỗi hệ một chỉ số; hệ không khai thì
    món hệ đó không có dòng này.
  - `{ kind = "random", pool = [{ stat = "vitality", min = 22, max = 22 }, …] }`: bốc một chỉ số trong bộ của dòng, mỗi chỉ
    số cùng cơ hội, số đều trong `min..=max`. Bộ được xếp theo hạt giống của món và vị trí dòng (không theo hệ), lấy chỉ
    số đầu chưa có ở dòng cố định, theo hệ của món hay dòng ngẫu nhiên trước; nên Đổi hệ giữ dòng ngẫu nhiên, trừ dòng
    trùng chỉ số của hệ mới. Dòng tính lại mỗi lần đọc từ hạt và vị trí dòng, nên thêm, bỏ, đổi chỗ một dòng hay sửa bộ của
    dòng ngẫu nhiên trước có thể đổi các dòng ngẫu nhiên sau trên mọi món đã có. Bộ mà mọi chỉ số đã có ở dòng cố định,
    theo hệ hay dòng ngẫu nhiên trước thì món hệ đó không có dòng này (server không chặn, admin cảnh báo). Món chưa có hạt
    không có dòng ngẫu nhiên.

  Cách lưu cũ (bản sửa `crafts` lưu trước khi có `slots`) vẫn đọc được: `output.lines = [{ stat, value }]` là các dòng cố
  định, rồi `output.element_lines = [{ element, lines = [{ stat, value }, …] }, …]` gộp dòng thứ i của mọi hệ thành một dòng
  theo hệ (`CraftOutput::line_slots`). Admin lưu lại thì ghi `slots`. Server kiểm: không vừa `slots` vừa cách cũ; tối đa 10
  dòng; hệ có thật và khai một lần; dòng cố định và theo hệ của một hệ không trùng chỉ số; dòng ngẫu nhiên có ít nhất một
  chỉ số, bộ không trùng chỉ số; mọi số 1–100 000, `min` ≤ `max`. Admin: Chế tạo › Băng Kiếm › Món ra.

Lúc khởi động server kiểm: mã không trùng, có tên, nhóm 0..=2, 1–8 nguyên liệu có thật (×1–999), phí ≤ `XU_MAX`,
`lock_from` phải là nguyên liệu của công thức, tỉ lệ 1–100, phẩm chất 0..=3, món ra đúng một trong
`item` (có thật) và `slot` (có trang bị không cố định của ô và cấp đó). Bản sửa `crafts` đã lưu từ trước bản CR1 (có
trường `repeat`) không còn đọc được: server bỏ qua, chạy bảng của world.toml và báo ở `GET /config` (`invalid`).

### Tự điền nguyên liệu (client)

Project đặt, khác game gốc (game gốc mở cửa sổ trống). Mở cửa sổ và sau mỗi lần chế, client tự đặt nguyên liệu vào lưới
(`CraftBench.Fill`); server không đổi gì.

- Mỗi nguyên liệu đặt các chồng tới khi đủ số cho **một lần chế**. Thứ tự như server lấy
  (`items::remove_taken`): chồng khoá trước, cùng khoá hay không khoá thì ô túi sau cùng trước, món có đá hay sao để cuối.
- Số ở góc ô là số server sẽ lấy của chồng đó cho một lần chế, không phải cả chồng. Server không đọc lưới mà lấy cả túi theo thứ tự trên, nên
  sau khi người chơi tự xếp, chồng đặt vào có thể ghi 0 (chồng khoá còn trong túi bị lấy trước) (`CraftBench.Used`).
- Một chồng không đủ thì đặt thêm chồng nữa, lưới thêm ô khi quá số ô của cửa sổ (trước đây cửa sổ trang bị chỉ nhận 2 chồng, nên nguyên liệu
  nằm ở hai chồng lẻ thì không chế được).
- Thiếu thì đặt phần đang có (riêng Băng Tâm thiếu thì không đặt, như khi đặt tay); dòng chữ ghi phần thiếu màu đỏ, nút Chế tạo tắt.
- Túi đổi lúc cửa sổ đang mở thì lưới và số trong dòng chữ đổi theo. Sau một lần chế, dòng kết quả đứng trên cùng, dưới là số còn lại.
- Lưới đầy mà còn thiếu và túi còn chồng đặt thêm được thì có thêm một ô "+".
- Chế tạo cánh: chỉ một cánh đủ nguyên liệu thì chọn cánh đó. Cả hai đều làm được thì chỉ đặt Kim Thạch, Huyết Thạch, người chơi tự chọn mảnh. Sau
  khi chế thì giữ cánh vừa làm.
- Người chơi bỏ một chồng ra thì thôi tự điền tới lần chế sau hay lần mở sau.
- Đủ nguyên liệu và phí thì cuối dòng chữ có "Đủ nguyên liệu chế N lần" (tính cả túi và Xu).

Test `CraftTests` (nhóm `Fill_…`), `CraftWindowTests.Opening_fills_the_grid_with_the_amounts_of_one_craft`.

### Xem món vừa chế (client)

Chủ game đặt 16/12, khác game gốc (game gốc chỉ ghi "Kết hợp thành công", muốn xem món phải đóng cửa sổ ra xem túi). Chế được thì client mở
ngay bảng chi tiết của món đó trên cửa sổ Chế tạo: phẩm chất, hệ, chỉ số, khoá. Nút "Chế tiếp" gửi Craft lần nữa với các chồng đang đặt, chỉ có khi
còn đủ nguyên liệu và phí; nút "Đóng" về cửa sổ Chế tạo, lưới tự điền lại. Chế hỏng thì không mở bảng.
Ảnh món trong bảng loé sáng kèm tiếng, chế hỏng thì ô nguyên liệu đầu có hiệu ứng thất bại
([smith.md](smith.md#hiệu-ứng-nâng-cấp-app)).

#### Băng phẩm chất (client)

Món ra phẩm chất cao thì có băng giữa màn, hình món và tên phẩm chất, khoảng 1,5 giây (Sử Thi 1,7 giây) rồi mờ đi; bấm nút của bảng lúc băng còn hiện vẫn được.

| Phẩm chất | Hiệu ứng |
|---|---|
| Hiếm | chỉ loé sáng ở ảnh món |
| Quý | băng lam "Quý!", sao bay, tiếng thành công |
| Sử Thi | băng tím "Sử Thi!", thêm vòng sóng và tiếng lên mốc |

Mức bắt đầu có băng là `CraftSpec.CheerFrom`. Món không có phẩm chất (cánh) chỉ loé sáng.

Không đổi gói nào: CraftResult chỉ có mã món, nên client nhớ túi lúc bấm Chế tạo, rồi khi BagSlots tới thì tìm ô vừa có món mang mã đó
(`CraftBench.Begin`, `TakeMade`). Test `CraftTests.The_made_item_is_found_once_the_new_bag_arrives`, `CraftWindowTests`.
