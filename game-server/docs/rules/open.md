# Đập trứng, mở rương

Luật thuần ở `crates/core/src/open/` (bảng `[[open]]`, chọn quà, đập), gói ở `crates/server/src/packets/open/`, nối với kết nối ở `crates/server/src/handlers/open.rs`. Danh mục món: [item-catalog.md](item-catalog.md).

Nhãn: **[Đo]** số đo trên game gốc, **[Code]** đọc từ binary client 1.1.2, **[Đoán]**; "project đặt" là luật riêng của server này.

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Nút | Món loại 29 (trứng, bảo rương) có nút **Mở** trong popup vật phẩm, gửi `c2s/51` i32 ô [Code `com.g.l.sqa.a` @0x321d238] | OpenItem `u8 ô` |
| Bảng phí | `s2c/1272`: `i16 n; n × {i32 mã; i32 phí; u8 tiền}` (1 Xu, 0 Xu khóa), server đẩy lúc vào game [Code, mẫu ở 04-push.md] | OpenFees khi client hỏi (OpenFees rỗng); loại tiền theo mã của project (0 Xu, 1 Xu khóa, 2 Lượng) |
| Hỏi lại | Client hỏi "Đập 1 X mất N Xu/Xu khóa. Bạn có muốn đập không?"; phí 0 hay món không có trong bảng thì gửi ngay [Code] | client tự hỏi; server không giữ bước xác nhận |
| Thiếu tiền | Client chặn: "Bạn không đủ Xu khóa để đập trứng", "Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không" [Code] | server cũng kiểm, trả cùng chữ (không nạp); phí trả đúng loại tiền của bảng, Xu khóa không lấy thêm Xu |
| Thiếu chỗ | "Cần ít nhất 3 ô trống trong hành trang để đập trứng" [Đo] | cần 3 ô trống, cùng chữ |
| Kết quả | Trừ phí (`s2c/46`), "Bạn vừa nhận được 1 Huyết Thạch", món vào ô trống, "Đập Trứng Gà thành công, trừ 500 Xu khóa"; mỗi lần đúng **một** phần quà [Đo 1.443 lần] | OpenResult, Notice "Bạn vừa nhận được …", Notice "Đập … thành công, trừ …", CharacterInfo, BagSlots. Món nhận được đã khoá giao dịch [Đoán: như đồ rơi, quà] |
| Trong trận | | không được ("Đang trong trận") |
| Món không có trong bảng | | "X không mở được" (project đặt) |

Mọi bước chạy trong transaction của nhân vật (`act`): từ chối hay vượt trần tiền thì không đổi gì. Số ngẫu nhiên lấy từ `Rng` của kết nối (có seed khi test, như Pháp sư), hai số mỗi lần: một chọn phần quà theo `weight`, một chọn số lượng trong `min..=max`.

## Bảng quà đã đo

Log đập của app desktop (`cllt.db`, 01–27/11, 2.037 lần đập ghép được câu quà, 15–16 nick). [Đo]

| Món | Phí | Quà (phần trăm số lần) |
|---|---|---|
| Trứng Gà (10003), 1.876 lần | 500 Xu khóa | Xu khóa 250–400 (bốc đều, trung bình 326,6, không gấp đôi sau 22/11) 63,4%; 1 Búa Sửa Chữa 16,6%; 1 Kim Đan Dược 5,9%; 1 Hoàn Linh Dược 5,1%; 1 Đá cấp 3 4,6%; 1 Kim Thạch 2,0%; 1 Huyết Thạch 0,85%; 1 Băng Tâm 0,75%; 1 Trứng Linh Điểu 0,69%. Món luôn số lượng 1 |
| Trứng Linh Điểu (10004), 157 lần | 2.000 Xu khóa | Xu khóa 1.302–2.195 56,7%; 3–4 Búa 17,2%; 2–3 Hoàn Linh 10,2%; 2–3 Kim Đan 7,6%; 1 Đá cấp 4 3,8%; 1–2 Kim Thạch 3,2%; 1 Băng Tâm 1,3%. Không ra thú cưng |
| Trứng Thần Ưng (5), 3 lần | 5.000 Xu | 1, 1 và 2 Đá cấp 6; bảng thật chắc có nhiều phần hơn [Đoán] |
| Trứng Phượng Hoàng (6), 1 lần | 15.000 Xu | 2 Đá cấp 6 (chưa đủ để khai, chưa mở được) |

- Bảng phí `s2c/1272` đọc lại ngày 30/11 (nick cấp 121): đúng 5 món 3, 4, 5, 6, 12 với phí như trên và Trứng Thần Long 35.000 Xu. Rương, Bình Huyết Linh (Đầy) không có trong bảng: client gửi ngay, không hỏi phí. [Đo]
- Bảng cũ (1.320 lần của F3) ghi Xu khóa 250–434 và "2 Búa, 2 Hoàn Linh, 2 Kim Đan": không thấy trong 1.876 lần (434 có lẽ lẫn dòng nhặt Xu khóa có VIP).
- **Chưa mở được** (chưa đo bảng quà): Trứng Phượng Hoàng, Trứng Thần Long, Rương nguyên liệu hiếm, Lam Thiết / Tử Kim / Xích Long Bảo Rương, Rương Đá Nâng Cấp, Bình Huyết Linh (Đầy). Không có trong log app.
- Game gốc gửi `c2s/84` (Sử dụng) cho Trứng Gà cũng đập được (app Rust làm vậy, 16-upgrade.md); client gốc dùng `c2s/51`.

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

Lúc khởi động server kiểm: món có thật và không khai hai lần, `currency` 0–2, phí không quá `XU_MAX`, 1–50 phần quà và tổng `weight` > 0, quà có thật (hay tiền 40–42), `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền).
