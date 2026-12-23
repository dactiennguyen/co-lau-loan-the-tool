# Cửa hàng, Đổi Kim

Thay mục "Cửa hàng của game gốc, Đổi Kim" của README cũ (và các dòng Cửa hàng của mục "Vật phẩm, trang bị, chỉ số, cửa hàng"). Luật thuần ở `crates/core/src/shops/`, gói ở `crates/server/src/handlers/smith.rs` và `crates/server/src/packets/smith.rs`.

## Cửa hàng của game gốc

Lái Buôn (106) và Bà Tư Hạnh (103) bán 8 trong 14 cửa hàng của game gốc ([15-shops](../../../docs/app/events/15-shops.md)); 6 cửa hàng còn lại (mã 7, 9–13) và 3 dòng của Dược phẩm (ô 4, 5, 6) game gốc bán bằng một loại tiền khoá riêng, bản này đã bỏ loại tiền đó nên bỏ luôn (mua mã cửa hàng hay ô ấy: "Không có cửa hàng này" / "Cửa hàng không có món này"). Mỗi cửa hàng một khối `[[shop]]` ở cuối `data/world.toml`, **sinh** bằng `python3 game-server/tools/shops-from-docs.py` từ bảng của 15-shops.md (sinh từ byte của `s2c/1190`) và `data/items.json`.

```toml
[[shop]]
id = 6                # mã cửa hàng của game gốc (byte đầu của s2c/1190; còn dùng 0–6, 8)
npc = 106
name = "Dược phẩm"    # như dòng menu
currency = 0          # loại tiền mặc định của các dòng: 0 Xu, 2 Kim
rows = [
  { slot = 0, item = 0, price = 109 },                 # slot: ô cửa hàng (số gửi trong c2s/1190, không phải mã vật phẩm)
  { slot = 7, item = 21, currency = 0, lock_rate = 0, price = 3000 },   # dòng có tiền và tỉ lệ khoá riêng (ở đây: không khoá)
]
```

| NPC | Cửa hàng (mã) | Dòng |
|---|---|---:|
| Lái Buôn | Vũ khí [Xu] (0), Dược phẩm (6), Cửa hàng [Kim] (8) | 26, 4, 27 |
| Bà Tư Hạnh | Nón Nam [Xu], Nón Nữ [Xu], Giáp Nam [Xu], Giáp Nữ [Xu], Trang sức [Xu] (1–5) | 12, 11, 22, 22, 24 |

