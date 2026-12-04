# Cửa hàng, Đổi lượng

Thay mục "Cửa hàng của game gốc, Đổi lượng" của README cũ (và các dòng Cửa hàng của mục "Vật phẩm, trang bị, chỉ số, cửa hàng"). Luật thuần ở `crates/core/src/shops/`, gói ở `crates/server/src/handlers/smith.rs` và `crates/server/src/packets/smith.rs`.

## Cửa hàng của game gốc

Lái Buôn (106) và Bà Tư Hạnh (103) bán đúng 14 cửa hàng của game gốc ([15-shops](../../../docs/app/events/15-shops.md)), mỗi cửa hàng một khối `[[shop]]` ở cuối `data/world.toml`, **sinh** bằng `python3 game-server/tools/shops-from-docs.py` từ bảng của 15-shops.md (sinh từ byte của `s2c/1190`) và `data/items.json`.

```toml
[[shop]]
id = 6                # mã cửa hàng của game gốc (byte đầu của s2c/1190, 0–13)
npc = 106
name = "Dược phẩm"    # như dòng menu
currency = 0          # loại tiền mặc định của các dòng: 0 Xu, 1 Xu khóa, 2 Lượng
rows = [
  { slot = 0, item = 0, price = 109 },                 # slot: ô cửa hàng (số gửi trong c2s/1190, không phải mã vật phẩm)
  { slot = 4, item = 0, price = 120, currency = 1 },   # dòng có loại tiền riêng (Dược phẩm có cả dòng Xu lẫn Xu khóa)
]
```

| NPC | Cửa hàng (mã) | Dòng |
|---|---|---:|
| Lái Buôn | Vũ khí [Xu] (0), Vũ khí [Xu khóa] (7), Dược phẩm (6), Cửa hàng [Lượng] (8) | 26, 26, 6, 14 |
| Bà Tư Hạnh | Nón Nam, Nón Nữ, Giáp Nam, Giáp Nữ, Trang sức, mỗi loại [Xu] (1–5) và [Xu khóa] (9–13) | 12, 11, 22, 22, 25 [Xu] / 24 [Xu khóa] |

