# Đập trứng, mở rương

Luật thuần ở `crates/core/src/open/` (bảng `[[open]]`, chọn quà, đập), gói ở `crates/server/src/packets/open/`, nối với kết nối ở `crates/server/src/handlers/open.rs`. Danh mục món: [item-catalog.md](item-catalog.md).

Nhãn: **[Đo]** số đo trên game gốc, **[Code]** đọc từ binary client 1.1.2, **[Đoán]**; "project đặt" là luật riêng của server này.

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Nút | Món loại 29 (trứng, bảo rương) có nút **Mở** trong popup vật phẩm, gửi `c2s/51` i32 ô [Code `com.g.l.sqa.a` @0x321d238] | OpenItem `u8 ô` |
| Bảng phí | `s2c/1272`: `i16 n; n × {i32 mã; i32 phí; u8 tiền}` (1 Xu, 0 Xu khóa), server đẩy lúc vào game; chỉ 5 trứng có phí, rương và Bình Huyết Linh (Đầy) không có [Code, mẫu ở 04-push.md; Đo 30/11] | OpenFees khi client hỏi (OpenFees rỗng); loại tiền theo mã của project (0 Xu, 1 Xu khóa, 2 Lượng); chỉ món có phí > 0, như game gốc |
| Hỏi lại | Client hỏi "Đập 1 X mất N Xu/Xu khóa. Bạn có muốn đập không?"; phí 0 hay món không có trong bảng thì gửi ngay [Code] | client tự hỏi; server không giữ bước xác nhận |
| Thiếu tiền | Client chặn: "Bạn không đủ Xu khóa để đập trứng", "Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không" [Code] | server cũng kiểm, trả cùng chữ (không nạp); phí trả đúng loại tiền của bảng, Xu khóa không lấy thêm Xu |
| Thiếu chỗ | "Cần ít nhất 3 ô trống trong hành trang để đập trứng" [Đo] | cần 3 ô trống, cùng chữ |
| Kết quả | Trừ phí (`s2c/46`), "Bạn vừa nhận được 1 Huyết Thạch", món vào ô trống, "Đập Trứng Gà thành công, trừ 500 Xu khóa"; mỗi lần đúng **một** phần quà [Đo 1.443 lần] | OpenResult, Notice "Bạn vừa nhận được …", Notice "Đập … thành công, trừ …", CharacterInfo, BagSlots. Món nhận được đã khoá giao dịch [Đoán: như đồ rơi, quà]. Món phí 0 (rương, Bình Huyết Linh (Đầy)): câu cuối "Mở X thành công" (project đặt: game gốc chưa đo) |
| Cấp | Bảo rương có cấp mặc 51 (Lam Thiết), 101 (Tử Kim, Xích Long) trong bảng `it1`; mô tả "Cần cấp 51 để dùng" [Mô tả game] | `level` của `[[open]]`: thấp hơn thì "Cần đạt cấp 51 mới mở được Lam Thiết Bảo Rương" (project đặt, theo câu Chế tạo đã đo "Cần đạt cấp 51 mới chế tạo được Áo Bậc II"), không mất gì |
| Bảo rương | "1 trang bị +12 đúng hệ, đúng giới tính nhân vật; cấp 51 đến 100 ra trang bị cấp 51, từ cấp 101 ra trang bị cấp 101" (Lam Thiết; Tử Kim +14, Xích Long +16, đồ cấp 101) [Mô tả game] | quà `gear` (xem [Cấu hình](#cấu-hình)): bảng theo cấp nhân vật, lọc giới tính, bốc đều; món ra mang hệ nhân vật, cường hoá `plus`, phẩm chất `quality` (mặc định 1 Hiếm như đồ rơi), mã bốc chỉ số mới như đồ rơi (món có khoảng trong `[gear]`), độ bền đầy, đã khoá. Notice "Bạn vừa nhận được 1 Nón Thần Long +12" |
| Sử dụng | Game gốc nhận `c2s/84` cho Trứng Gà cũng đập [Đo, app Rust] | UseItem trên món có trong `[[open]]` mà không có `use` đi đường đập (OpenResult như OpenItem). Cả 11 món đều loại 29, client remake hiện nút Mở và gửi OpenItem |
| Trong trận | | không được ("Đang trong trận") |
| Món không có trong bảng | | "X không mở được" (project đặt) |

Mọi bước chạy trong transaction của nhân vật (`act`): từ chối hay vượt trần tiền thì không đổi gì. Số ngẫu nhiên lấy từ `Rng` của kết nối (có seed khi test, như Pháp sư), hai số mỗi lần: một chọn phần quà theo `weight`, một chọn số lượng trong `min..=max`.

## Bảng quà

### Đã đo

Log đập của app desktop (`cllt.db`, 01–27/11, 2.037 lần đập ghép được câu quà, 15–16 nick). [Đo]

| Món | Phí | Quà (phần trăm số lần) |
|---|---|---|
| Trứng Gà (10003), 1.876 lần | 500 Xu khóa | Xu khóa 250–400 (bốc đều, trung bình 326,6, không gấp đôi sau 22/11) 63,4%; 1 Búa Sửa Chữa 16,6%; 1 Kim Đan Dược 5,9%; 1 Hoàn Linh Dược 5,1%; 1 Đá cấp 3 4,6%; 1 Kim Thạch 2,0%; 1 Huyết Thạch 0,85%; 1 Băng Tâm 0,75%; 1 Trứng Linh Điểu 0,69%. Món luôn số lượng 1 |
| Trứng Linh Điểu (10004), 157 lần | 2.000 Xu khóa | Xu khóa 1.302–2.195 56,7%; 3–4 Búa 17,2%; 2–3 Hoàn Linh 10,2%; 2–3 Kim Đan 7,6%; 1 Đá cấp 4 3,8%; 1–2 Kim Thạch 3,2%; 1 Băng Tâm 1,3%. Không ra thú cưng |
| Trứng Thần Ưng (5), 3 lần | 5.000 Xu | 1, 1 và 2 Đá cấp 6; bảng thật chắc có nhiều phần hơn [Đoán] |
| Trứng Phượng Hoàng (6), 1 lần | 15.000 Xu | 2 Đá cấp 6 (chưa đủ để khai, chưa mở được) |

- Bảng phí `s2c/1272` đọc lại ngày 30/11 (nick cấp 121): đúng 5 món 3, 4, 5, 6, 12 với phí như trên và Trứng Thần Long 35.000 Xu. Rương, Bình Huyết Linh (Đầy) không có trong bảng: client gửi ngay, không hỏi phí. [Đo]
- Bảng cũ (1.320 lần của F3) ghi Xu khóa 250–434 và "2 Búa, 2 Hoàn Linh, 2 Kim Đan": không thấy trong 1.876 lần (434 có lẽ lẫn dòng nhặt Xu khóa có VIP).
- Trứng Phượng Hoàng, Trứng Thần Long, các rương, Bình Huyết Linh (Đầy): chưa đo bảng quà (không có trong log app); server dùng bảng project đặt dưới đây (measure-todo NV10).
- Game gốc gửi `c2s/84` (Sử dụng) cho Trứng Gà cũng đập được (app Rust làm vậy, 16-upgrade.md); client gốc dùng `c2s/51`.

### Project đặt

Phí theo `s2c/1272` [Đo]; quà theo mô tả game [Mô tả game], **tỉ lệ, số lượng và danh sách món là project đặt** (03/12), sửa trong `[[open]]` của `data/world.toml`. Không cho thú cưng (627–630) hay món chưa dùng được.

| Món | Phí | Cấp | Quà (phần trăm, một phần mỗi lần) |
|---|---|---|---|
| Trứng Phượng Hoàng (6) | 15.000 Xu | | 1–2 Đá cấp 6 70% (khớp lần đo duy nhất: 2 Đá cấp 6); 1 Đá cấp 7 25%; 1 Đá cấp 8 5% |
| Trứng Thần Long (12) | 35.000 Xu | | 1–2 Đá cấp 7 70%; 1 Đá cấp 8 30% |
| Bình Huyết Linh (Đầy) (17) | 0 | | 5–10 Kim Thạch 45%; 5–10 Huyết Thạch 45%; 1 Lông Vũ 5%; 1 Vuốt Quỷ 5%. Mô tả game kể nhiều món ("nhận Kim Thạch, Huyết Thạch và có cơ hội nhận Lông Vũ hoặc Vuốt Quỷ"); server cho đúng một phần như mọi trứng đã đo (lệch có chủ ý, chưa đo) |
| Rương nguyên liệu hiếm (642) | 0 | | 1 Lông Vũ 50%; 1 Vuốt Quỷ 50% |
| Rương Đá Nâng Cấp (730) | 0 | | 1 Đá cấp 6 70%; 1 Đá cấp 7 25%; 1 Đá cấp 8 5% |
| Lam Thiết Bảo Rương (720) | 0 | 51 | 1 trang bị +12: cấp nhân vật 51–100 bốc trong 57 món cấp 51 của `[[drop_band]]` 51–100, từ 101 bốc trong 33 món cấp 101 |
| Tử Kim Bảo Rương (721) | 0 | 101 | 1 trang bị cấp 101 +14 |
| Xích Long Bảo Rương (722) | 0 | 101 | 1 trang bị cấp 101 +16 |

Trang bị cấp 101 của bảo rương: nón 84, 87, 90, 93 (nam), 138, 141, 144 (nữ); áo 183, 186, 189, 192 (nam), 240, 243 (nữ); vũ khí 282, 288, 294, 297, 300, 303; nhẫn 381, 384, 387, 390; giày 692–695 (nam), 697, 698 (nữ); dây chuyền 712–715. Bỏ món "❓ Chưa điều tra" (135, 234, 237, 696, 699), cánh (chế tạo) và nhẫn Luyện Ngục 408. Nam có 26 món, nữ 21 món để bốc.

## Cấu hình

```toml
[[open]]
item = 10003          # món đập được
fee = 500
currency = 1          # 0 Xu, 1 Xu khóa, 2 Lượng
gifts = [
  { weight = 634, item = 41, min = 250, max = 400 },   # 41: Xu khóa vào ví
  { weight = 166, item = 10002 },                      # min, max mặc định 1
]
```

Bảo rương: `level` và quà `gear` (viết bằng bảng TOML nhiều dòng vì bảng inline không xuống dòng được):

```toml
[[open]]
item = 720
fee = 0
currency = 0
level = 51            # cấp nhân vật thấp nhất được mở; 0 hay bỏ là không đòi

[[open.gifts]]
weight = 1

[open.gifts.gear]
plus = 12             # cường hoá của món ra
# quality = 1         # mặc định 1 (Hiếm), như đồ rơi

[[open.gifts.gear.pools]]
min_level = 51        # bảng dùng cho nhân vật cấp ≥ 51 (tới bảng sau)
items = [60, 63, 111, 277]

[[open.gifts.gear.pools]]
min_level = 101
items = [84, 138, 282]
```

Một lần mở: bảng là dòng cuối có `min_level` ≤ cấp nhân vật; lọc món mặc được của giới tính nhân vật (`appearance[0]`, món không giới tính luôn được); bốc đều. Ba số ngẫu nhiên mỗi lần đập: chọn phần quà, chọn số lượng (hay món của quà `gear`), mã bốc chỉ số.

Lúc khởi động server kiểm: món có thật và không khai hai lần, `currency` 0–2, phí không quá `XU_MAX`, `level` tối đa 1.000, 1–50 phần quà và tổng `weight` > 0, mỗi phần quà đúng một trong `item`, `gear`; quà `item` có thật (hay tiền 40–42), `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền). Quà `gear`: không khai `min`, `max`; `plus` 0–16, `quality` 0–3; 1–20 bảng, `min_level` tăng dần, bảng đầu không cao hơn `level` của món; mỗi bảng 1–200 món, món là trang bị (không thú cưng, không cánh) có cấp mặc không quá `min_level`, có ít nhất một món cho nam và một món cho nữ.
