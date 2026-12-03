# Chế tạo

Luật thuần ở `crates/core/src/craft/` (bảng `[[craft]]`), gói ở `crates/server/src/packets/craft/`, nối với kết nối ở
`crates/server/src/handlers/craft.rs`. Điều tra: [16-upgrade.md](../../../docs/app/events/16-upgrade.md#chế-tạo).

Nhãn: **[Đo]** số đo trên game gốc, **[Đoán]**; "project đặt" là luật riêng của server này.

> **Game gốc đã đổi (CR1, 03/12), server chưa theo.** Bảng dưới theo số đo tháng 11 (J3, O1). Ngày 03/12 game gốc có
> thêm Giày, Dây chuyền; phí khác theo loại (Nón 1.710/18.900/64.300, Áo và Giày 1.890/20.800/70.700, Vũ khí
> 2.400/26.500/90.000, Nhẫn và Dây chuyền 2.140/23.700/80.400); Bậc I trả bằng Xu khóa hoặc Xu, dùng Xu khóa thì món ra
> khoá giao dịch; cánh, Băng Kiếm dùng Kim, Huyết khoá trước và khi đó món ra khoá; menu Chế tạo bỏ dòng Đổi Băng Tâm,
> thêm Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục, Linh thú. Chi tiết:
> [16-upgrade.md](../../../docs/app/events/16-upgrade.md#chế-tạo-sau-cập-nhật-cr1).

## Công thức

| Mã | Món | Nguyên liệu mỗi lần | Phí | Cấp cần | Tỉ lệ | Món ra |
|---|---|---|---|---|---|---|
| 1–3 | Nón Bậc I, II, III | 24 Da + 24 Linh Thạch Bậc 1, 2, 3 | 2.400, 26.500, 90.000 Xu | 21, 51, 101 | 100% | một Nón ngẫu nhiên cấp 21, 51, 101 |
| 4–6 | Áo Bậc I, II, III | 24 Da + 24 Gỗ | như trên | như trên | 100% | một Áo |
| 7–9 | Vũ khí Bậc I, II, III | 24 Quặng + 24 Gỗ | như trên | như trên | 100% | một Vũ khí |
| 10–12 | Nhẫn Bậc I, II, III | 24 Quặng + 24 Linh Thạch | như trên | như trên | 100% | một Nhẫn |
| 13, 14 | Cánh Tiên, Cánh Quỷ | 1 Lông Vũ / Vuốt Quỷ + 100 Kim Thạch + 100 Huyết Thạch | không | | 50% | Cánh Tiên / Cánh Quỷ |
| 15 | Băng Kiếm | 20 Băng Tâm + 30 Kim Thạch + 30 Huyết Thạch | không | | 100% | Băng Kiếm |
| 16 | Đổi Bình Huyết Linh (Rỗng) | 8 Băng Tâm | không | | 100% | 1 Bình Huyết Linh (Rỗng), đã khoá; làm 1, nhiều hay hết lần |

- Trang bị [Đo menu J3, chế thật O1 (Nhẫn Bậc I, cấp 31)]: phí và nguyên liệu đúng như bảng; cấp 51, 101 của Bậc II,
  III đo được ("Cần đạt cấp 51 mới chế tạo được Áo Bậc II"), cấp 21 của Bậc I [Đoán]. Server lấy đúng 24 mỗi loại.
  Phí trả bằng **Xu** (O1: 15.103.600 → 15.101.200).
- Món ra: một trang bị ngẫu nhiên của ô đó ở cấp mặc của bậc, **đúng giới tính** nhân vật [Đoán], hệ ngẫu nhiên, chưa
  khoá [Đo O1], phẩm chất **Quý** [Đoán: một mẫu O1 Quý], có mã bốc chỉ số riêng
  ([items.md](items.md#chỉ-số-riêng-từng-món)). Game gốc: "Đồ chế tạo: có cơ hội có thưởng hệ và thưởng bộ" [Cẩm nang]
  (O1: "+5% chỉ số trang bị" đúng hệ): server chưa có hai thưởng này.
- Cánh [Đo lời cửa sổ]: thất bại mất 1 mảnh, 50 Kim Thạch, 50 Huyết Thạch (thay cho cả nguyên liệu). Cánh mặc vào ô
  cánh (ô `wing`, [items.md](items.md)).
- Băng Kiếm [Đo lời cửa sổ], ra chưa khoá; chỉ số cố định của bảng vật phẩm.
- Đổi Băng Tâm [Đo O1]: "Đã đổi 8 Băng Tâm lấy 1 Bình Huyết Linh (Rỗng)"; thiếu: "Cần 8 Băng Tâm để đổi 1 Bình Huyết Linh
  (Rỗng)" [Đo J3]. Game có Đổi 1, 5 hay hết: gói Craft gửi số lần (0 là hết, tối đa 999).

## Luật

| Luật | Server |
|---|---|
| Chỗ | Đứng gần Pháp sư (như mọi việc của Pháp sư), không trong trận |
| Thiếu nguyên liệu hay Xu | Trang bị: "Cần chọn đủ 2 loại nguyên liệu và Xu" [Đo O1, phần sau dấu … chưa đọc được]; Đổi Băng Tâm như trên; cánh, Băng Kiếm: "Cần … để chế tạo …" (project đặt). Không mất gì |
| Thiếu cấp | "Cần đạt cấp N mới chế tạo được X" [Đo], không mất gì |
| Thành công | Mất nguyên liệu và phí, món vào túi; "Bạn vừa nhận được Nhẫn Thái Cực" [Đo O1] |
| Thất bại | Mất `fail_lose` (rỗng thì mất nguyên liệu) và phí; "Chế tạo X thất bại, mất …" (project đặt) |
| Túi đầy | Nguyên liệu lấy ra trước, rồi mới thêm món: hết chỗ thì "Rương đồ không đủ ô trống" và không đổi gì |

Mọi bước chạy trong transaction của nhân vật (`act`). Số ngẫu nhiên: một số từ `Rng` của kết nối làm seed cho cả lần
chế (tỉ lệ, chọn món, hệ, mã bốc), chỉ lấy khi công thức cần (tỉ lệ dưới 100% hay ra trang bị ngẫu nhiên).

## Cấu hình

Sửa lúc chạy: khoá cấu hình `crafts` của trang quản trị (cả danh sách `[[craft]]`, màn **Chế tạo**, [admin.md](admin.md#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)). Giữ `id`: client gửi mã công thức; người đang mở bảng công thức cũ mà công thức bị bỏ thì nhận Notice như công thức không có.

```toml
[[craft]]
id = 10
group = 0                                  # 0 trang bị, 1 cánh, 2 Băng Kiếm, 3 đổi Băng Tâm
name = "Nhẫn Bậc I"
inputs = [[598, 24], [610, 24]]            # [mã, số] mỗi lần
xu = 2400                                  # phí mỗi lần, Xu
level = 21                                 # cấp nhân vật cần
output = { slot = "ring", level = 21 }     # hay { item = 393, qty = 1 }
quality = 2                                # phẩm chất trang bị ngẫu nhiên
# rate = 50, fail_lose = [[13, 1], [9, 50]], locked = true, repeat = true
```

Lúc khởi động server kiểm: mã không trùng, có tên, nhóm 0..=3, 1–8 nguyên liệu có thật (×1–999), phí ≤ `XU_MAX`, tỉ lệ
1–100, phẩm chất 0..=3, món ra đúng một trong `item` (có thật) và `slot` (có trang bị không cố định của ô và cấp đó).