- **Giá, ô, loại tiền** đúng từng dòng đo được (256 dòng bán, thêm 1 dòng của project: Túi vải cấp 3, mục dưới). Dòng chưa bán vì server chưa có công dụng (danh sách `SKIP` của `tools/shops-from-docs.py`): Bình Huyết Linh (Rỗng), Băng Tâm ở Dược phẩm và 8 dòng của Cửa hàng [Lượng] (mục dưới). Tẩy Tủy Đan, Tẩy Kinh Đan, Túi vải bán từ 01/12 khi đã dùng được ([Túi vải](items.md#túi-vải), [Tẩy điểm](characters.md#tẩy-điểm)); Vé may mắn bán từ 02/12 ([Lật hình may mắn](lucky.md)).
- **Giày, Dây chuyền** (từ 03/12, như open beta: [Giày và Dây chuyền](../../../docs/app/events/15-shops.md#open-beta-giày-và-dây-chuyền-0312)): Giáp Nam/Nữ bán thêm 11 Giày theo giới, mỗi đôi ngay sau Áo cùng bậc; dòng "Nhẫn" của Bà Tư Hạnh đổi tên **"Trang sức"** (menu, tên cửa hàng, bảng tên cửa sổ), bán thêm 12 Dây chuyền, mỗi cái ngay sau Nhẫn cùng bậc; Trang sức [Xu] có thêm Luyện Ngục Tầng 1 (375, sinh lực 50) giá 5.000 Xu ở ô 564. Sáu cửa hàng này lấy đúng ô và giá open beta (Giáp [Xu] 240 / 1.680 / 18.800, [Xu khóa] 260 / 1.850 / 20.700; Trang sức [Xu] 270 / 1.910 / 21.400, [Xu khóa] 300 / 2.100 / 23.500 theo bậc 1 / 21 / 51), thay giá alpha. Các Giày, Dây chuyền đã có định nghĩa từ `tools/items-from-data.py` (chỉ số theo đồ thật), không sinh lại.
- **Khoá**: món mua bằng **Xu khóa** bị khoá giao dịch; bằng Xu hay Lượng thì không [Đo, Cẩm nang]. Trang bị mua về mang **hệ của người mua** [Cẩm nang: "luôn đúng hệ của người mua"; đo 1 món].
- **Trang bị** mua từng cái: số lượng khác 1 thì "Số lượng không chính xác!" (game gốc trả đúng câu này khi mua 10 Đá cấp 6 lúc đá chưa chồng được, O1). Món chồng được mua tới 999 một lần.
- Câu báo như game: "Bạn vừa mua thành công! 1 Nhẫn Trơn", "Không đủ Xu để thực hiện" (P5; với Xu khóa, Lượng là đoán theo câu đó), "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (J3).
- Phải đứng gần NPC (3 ô), như nói chuyện (game gốc mua được ở mọi chỗ trong M1).
- **71 trang bị** của cửa hàng (bậc 1, 21, 51) sinh cùng: tên, mã, ô mặc, cấp mặc, `gender` (Nón Nam/Nữ, Giáp Nam/Nữ), độ bền của items.json. **Chỉ số chính = giữa khoảng đo được** (Vũ khí sức tấn công 9 / 16 / 27, Nón phòng thủ 4 / 9 / 15, Giáp 7 / 11 / 16, Nhẫn sức tấn công 7 / 11 / 15); game gốc bốc ngẫu nhiên trong khoảng và thêm một chỉ số phụ ngẫu nhiên (Nhẫn Trơn J1: +1% chí mạng), ở đây cố định, không có phụ [Đoán]. Món đã có từ trước (đồ thưởng nhiệm vụ của `tools/world-from-data.py`, nay cũng có `gender`) giữ định nghĩa cũ. Không có giá bán lại (game gốc không có NPC mua lại đồ).

## Cửa hàng của bộ mẫu, bán lại

- `shop = [...]` của NPC (bộ mẫu `tests/sample-world.toml`) vẫn dùng được: một cửa hàng mã 65535 (`NPC_LIST_SHOP`, đứng sau các `[[shop]]` của NPC đó), bán bằng Xu theo `price` của vật phẩm, ô là mã vật phẩm.
- Bán lại cho NPC (Sell, `inventory::sell`) là của project, theo `sell` của vật phẩm; game gốc không có. Chỉ món có `sell` > 0.
- Dòng bán bằng Xu không được rẻ hơn giá NPC mua lại (`sell`), không thì mua bán vòng sinh Xu mãi; server kiểm lúc khởi động.

## Đổi lượng

`[luong_exchange]`, Hương Lão Trần Bá 102: "50 lượng nhận 50.000 Xu" hoặc "50 lượng nhận 55.000 Xu khóa" (lời menu "Con muốn đổi gì."), chọn là đổi ngay, không hỏi lại, **không giới hạn mỗi ngày** (đo 41 lần liền, NP1). Báo "Bạn vừa nhận được 55.000 Xu khóa" [Đo J3, G1]; thiếu Lượng: "Không đủ Lượng để thực hiện" [Đoán, game gốc chưa đo]. Vượt mức tối đa của ví thì từ chối, không cắt bớt. Trong hộp thoại NPC, dòng "Đổi lượng" của Hương Lão mở menu con này và chọn là đổi ngay ([Dòng server tự làm](npc-menu.md#dòng-server-tự-làm)); gói LuongMenu (114) và LuongExchange (115) vẫn có cho cửa sổ riêng.

```toml
[luong_exchange]
npc = 102        # 0: không có
luong = 50
xu = 50000       # 0: không có lựa chọn này
xu_khoa = 55000
```

Lúc khởi động server kiểm: mã cửa hàng không trùng và khác 65535, NPC có thật, tên có và không quá dài, 1–65.535 dòng, ô không trùng, loại tiền 0–2, vật phẩm có thật, giá trong 1..=`XU_MAX`, `equip.gender` 0 hay 1; Đổi lượng có `luong` và ít nhất một trong `xu`, `xu_khoa`.

## Sửa lúc chạy

Quản trị viên sửa được `[[shop]]` và `[luong_exchange]` lúc server đang chạy (màn Cửa hàng, `PUT /config/shops`, `PUT /config/luong_exchange`; [admin.md](admin.md#cấu-hình)). world.toml là mặc định, bản sửa lưu trong database, cùng các phép kiểm trên. Người chơi đang mở cửa hàng hay menu Đổi lượng lúc giá đổi thì lần mua đó bị từ chối với câu "Cửa hàng vừa cập nhật, hãy mở lại" [project đặt] và nhận lại cửa hàng mới (gói Shop hay LuongMenu), không mua theo giá cũ. Giá lệch quá 50–200% giá mặc định, hay Xu khóa rẻ hơn tỉ lệ Xu khóa/Xu thấp nhất đang có, thì trang quản trị cảnh báo (vẫn áp dụng được).

## Giá open beta

Đã áp dụng 30/11 (`tools/shops-from-docs.py`, `BETA_*`): Dược phẩm [Xu khóa], trang bị cấp 51 [Xu khóa] và cả Cửa hàng [Lượng] theo giá dưới; giá [Xu] và trang bị cấp khác vẫn theo bảng bản alpha (chưa đo lại). Từ 03/12 Giáp và Trang sức theo đủ bảng open beta (mục trên); Vũ khí, Nón vẫn như câu trước. Cửa hàng [Lượng] bán 20/23 dòng đo được và 2 dòng thêm: món server chưa có công dụng (Bùa Tự Động, Ẩn Binh Phù 7 và 30 ngày) chưa bán; Khai Linh Đan (30 Lượng, ô 565), Tẩy Linh Phù (50 Lượng, ô 566) bán từ 04/12 cho Linh thú ([smith.md](smith.md#linh-thú)), cùng **Định Linh Phù** 50 Lượng ở ô 573 ngay sau Tẩy Linh Phù (`PROJECT_LUONG`) [project đặt, 04/12: game gốc chưa thấy nguồn, ô 573 là ô kế ô cuối 572 của bảng open beta]; Hỏa / Lôi / Thủy Linh Châu (30 Lượng, ô 493–495) bán từ 04/12 cho Đổi hệ trang bị ([smith.md](smith.md#đổi-hệ-trang-bị)); Vé may mắn (5 Lượng) bán từ 02/12; Tẩy Tủy Đan, Tẩy Kinh Đan (30 Lượng), Túi vải cấp 1, 2, 4 (10 Lượng), cấp 5 (20 Lượng) bán từ 01/12 đúng ô và giá đo. **Túi vải cấp 3** (619) bán 10 Lượng ở ô 567, ngay sau cấp 2 (`PROJECT_LUONG` của `tools/shops-from-docs.py`) [project đặt, 03/12: người dùng chọn bán vì game gốc không có nguồn cấp 3 đã thấy]: game gốc không bán cấp 3, mà cấp 4 phải dùng sau cấp 3 ([Túi vải](items.md#túi-vải)). Ô 567 là chỗ trống giữa ô 566 (Tẩy Linh Phù) và 568 (Bùa Tự Động) của bảng open beta, không dòng hàng nào khác dùng; game gốc để gì ở ô đó thì chưa biết. Giá đo trên open beta [Đo]:

- **Lái Buôn, Dược phẩm** (log app 20–25/11): Búa Sửa Chữa 500 Xu khóa (73 lần, 23 nick; world.toml 80), Hoàn Linh Dược, Kim Đan Dược 1.000 Xu khóa (world.toml 120).
- **Trang bị cấp 51 [Xu khóa]** (log app 21–24/11, 48 lần): Nón 18.800, Áo, Giày 20.700, Nhẫn, Dây chuyền 23.500, Vũ khí 26.300 (world.toml giữ giá alpha theo từng món).
- **Cửa hàng [Lượng]** (`s2c/1190` đọc 30/11, nick cấp 121, 23 dòng): Tăng Kinh Nghiệm 7; Tẩy Tủy Đan, Tẩy Kinh Đan, Khai Linh Đan 30; Tẩy Linh Phù 50; Bùa Tự Động 1 giờ 1; Ẩn Binh Phù 7 ngày 15, 30 ngày 50 (món mới của bảng it1 bản 33); Bùa bảo vệ sơ / trung / cao / siêu cấp 10 / 45 / 75 / 250; Vé may mắn 5; Túi vải cấp 1, 2, 4 10, cấp 5 20 (game gốc không bán cấp 3; server bán thêm, xem trên); Chuyển hoá sơ / trung / cao cấp 30 / 75 / 250; Hỏa / Lôi / Thủy Linh Châu 30 Lượng.