- **Giá, ô, loại tiền** của 8 cửa hàng còn bán theo từng dòng đo được (148 dòng trong world.toml sau các lần chủ game sửa; có 1 dòng thêm của project: Túi vải cấp 3, mục dưới). Dòng chưa bán vì server chưa có công dụng (danh sách `SKIP` của `tools/shops-from-docs.py`): Bình Huyết Linh (Rỗng), Băng Tâm ở Dược phẩm và 8 dòng của Cửa hàng [Kim] (mục dưới). Tẩy Tủy Đan, Tẩy Kinh Đan, Túi vải bán từ 01/12 khi đã dùng được ([Túi vải](items.md#túi-vải), [Tẩy điểm](characters.md#tẩy-điểm)); Vé may mắn bán từ 02/12 ([Lật hình may mắn](lucky.md)).
- **Giày, Dây chuyền** (từ 03/12, như open beta: [Giày và Dây chuyền](../../../docs/app/events/15-shops.md#open-beta-giày-và-dây-chuyền-0312)): Giáp Nam/Nữ bán thêm 11 Giày theo giới, mỗi đôi ngay sau Áo cùng bậc; dòng "Nhẫn" của Bà Tư Hạnh đổi tên **"Trang sức"** (menu, tên cửa hàng, bảng tên cửa sổ), bán thêm 12 Dây chuyền, mỗi cái ngay sau Nhẫn cùng bậc; Trang sức [Xu] có thêm Luyện Ngục Tầng 1 (375, sinh lực 50) giá 5.000 Xu ở ô 564. Ba cửa hàng này lấy đúng ô và giá open beta (Giáp [Xu] 240 / 1.680 / 18.800; Trang sức [Xu] 270 / 1.910 / 21.400 theo bậc 1 / 21 / 51), thay giá alpha. Các Giày, Dây chuyền đã có định nghĩa từ `tools/items-from-data.py` (chỉ số theo đồ thật), không sinh lại.
- **Khoá**: món mua bằng Xu hay Kim không khoá, trừ dòng có `lock_rate` thì theo tỉ lệ đó ([mục dưới](#khoá-tiền-riêng-từng-dòng-sắp-theo-giá)). Trong world.toml chỉ Cửa hàng [Kim] và Cửa hàng Lôi Đài còn dòng khoá; không dòng trả Xu nào khoá. Trang bị mua về mang **hệ của người mua** [Cẩm nang: "luôn đúng hệ của người mua"; đo 1 món].
- **Trang bị** mua từng cái: số lượng khác 1 thì "Số lượng không chính xác!" (game gốc trả đúng câu này khi mua 10 Đá cấp 6 lúc đá chưa chồng được, O1). Món chồng được mua tới 999 một lần.
- Câu báo như game: "Bạn vừa mua thành công! 1 Nhẫn Trơn", "Không đủ Xu để thực hiện" (P5; với Kim là đoán theo câu đó), "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (J3).
- Phải đứng gần NPC (3 ô), như nói chuyện (game gốc mua được ở mọi chỗ trong M1).
- **71 trang bị** của cửa hàng (bậc 1, 21, 51) sinh cùng: tên, mã, ô mặc, cấp mặc, `gender` (Nón Nam/Nữ, Giáp Nam/Nữ), độ bền của items.json. **Chỉ số chính = giữa khoảng đo được** (Vũ khí sức tấn công 9 / 16 / 27, Nón phòng thủ 4 / 9 / 15, Giáp 7 / 11 / 16, Nhẫn sức tấn công 7 / 11 / 15); game gốc bốc ngẫu nhiên trong khoảng và thêm một chỉ số phụ ngẫu nhiên (Nhẫn Trơn J1: +1% chí mạng), ở đây cố định, không có phụ [Đoán]. Món đã có từ trước (đồ thưởng nhiệm vụ của `tools/world-from-data.py`, nay cũng có `gender`) giữ định nghĩa cũ. Không có giá bán lại (game gốc không có NPC mua lại đồ).

## Cửa hàng của bộ mẫu, bán lại

- `shop = [...]` của NPC (bộ mẫu `tests/sample-world.toml`) vẫn dùng được: một cửa hàng mã 65535 (`NPC_LIST_SHOP`, đứng sau các `[[shop]]` của NPC đó), bán bằng Xu theo `price` của vật phẩm, ô là mã vật phẩm.
- Bán lại cho NPC (Sell, `inventory::sell`) là của project, theo `sell` của vật phẩm; game gốc không có. Chỉ món có `sell` > 0.
- Dòng bán bằng Xu không được rẻ hơn giá NPC mua lại (`sell`), không thì mua bán vòng sinh Xu mãi; server kiểm lúc khởi động.

## Giới hạn tuần

Cửa hàng trả bằng vật phẩm, mỗi dòng giới hạn số món mua mỗi tuần, như Cửa hàng Lôi Đài của game gốc (mã 0 ở `s2c/1190`; ở đây
mã 14 vì 0 là Vũ khí [Xu]) [Đo DT1, DS1 07/12]. Bảng hàng và thưởng: [arena.md](arena.md#cửa-hàng-lôi-đài).

```toml
[[shop]]
id = 14
npc = 169
name = "Cửa hàng Lôi Đài"
pay_item = 716         # mọi dòng trả bằng vật phẩm này (loại tiền 3 trên dây); 0: như cũ (currency)
rows = [
  { slot = 1000000003, item = 415, price = 3, week = 3 },  # week: số món mua được mỗi tuần; 0 là không giới hạn
]
```

- **Trả tiền**: trừ `giá × số lượng` vật phẩm `pay_item` khỏi túi, chồng khoá trừ trước (`items::remove`); thiếu: "Không đủ
  <tên vật phẩm> để thực hiện" [project đặt, theo câu Xu]. Món mua về bị **khoá** [Đo DS1: Đá cấp 5 gộp vào chồng
  khoá có sẵn; ổ khoá trên ô hàng]. Tiền trừ trước khi thêm món: chồng tiền hết thì ô đó dùng được cho món mới.
- **Giới hạn tuần**: theo nhân vật, tuần từ 0 giờ thứ Hai giờ Việt Nam [project đặt; game gốc ghi "Làm mới lượt mua: sáng thứ
  Hai"]. Lưu ở `character_welfare.shop_week` (thứ Hai của tuần) và `shop_bought` (bộ ba mã cửa hàng, ô, đã mua; migration
  0054), cùng giao dịch với túi; tuần khác thì coi như chưa mua (không có việc chạy lúc 0 giờ). Mua nhiều món một lần được, tới
  số còn lại. Hết lượt: "Đã hết lượt mua tuần này" [Code 1.2.0, `com.mh.t.sqaa.c`]; xin nhiều hơn số còn: "Tuần này chỉ còn mua
  được N <tên>" [project đặt].
- **Trả lời**: túi (BagSlots), rồi Shop mới của NPC (đuôi còn/giới hạn đã trừ), rồi Notice "Đã mua <tên>" (một món) hay "Đã mua
  N <tên>" [Đo DS1: `s2c/1187` × 2, `s2c/1190`, `s2c/1111`, `s2c/1256` "Đã mua Đá cấp 5"; câu nhiều món project đặt]. Cửa
  hàng không giới hạn giữ câu cũ "Bạn vừa mua thành công! …" và không gửi lại Shop.
- **Gói** (giao thức 10): Shop có `u32 vật phẩm làm tiền` sau tên mỗi cửa hàng và đuôi `u16 k` + k × `(u16 còn, u16 giới
  hạn)` sau các dòng, k = 0 hay số dòng [Đo DS1: đuôi `i32 n` + n × (còn, giới hạn) của `s2c/1190`]. Client Unity: ô hàng ghi
  "còn/giới hạn" góc dưới-phải, "Hết" đỏ và hình tối (×0,45) khi hết lượt, ô tiền là số Lệnh bài trong túi
  ([hud-windows.md](../../../docs/app/hud-windows.md#cửa-hàng-lôi-đài-giới-hạn-tuần)).
- Kiểm lúc nạp: `pay_item` có thật, `currency` của cửa hàng vẫn phải là 0 hay 2 (dù các dòng không dùng), giá bằng vật phẩm 1–999; dòng bán bằng vật phẩm không so với giá NPC mua lại.
- Test: `crates/core/src/shops/tests.rs` (`arena_shop_is_paid_in_tokens_with_weekly_limits`,
  `unlimited_shops_send_no_weekly_tail`, `bad_pay_item_is_reported`), `tests/arena_shop_tcp.rs` (mua, chồng khoá trừ trước, món
  khoá, thứ tự gói, quá lượt, hết lượt, thiếu Lệnh bài, đăng nhập lại vẫn hết lượt, sang thứ Hai lượt về đầy; bộ nhớ và
  PostgreSQL), vector "s2c ShopWeekly".

## Khoá, tiền riêng từng dòng, sắp theo giá

Của project, đặt 10/12 theo yêu cầu người dùng; không đổi gói Shop (client đã đọc loại tiền theo từng dòng).

```toml
[[shop]]
id = 14
pay_item = 716
sort_price = true      # gửi các dòng theo loại tiền (Xu, Kim, vật phẩm) rồi giá tăng dần; thiếu: theo thứ tự rows
rows = [
  { slot = 1000000003, item = 415, price = 3, week = 3 },                              # Lệnh bài, khoá như cũ
  { slot = 1000000005, item = 16, price = 500, currency = 2, lock_rate = 0 },           # trả Kim, không khoá
  { slot = 1000000006, item = 21, price = 10, lock_rate = 3000 },                       # 30% món ra khoá
]
```

- **`lock_rate`** (phần vạn, 0–10 000, `shops::LOCK_SCALE`): tỉ lệ món mua về khoá giao dịch. 10 000 luôn khoá, 0 không khoá,
  ở giữa thì **mỗi món bốc riêng** (mua 5 bình 30% thì có thể ra 2 khoá, 3 không khoá, thành hai chồng). Không có: theo tiền trả
  (`Pay::default_lock`: trả bằng vật phẩm thì khoá, Xu hay Kim thì không). Số ngẫu nhiên chỉ lấy khi tỉ lệ lưng
  chừng (`sells_random_lock`, handler lấy trước như mã bốc chỉ số trang bị), nên mua thuốc không làm lệch dãy số của Pháp sư.
- **`currency` của dòng** thắng `pay_item` của cửa hàng (`shops::pay_of`): cửa hàng trả bằng Lệnh bài vẫn có dòng trả Xu
  hay Kim. Dòng đó theo luật giá của tiền ấy (1..`XU_MAX`, Xu không rẻ hơn giá NPC mua lại), không theo giới hạn 999 của vật
  phẩm. Client: giá và icon tiền của dòng đúng; ô tiền trên cùng của cửa hàng vật phẩm vẫn chỉ hiện số vật phẩm trong túi.
- **`sort_price`**: `of_npc` sắp ổn định theo (mã tiền trên dây: Xu 0, Kim 2, vật phẩm 3; rồi giá); cùng tiền cùng giá giữ thứ tự `rows`. Ô (số gửi khi mua)
  không đổi nên Buy vẫn khớp.
- Kiểm lúc nạp: `lock_rate` ≤ 10 000.
- Trang quản trị (Cửa hàng NPC): cột Vị trí (gõ số hay kéo tay nắm, thư viện dnd-kit), nút Sắp xếp (giá tăng / giảm, cấp món,
  tên, thứ tự mặc định), công tắc "Luôn sắp theo giá", cột Khóa bốn kiểu (Theo tiền trả, Luôn khóa, Không khóa, Ngẫu nhiên với
  vòng tròn kéo %), cột Ô ẩn sau "Hiện cột Ô (nâng cao)".
- Test: `crates/core/src/shops/tests.rs` (`lock_rate_sets_the_lock_per_row`,
  `a_middle_lock_rate_rolls_each_item_and_splits_the_stack`, `rows_of_a_token_shop_may_pay_in_a_wallet_currency`,
  `sort_price_sends_rows_by_currency_then_price`, `a_lock_rate_over_the_scale_is_reported`), admin `src/lib/shops.test.ts`.

## Kim

**Kim** là tiền thứ hai của bản làm lại (cùng Xu), tức tiền **Lượng** của game gốc, đổi tên ngày 09/12 [project đặt, chủ game chọn]. Chỉ đổi chữ người chơi và quản trị viên nhìn thấy (tên tiền, "Đổi Kim", "Cửa hàng [Kim]", "Nạp Kim", "Không đủ Kim để thực hiện"...) và icon (đồng vàng chữ K `unclassified/m-kim`, icon vật phẩm 42 `i191`). Mã vật phẩm 42, loại tiền 2, tên trường, cột DB, tên mục cấu hình và tên gói vẫn là `kim` (`kim_exchange`, `KimMenu`, `characters.kim`...). Mọi tài liệu của `game-server` cũng ghi Kim, kể cả chỗ trích chữ của game gốc trong danh mục [item-catalog.md](item-catalog.md) và hai tệp `tools/item-*.json` (chữ nguyên văn "lượng" của game gốc xem ở `docs/app`, thư mục này giữ nguyên). Bản sửa cấu hình đã lưu được đổi chữ bằng migration 0061 ([storage.md](storage.md)).

## Đổi Kim

`[kim_exchange]`, Hương Lão Trần Bá 102: một lựa chọn "50 Kim nhận 50.000 Xu" (lời menu "Con muốn đổi gì."; game gốc còn lựa chọn nhận loại tiền khoá, bản này đã bỏ), chọn là đổi ngay, không hỏi lại, **không giới hạn mỗi ngày** (đo 41 lần liền, NP1). Báo "Bạn vừa nhận được 50.000 Xu" [Đo J3, G1]; thiếu Kim: "Không đủ Kim để thực hiện" [Đoán, game gốc chưa đo]. Vượt mức tối đa của ví thì từ chối, không cắt bớt. Trong hộp thoại NPC, dòng "Đổi Kim" của Hương Lão mở menu con này và chọn là đổi ngay ([Dòng server tự làm](npc-menu.md#dòng-server-tự-làm)); gói KimMenu (114) và KimExchange (115) vẫn có cho cửa sổ riêng.

```toml
[kim_exchange]
npc = 102        # 0: không có
kim = 50
xu = 50000       # số Xu nhận mỗi lần đổi
```

Lúc khởi động server kiểm: mã cửa hàng không trùng và khác 65535, NPC có thật, tên có và không quá dài, 1–65.535 dòng, ô không trùng, loại tiền 0 (Xu) hay 2 (Kim), số khác báo "currency phải là 0 (Xu) hay 2 (Kim)" (`pay_item` thì xem [Giới hạn tuần](#giới-hạn-tuần)), vật phẩm có thật, giá trong 1..=`XU_MAX`, `equip.gender` 0 hay 1; Đổi Kim có `kim` và `xu` khác 0.

## Sửa lúc chạy

Quản trị viên sửa được `[[shop]]` và `[kim_exchange]` lúc server đang chạy (màn Cửa hàng, `PUT /config/shops`, `PUT /config/kim_exchange`; [admin.md](admin.md#cấu-hình)). world.toml là mặc định, bản sửa lưu trong database, cùng các phép kiểm trên. Người chơi đang mở cửa hàng hay menu Đổi Kim lúc giá đổi thì lần mua đó bị từ chối với câu "Cửa hàng vừa cập nhật, hãy mở lại" [project đặt] và nhận lại cửa hàng mới (gói Shop hay KimMenu), không mua theo giá cũ. Giá lệch quá 50–200% giá mặc định thì trang quản trị cảnh báo (vẫn áp dụng được); cửa hàng trả bằng vật phẩm chỉ so với chính nó (không phải giá Xu), giá tối đa 999. Bản sửa **thay cả danh sách** cửa hàng: cửa hàng mới thêm vào world.toml (như Cửa hàng Lôi Đài, mã 14) không hiện trên server đã có bản sửa, tới khi xoá bản sửa hay thêm cửa hàng đó vào ([arena.md](arena.md#cửa-hàng-lôi-đài)). Màn Cửa hàng sửa được cả `pay_item` (ô Trả bằng → Vật phẩm) và `week` (cột Giới hạn tuần), hiện hiệu lực "trả bằng N × <món>", "tối đa N/tuần" ([admin.md](admin.md#cấu-hình)).

## Giá open beta

Đã áp dụng 30/11 (`tools/shops-from-docs.py`, `BETA_*`): Cửa hàng [Kim] theo giá dưới (hai mục đầu là giá của các dòng và cửa hàng trả bằng tiền khoá của game gốc, bản này không bán, giữ làm số đo); giá [Xu] và trang bị cấp khác vẫn theo bảng bản alpha (chưa đo lại). Từ 03/12 Giáp và Trang sức theo đủ bảng open beta (mục trên); Vũ khí, Nón vẫn như câu trước. Cửa hàng [Kim] bán 20/23 dòng đo được và 1 dòng thêm: món server chưa có công dụng (Bùa Tự Động) chưa bán; Ẩn Binh Phù 7 và 30 ngày dùng được từ 16/12 ([khoá EXP](items.md#khoá-exp)), chủ game tự thêm vào cửa hàng trong admin; Khai Linh Đan (30 Kim, ô 565), Tẩy Linh Phù (50 Kim, ô 566) bán từ 04/12 cho Linh thú ([smith.md](smith.md#linh-thú)); Định Linh Phù không bán (Tẩy Linh đưa thú về +0, không giữ dòng nào: chưa có công dụng); Hỏa / Lôi / Thủy Linh Châu (30 Kim, ô 493–495) bán từ 04/12 cho Đổi hệ trang bị ([smith.md](smith.md#đổi-hệ-trang-bị)); Vé may mắn (5 Kim) bán từ 02/12; Tẩy Tủy Đan, Tẩy Kinh Đan (30 Kim), Túi vải cấp 1, 2, 4 (10 Kim), cấp 5 (20 Kim) bán từ 01/12 đúng ô và giá đo. **Túi vải cấp 3** (619) bán 10 Kim ở ô 567, ngay sau cấp 2 (`PROJECT_KIM` của `tools/shops-from-docs.py`) [project đặt, 03/12: người dùng chọn bán vì game gốc không có nguồn cấp 3 đã thấy]: game gốc không bán cấp 3, mà cấp 4 phải dùng sau cấp 3 ([Túi vải](items.md#túi-vải)). Ô 567 là chỗ trống giữa ô 566 (Tẩy Linh Phù) và 568 (Bùa Tự Động) của bảng open beta, không dòng hàng nào khác dùng; game gốc để gì ở ô đó thì chưa biết. Giá đo trên open beta [Đo]:

- **Lái Buôn, Dược phẩm** (log app 20–25/11; không bán ở bản này): dòng trả bằng tiền khoá: Búa Sửa Chữa 500 (73 lần, 23 nick; world.toml 80), Hoàn Linh Dược, Kim Đan Dược 1.000 (world.toml 120).
- **Trang bị cấp 51 ở các cửa hàng trả bằng tiền khoá** (log app 21–24/11, 48 lần; không bán ở bản này): Nón 18.800, Áo, Giày 20.700, Nhẫn, Dây chuyền 23.500, Vũ khí 26.300 (world.toml giữ giá alpha theo từng món).
- **Cửa hàng [Kim]** (`s2c/1190` đọc 30/11, nick cấp 121, 23 dòng): Tăng Kinh Nghiệm 7; Tẩy Tủy Đan, Tẩy Kinh Đan, Khai Linh Đan 30; Tẩy Linh Phù 50; Bùa Tự Động 1 giờ 1; Ẩn Binh Phù 7 ngày 15, 30 ngày 50 (món mới của bảng it1 bản 33); Bùa bảo vệ sơ / trung / cao / siêu cấp 10 / 45 / 75 / 250; Vé may mắn 5; Túi vải cấp 1, 2, 4 10, cấp 5 20 (game gốc không bán cấp 3; server bán thêm, xem trên); Chuyển hoá sơ / trung / cao cấp 30 / 75 / 250; Hỏa / Lôi / Thủy Linh Châu 30 Kim.
  - Thêm của project (21/12): Tẩy Vũ Phù (831, ô 576) và Tẩy Diện Phù (832, ô 577), 10 Kim, khoá, cho [Tẩy cánh, cải trang](smith.md#tẩy-cánh-cải-trang). Bảng `shops` đã sửa trong admin thay cả danh sách nên không tự có hai dòng này: thêm tay ở admin.
