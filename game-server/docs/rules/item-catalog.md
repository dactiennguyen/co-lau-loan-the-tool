# Danh mục vật phẩm

Sinh bằng `tools/items-catalog.py`, đừng sửa tay. Đủ **731 món** của bảng `it1` của game gốc (bản 32, `data/items.json` ở gốc repo): 326 món còn dùng, 407 món "Ngừng dùng". Mỗi món: ý nghĩa và cách dùng trong game gốc, có được ở đâu, và server đã có / dùng được chưa (đọc `data/world.toml`).

- **Tên, loại, cấp mặc, giới tính, xếp chồng, độ bền**: đúng từng món với bảng `it1` (test `items_are_the_original_games` trong `crates/core/src/data/tests.rs`). Mã trên server bằng mã game, trừ mã 1–4 trùng bộ mẫu thì 10000 + mã.
- **Ý nghĩa**: `tools/item-meanings.json`, nhãn [Mô tả game] (chữ mô tả trong `it1`), [Cẩm nang] (`captures/game-assets-137/cam-nang.json`), [Đo] (gói tin, số đo), [Suy luận], [Đoán].
- **Chỉ số trang bị** không có trong `it1` (server gốc bốc cho từng món): xem [items.md](items.md#chỉ-số-trang-bị). Cột chỉ số dưới đây là số cố định của món mã bốc 0 (quà, món cũ); đồ rơi và đồ mua bốc riêng theo bảng `[gear]` ([Chỉ số riêng từng món](items.md#chỉ-số-riêng-từng-món)).
- **Đồ rơi**: [drops.md](drops.md).
- **Danh hiệu**: bảng này là của game gốc. Từ 16/12 bản làm lại bỏ hết danh hiệu gốc, chỉ còn 16 danh hiệu riêng ([title-art.md](../../../docs/remake/title-art.md#8-gắn-vào-game)).
- **Tiền khoá**: game gốc có loại tiền thứ ba (món 41, bản trùng 44; tên gốc trong `data/items.json`): mua đồ ra đồ khoá giao dịch, trả phí Pháp sư, đập trứng. Bản làm lại đã bỏ, chỉ còn Xu (40) và Kim (42); mọi chỗ game gốc trả hay phát loại tiền đó nay là Xu. Trang này gọi nó là "tiền khoá", kể cả trong tên món và lời trích của game gốc.

## Tóm tắt theo loại

| Loại | Còn dùng | Ngừng dùng | Server có | Server dùng được |
|---|---|---|---|---|
| 0 Nón | 31 | 128 | 31 | 31 |
| 1 Áo | 30 | 119 | 30 | 30 |
| 2 Vũ khí | 33 | 77 | 33 | 33 |
| 3 Nhẫn | 20 | 76 | 20 | 20 |
| 4 Cánh | 6 | 0 | 6 | 6 |
| 5 Huyết Châu, thú cưng | 10 | 1 | 10 | 3 |
| 7 Danh hiệu | 43 | 1 | 43 | 0 |
| 8 Giày | 30 | 0 | 30 | 30 |
| 9 Dây chuyền | 16 | 0 | 16 | 16 |
| 10 Đá nâng cấp | 12 | 0 | 12 | 12 |
| 20 Bình | 2 | 0 | 2 | 2 |
| 21 Búa | 1 | 0 | 1 | 1 |
| 22 Nguyên liệu, vật phẩm khác | 75 | 3 | 73 | 14 |
| 23 Tăng Kinh Nghiệm | 4 | 2 | 4 | 2 |
| 24 Tẩy điểm | 2 | 0 | 2 | 2 |
| 29 Trứng, bảo rương | 11 | 0 | 11 | 11 |

## Tình trạng điều tra

Mỗi món còn dùng một trong các mức: ✅ Đã đo, 🟡 Đo một phần, 🟡 Khoảng của loại, 📖 Có tài liệu, 📝 Chỉ có mô tả, ❓ Chưa điều tra. Tên, loại, cấp mặc, giới tính, xếp chồng, độ bền của mọi món đã đúng với bảng `it1` của game; mức dưới đây là phần **công dụng và số** (chỉ số trang bị, hiệu quả, bảng quà). "Đo" là số thấy trên game thật (gói tin, log); "tài liệu" là Cẩm nang hay code client; "mô tả" là chữ mô tả của món, chưa kiểm.

| Loại | ✅ Đã đo | 🟡 Đo một phần | 🟡 Khoảng của loại | 📖 Có tài liệu | 📝 Chỉ có mô tả | ❓ Chưa điều tra |
|---|---|---|---|---|---|---|
| 0 Nón | 30 |  |  |  |  | 1 |
| 1 Áo | 28 |  |  |  |  | 2 |
| 2 Vũ khí | 33 |  |  |  |  |  |
| 3 Nhẫn | 19 |  |  |  |  | 1 |
| 4 Cánh |  | 6 |  |  |  |  |
| 5 Huyết Châu, thú cưng | 3 | 4 |  | 3 |  |  |
| 7 Danh hiệu |  |  |  |  | 43 |  |
| 8 Giày | 26 |  | 2 |  |  | 2 |
| 9 Dây chuyền | 16 |  |  |  |  |  |
| 10 Đá nâng cấp | 12 |  |  |  |  |  |
| 20 Bình | 2 |  |  |  |  |  |
| 21 Búa | 1 |  |  |  |  |  |
| 22 Nguyên liệu, vật phẩm khác | 25 | 15 |  | 19 | 16 |  |
| 23 Tăng Kinh Nghiệm | 2 | 1 |  | 1 |  |  |
| 24 Tẩy điểm |  | 2 |  |  |  |  |
| 29 Trứng, bảo rương | 3 | 7 |  |  | 1 |  |
| **Tổng** | **200** | **35** | **2** | **23** | **60** | **6** |

**❓ Chưa điều tra** (6): 135 Tiên Mão, 234 Tiên Y, 237 Ma Giáp, 408 Luyện Ngục Tầng 4, 696 Tiên Hài, 699 Giày Thần Long

**📝 Chỉ có mô tả** (60): 17 Bình Huyết Linh (Đầy), 43 Đá cấp 9, 44 tiền khoá, 45 Đá cấp 11, 46 Đá cấp 12, 427 Tân binh Cờ Lau, 428 Fan Cứng, 429 Streamer, 430 Cờ Lau Loạn Thế, 595 Da Bậc 4, 596 Da Bậc 5, 597 Da Bậc 6, 601 Quặng Bậc 4, 602 Quặng Bậc 5, 603 Quặng Bậc 6, 607 Gỗ Bậc 4, 608 Gỗ Bậc 5, 609 Gỗ Bậc 6, 613 Linh Thạch Bậc 4, 614 Linh Thạch Bậc 5, 615 Linh Thạch Bậc 6, 631 Danh hiệu VIP 1, 632 Danh hiệu VIP 2, 633 Danh hiệu VIP 3, 634 Danh hiệu VIP 4, 635 Danh hiệu VIP 5, 636 Danh hiệu VIP 6, 637 Danh hiệu VIP 7, 638 Danh hiệu VIP 8, 639 Danh hiệu VIP 9, 640 Danh hiệu VIP 10, 641 Danh hiệu mùa Bảo Điển 2, 646 Bá Chủ Hồng Giang, 647 Bá Chủ Cửu Phong, 648 Bá Chủ Lạc Cốc, 649 Bá Chủ Bạch Nham, 650 Bá Chủ Phong Nguyên, 651 Bá Chủ Tiên Cốc, 652 Bá Chủ Tam Khê, 653 Bá Chủ Huyền Hồ, 654 Bá Chủ Nguyệt Đàm, 655 Bá Chủ Tân Trạch, 656 Bá Chủ Lam Lĩnh, 657 Bá Chủ Cổ Phong, 658 Hào Kiệt Hồng Giang, 659 Hào Kiệt Cửu Phong, 660 Hào Kiệt Lạc Cốc, 661 Hào Kiệt Bạch Nham, 662 Hào Kiệt Phong Nguyên, 663 Hào Kiệt Tiên Cốc, 664 Hào Kiệt Tam Khê, 665 Hào Kiệt Huyền Hồ, 666 Hào Kiệt Nguyệt Đàm, 667 Hào Kiệt Tân Trạch, 668 Hào Kiệt Lam Lĩnh, 669 Hào Kiệt Cổ Phong, 723 Vô địch Đấu trường, 724 Á quân Đấu trường, 725 Hạng ba Đấu trường, 726 Võ sĩ Lôi Đài

**🟡 Đo một phần** (35): 6 Trứng Phượng Hoàng, 7 Tăng Kinh Nghiệm, 8 Bùa May Mắn, 11 Bùa Bảo Hộ, 12 Trứng Thần Long, 16 Bình Huyết Linh (Rỗng), 18 Hỏa Linh Châu, 19 Lôi Linh Châu, 20 Thủy Linh Châu, 30 Mãng Cầu, 47 Tẩy Tủy Đan, 393 Cánh Tiên, 394 Cánh Tiên cấp 2, 395 Cánh Tiên cấp 3, 396 Cánh Quỷ, 397 Cánh Quỷ cấp 2, 398 Cánh Quỷ cấp 3, 432 Túi vải cấp 1, 433 Túi vải cấp 2, 619 Túi vải cấp 3, 620 Túi vải cấp 4, 621 Túi vải cấp 5, 627 Thú cưng Linh Điểu, 628 Thú cưng Thần Ưng, 629 Thú cưng Phượng Hoàng, 630 Thú cưng Thần Long, 642 Rương nguyên liệu hiếm, 645 Tẩy Kinh Đan, 717 Khai Linh Đan, 718 Tẩy Linh Phù, 719 Định Linh Phù, 720 Lam Thiết Bảo Rương, 721 Tử Kim Bảo Rương, 722 Xích Long Bảo Rương, 730 Rương Đá Nâng Cấp

**🟡 Khoảng của loại** (2): 681 Giày Chiến, 685 Giày Ma Cà Rồng

**Chỉ đo trên game thật mới biết:**

- Cánh: khoảng gốc thật của từng dòng và số cộng mỗi cấp (đã có ảnh 4 cánh +10…+12; server dùng số project đặt)
- Thú cưng 627–630, Huyết Châu 399–401: chỉ số, công dụng
- Khai Linh / Tẩy Linh / Phóng sinh: cửa sổ thật, tỉ lệ từng chỉ số, % của phẩm chất khác Thường; Định Linh Phù dùng làm gì (luật +1 / 3% / +8 đã biết 04/12)
- Danh hiệu: chỉ số cộng (không thấy trường nào), cách lấy 427–430
- Trứng Phượng Hoàng, Thần Long; Bình Huyết Linh (Đầy); Rương nguyên liệu hiếm; Bảo Rương 720–722; Rương Đá Nâng Cấp: bảng quà, tỉ lệ
- Chế tạo Bậc II/III: tỉ lệ, món ra; Băng Kiếm: chỉ số; chế cánh chưa ai làm thật
- Giá Bùa Tự Động 1 giờ, Túi vải 3–5, phí Mua Ô Trống; giờ tự động miễn phí mỗi ngày
- Thẻ tuần/tháng: quà mỗi ngày
- Linh Châu: đổi hệ ở đâu, phí; Bùa May Mắn, Bùa Bảo Hộ còn dùng không
- Nguồn và bảng giá thật của Lệnh bài Lôi Đài
- Vật phẩm sự kiện 15, 22–34: đổi gì, ở đâu
- Ngưỡng sát thương làm đầy Bình Huyết Linh

## Cách dùng trong client

Popup "Chi tiết vật phẩm" của game gốc (`com.g.l.sqe`, tạo ở `com.g.e.sqca` @0x2a1dd1c) chỉ rẽ nhánh theo **loại** món
và độ bền, không có nhánh theo mã món: mọi món không phải trang bị đều đi qua **Sử dụng** (`c2s/84`) và server quyết định
kết quả. Chữ giải thích công dụng là mô tả `desc` của bảng `it1`. [Code]

| Món | Nút (`com.g.l.sqe.a()` @0x3224238) |
|---|---|
| Đang mặc | Cởi ra; thêm Sửa chữa khi đã mòn (độ bền tối đa ≥ 1, hiện tại < tối đa) và số búa cần > 0 |
| Trong túi, loại 0–9 trừ 7 (trang bị) | Trang bị, Sửa chữa (cùng điều kiện), Vứt bỏ |
| Trong túi, loại 7 (danh hiệu) | Sử dụng, Vứt bỏ; ô trang bị 7 (danh hiệu đang đeo) mở Sổ danh hiệu thay cho popup |
| Trong túi, loại 29 (trứng, rương) | Mở, Vứt bỏ |
| Trong túi, loại 10, 20–24 (đá, bình, búa, vật phẩm khác, Tăng Kinh Nghiệm, tẩy điểm) | Sử dụng, Vứt bỏ |

| Nút | Hỏi lại | Gói (`com.g.l.sqe.a(int)` @0x3228b84, hàm dựng gói `com.mh.sqnh`) |
|---|---|---|
| Sử dụng | không | `c2s/84` i32 ô |
| Trang bị | chỉ khi món chưa khoá: "Sau khi sử dụng, X sẽ bị khóa. Bạn có muốn sử dụng không?" | `c2s/1186` u8 0, i32 ô |
| Cởi ra | không | `c2s/1186` u8 1, i32 ô trang bị |
| Vứt bỏ | "Bạn có chắc là muốn vứt bỏ X này không?" | `c2s/1186` u8 2, i32 ô |
| Sửa chữa | "Bạn có chắc là muốn sửa chữa X này không? Cần m búa.", rồi "Đang sửa chữa..." chờ 15 s | `c2s/48` u8 nơi (0 đang mặc, 1 trong túi), i32 ô |
| Mở (trứng, rương) | theo bảng phí `s2c/1272` (`i16 n; n × {i32 mã; i32 phí; u8 tiền}`, 1 Xu, 0 tiền khoá): phí 0 hay món không có trong bảng thì gửi ngay; đủ tiền thì hỏi "Đập 1 X mất N ‹tiền›. Bạn có muốn đập không?", chờ 10 s ("Máy chủ chưa phản hồi. Vui lòng thử lại!"); thiếu tiền khoá: báo không đủ để đập trứng; thiếu Xu: "Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không" | `c2s/51` i32 ô (`com.g.l.sqa.a` @0x321d238) |
| Sổ danh hiệu | | `c2s/1273`: u8 0 tải sổ, u8 1 + i32 đeo, u8 2 tháo (`com.mh.ae.sqc`) |

Phí đập trứng theo mẫu `s2c/1272` đã bắt (docs/app/events/04-push.md): Trứng Gà 500, Trứng Linh Điểu 2.000 tiền khoá
(bản làm lại: Xu), Trứng Thần Ưng 5.000 Xu, Trứng Phượng Hoàng 15.000 Xu, mã 12 35.000 Xu. Chưa biết (chỉ chạy thật mới thấy): server
làm gì với `c2s/84` cho từng mã món, nội dung `s2c/1272` hiện tại, món nào hiện trong túi đồ trong trận (`c2s/44`).

## 0 Nón

| Mã | Tên | Cấp | Giới tính | Độ bền | Chỉ số trên server | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 48 | Nón Lá | 1 | nam | 60 | graphic 90200, phòng thủ 3, nội lực 5 | ✅ Đã đo chỉ số đo trên 21 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 50 | Tử Kim Quan | 21 | nam | 60 | graphic 90700, phòng thủ 9 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 51 | Khăn rằn | 1 | nam | 60 | graphic 90300, phòng thủ 4 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 54 | Nón Âu Lạc | 1 | nam | 60 | graphic 90400, phòng thủ 4 | ✅ Đã đo chỉ số đo trên 8 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 59 | Nón Tiên Phong | 21 | nam | 60 | graphic 90800, phòng thủ 9 | ✅ Đã đo chỉ số đo trên 7 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 60 | Vòng Cốt Hổ | 51 | nam | 60 | graphic 90900, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 14 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 63 | Nón Đại Tướng | 51 | nam | 60 | graphic 91000, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 21 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 68 | Nón Hào Kiệt | 21 | nam | 60 | graphic 91100, phòng thủ 9 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 69 | Mặt Nạ Ma Cà Rồng | 51 | nam | 60 | graphic 91200, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 19 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 72 | Mặt Nạ Xương | 51 | nam | 60 | graphic 91300, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 17 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 75 | Khăn Long Quân | 51 | nam | 60 | graphic 92000, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 17 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 78 | Vòng Anh Hùng | 51 | nam | 60 | graphic 92400, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 21 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 84 | Tiên Mão | 101 | nam | 300 | graphic 94000, phòng thủ 36, sinh lực 228, thể lực 10, hammers 5 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được |
| 87 | Ma Ấn | 101 | nam | 300 | graphic 94100, phòng thủ 36, sinh lực 218, cường lực 10, hammers 5 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được |
| 90 | Mặt Nạ Tử Thần | 101 | nam | 300 | graphic 94200, phòng thủ 36, sinh lực 206, thể lực 7, hammers 5 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được |
| 93 | Nón Thần Long | 101 | nam | 300 | graphic 94300, phòng thủ 36, sinh lực 235, cường lực 8, hammers 5 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được |
| 99 | Khăn Vòng | 1 | nữ | 60 | graphic 95500, phòng thủ 3, nội lực 4 | ✅ Đã đo chỉ số đo trên 12 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 104 | Búi Tóc | 21 | nữ | 60 | graphic 95700, phòng thủ 9 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 105 | Nón Âu Lạc | 1 | nữ | 60 | graphic 95400, phòng thủ 4 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 110 | Nón Tiên Phong | 21 | nữ | 60 | graphic 95800, phòng thủ 9 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 111 | Vòng Cốt Hổ | 51 | nữ | 60 | graphic 95900, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 114 | Nón Đại Tướng | 51 | nữ | 60 | graphic 96000, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 119 | Nón Hào Kiệt | 21 | nữ | 60 | graphic 96100, phòng thủ 9 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 120 | Nón Ác Ma | 51 | nữ | 60 | graphic 96200, phòng thủ 15 | ✅ Đã đo khoảng chỉ số đo ở cửa hàng | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 123 | Nón Phù Thủy | 51 | nữ | 60 | graphic 96300, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 127 | Mão Âu Cơ | 51 | nữ | 60 | graphic 97100, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 130 | Vòng Anh Hùng | 51 | nữ | 60 | graphic 97400, phòng thủ 15 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 135 | Tiên Mão | 101 | nữ | 300 | graphic 98000, phòng thủ 36, hammers 5 | ❓ Chưa điều tra chưa có số đo nào (bậc 101 chưa có khoảng) | mặc được |
| 138 | Ma Ấn | 101 | nữ | 300 | graphic 98100, phòng thủ 36, sinh lực 187, thể lực 12, hammers 5 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |
| 141 | Mặt Nạ Tử Thần | 101 | nữ | 300 | graphic 98200, phòng thủ 36, sinh lực 274, thể lực 12, hammers 5 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |
| 144 | Nón Thần Long | 101 | nữ | 300 | graphic 98300, phòng thủ 36, sinh lực 232, nội lực 12, hammers 5 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |

## 1 Áo

| Mã | Tên | Cấp | Giới tính | Độ bền | Chỉ số trên server | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 147 | Áo Hào Kiệt | 1 | nam | 60 | graphic 70100, phòng thủ 6, thân pháp 4 | ✅ Đã đo chỉ số đo trên 24 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 149 | Giáp Tiên Phong | 21 | nam | 60 | graphic 70300, phòng thủ 11 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 150 | Áo Chiến | 1 | nam | 60 | graphic 71400, phòng thủ 7 | ✅ Đã đo chỉ số đo trên 10 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 175 | Áo Long Quân | 51 | nam | 60 | graphic 72000, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 10 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 178 | Áo Anh Hùng | 51 | nam | 60 | graphic 72400, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 11 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 179 | Giáp Đại Tướng | 51 | nam | 60 | graphic 71200, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 11 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 183 | Tiên Bào | 101 | nam | 300 | graphic 74000, phòng thủ 51, sinh lực 195, thể lực 4, hammers 5 | ✅ Đã đo chỉ số đo trên 7 món thật | mặc được |
| 186 | Ma Giáp | 101 | nam | 300 | graphic 74100, phòng thủ 51, sinh lực 188, cường lực 4, hammers 5 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được |
| 187 | Áo Ma Cà Rồng | 51 | nam | 60 | graphic 71700, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 15 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 188 | Áo Quỷ | 51 | nam | 60 | graphic 71800, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 15 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 189 | Áo Tử Thần | 101 | nam | 300 | graphic 74200, phòng thủ 51, sinh lực 157, cường lực 7, hammers 5 | ✅ Đã đo chỉ số đo trên 9 món thật | mặc được |
| 192 | Giáp Thần Long | 101 | nam | 300 | graphic 74300, phòng thủ 51, sinh lực 201, thể lực 6, hammers 5 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được |
| 198 | Áo Lụa | 1 | nữ | 60 | graphic 75600, phòng thủ 6, sinh lực 79 | ✅ Đã đo chỉ số đo trên 8 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 200 | Giáp Tiên Phong | 21 | nữ | 60 | graphic 75400, phòng thủ 11 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 217 | Áo Hào Kiệt | 1 | nữ | 60 | graphic 75300, phòng thủ 7 | ✅ Đã đo chỉ số đo trên 10 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 226 | Áo Âu Cơ | 51 | nữ | 60 | graphic 77100, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 227 | Giáp Đại Tướng | 51 | nữ | 60 | graphic 76500, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 229 | Giáp Anh Hùng | 51 | nữ | 60 | graphic 77400, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 234 | Tiên Y | 101 | nữ | 300 | graphic 78000, phòng thủ 51, hammers 5 | ❓ Chưa điều tra chưa có số đo nào (bậc 101 chưa có khoảng) | mặc được |
| 237 | Ma Giáp | 101 | nữ | 300 | graphic 78100, phòng thủ 51, hammers 5 | ❓ Chưa điều tra chưa có số đo nào (bậc 101 chưa có khoảng) | mặc được |
| 238 | Áo Phù Thủy | 51 | nữ | 60 | graphic 76700, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 239 | Áo Ma Cà Rồng | 51 | nữ | 60 | graphic 76600, phòng thủ 16 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 240 | Áo Tử Thần | 101 | nữ | 300 | graphic 78200, phòng thủ 51, sinh lực 225, cường lực 7, hammers 5 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |
| 243 | Giáp Thần Long | 101 | nữ | 300 | graphic 78300, phòng thủ 51, sinh lực 236, thể lực 5, hammers 5 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |
| 502 | Áo Âu Lạc | 1 | nam | 60 | graphic 70700, phòng thủ 7 | ✅ Đã đo chỉ số đo trên 8 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 509 | Áo Âu Lạc | 1 | nữ | 60 | graphic 75800, phòng thủ 7 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 519 | Áo Thuật Sĩ | 21 | nam | 60 | graphic 71300, phòng thủ 11 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 526 | Áo Thiếu Nữ | 21 | nữ | 60 | graphic 76200, phòng thủ 11 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 536 | Áo Da Thú | 21 | nam | 60 | graphic 71600, phòng thủ 11 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 541 | Áo Chiến | 21 | nữ | 60 | graphic 76400, phòng thủ 11 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |

## 2 Vũ khí

| Mã | Tên | Cấp | Giới tính | Độ bền | Chỉ số trên server | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 246 | Đao Đại Hiệp | 1 |  | 60 | graphic 80000, tấn công 7, cường lực 7 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 247 | Chiến Đao | 21 |  | 60 | graphic 81000, tấn công 16 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 248 | Thiết Côn | 21 |  | 60 | graphic 400000, tấn công 16 | ✅ Đã đo chỉ số đo trên 9 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 249 | Chùy Gỗ | 1 |  | 60 | graphic 82500, tấn công 11, cường lực 9 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 252 | Cành Gai | 1 |  | 60 | graphic 400200, tấn công 11, thân pháp 10 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 255 | Kiếm Hào Kiệt | 1 |  | 60 | graphic 80200, tấn công 9, thân pháp 8 | ✅ Đã đo chỉ số đo trên 10 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 257 | Vũ Phiến | 21 |  | 60 | graphic 400300, tấn công 16 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 261 | Rìu Âu Lạc | 1 |  | 60 | graphic 81800, tấn công 10, nội lực 9 | ✅ Đã đo chỉ số đo trên 10 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 264 | Muôi Sắt | 1 |  | 60 | graphic 80900, tấn công 11, cường lực 7 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 267 | Cự Chùy | 21 |  | 60 | graphic 81100, tấn công 16 | ✅ Đã đo chỉ số đo trên 12 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 270 | Lam Dù | 21 |  | 60 | graphic 400100, tấn công 16 | ✅ Đã đo chỉ số đo trên 10 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 273 | Ngư Tinh Kiếm | 1 |  | 60 | graphic 82000, tấn công 8, cường lực 8 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 277 | Thanh Lam Đao | 51 |  | 60 | graphic 400500, tấn công 27 | ✅ Đã đo chỉ số đo trên 14 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 278 | Kiếm Đại Tướng | 51 |  | 60 | graphic 80600, tấn công 27 | ✅ Đã đo chỉ số đo trên 15 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 282 | Lôi Kiếm | 101 |  | 300 | graphic 400600, tấn công 30, nội lực 24, cường lực 19, chí mạng 4, hammers 5 | ✅ Đã đo chỉ số đo trên 9 món thật | mặc được |
| 283 | Xà Kiếm | 51 |  | 60 | graphic 80700, tấn công 27 | ✅ Đã đo chỉ số đo trên 17 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 285 | Cổ Kiếm | 21 |  | 60 | graphic 400700, tấn công 16 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 286 | Kiếm Anh Hùng | 51 |  | 60 | graphic 83100, tấn công 27 | ✅ Đã đo chỉ số đo trên 10 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 287 | Quỷ Vong Kiếm | 51 |  | 60 | graphic 82800, tấn công 27 | ✅ Đã đo chỉ số đo trên 26 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 288 | Hỏa Kiếm | 101 |  | 300 | graphic 401100, tấn công 30, thể lực 20, nội lực 20, cường lực 22, hammers 5 | ✅ Đã đo chỉ số đo trên 9 món thật | mặc được |
| 292 | Băng Kiếm — Chế ở Pháp Sư từ 20 Băng Tâm, 30 Kim Thạch, 30 Huyết Thạch. Mặc khi đánh Bạch Hổ Thống Lĩnh để làm đầy Bình Huyết Linh (từ cấp 51). | 51 |  | 60 | graphic 83200, tấn công 27, thể lực 16, nội lực 13 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |
| 294 | Ma Kiếm | 101 |  | 300 | graphic 89000, tấn công 30, thân pháp 19, thể lực 22, nội lực 21, hammers 5 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được |
| 297 | Tiên Kiếm | 101 |  | 300 | graphic 89100, tấn công 30, thân pháp 21, thể lực 23, nội lực 23, hammers 5 | ✅ Đã đo chỉ số đo trên 8 món thật | mặc được |
| 299 | Liệt Hỏa Đao | 51 |  | 60 | graphic 400800, tấn công 27 | ✅ Đã đo chỉ số đo trên 13 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 300 | Lưỡi Hái Tử Thần | 101 |  | 300 | graphic 89200, tấn công 30, cường lực 20, nội lực 24, thân pháp 20, hammers 5 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được |
| 302 | Hỏa Phủ | 51 |  | 60 | graphic 400900, tấn công 27 | ✅ Đã đo chỉ số đo trên 12 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 303 | Đao Thần Long | 101 |  | 300 | graphic 89300, tấn công 30, cường lực 24, chí mạng 5, thân pháp 20, hammers 5 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được |
| 548 | Kim Đao | 51 |  | 60 | graphic 82300, tấn công 27 | ✅ Đã đo chỉ số đo trên 14 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 555 | Ngũ Độc Trảo | 51 |  | 60 | graphic 82600, tấn công 27 | ✅ Đã đo chỉ số đo trên 11 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 560 | Hắc Chùy | 51 |  | 60 | graphic 400400, tấn công 27 | ✅ Đã đo chỉ số đo trên 11 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 565 | Chổi Chà | 51 |  | 60 | graphic 80800, tấn công 27 | ✅ Đã đo chỉ số đo trên 14 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 574 | Lưỡi Hái | 51 |  | 60 | graphic 82700, tấn công 27 | ✅ Đã đo chỉ số đo trên 21 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 581 | Hổ Đao | 51 |  | 60 | graphic 80400, tấn công 27 | ✅ Đã đo chỉ số đo trên 19 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |

## 3 Nhẫn

| Mã | Tên | Cấp | Giới tính | Độ bền | Chỉ số trên server | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 306 | Nhẫn Trơn | 1 |  | 60 | tấn công 8, chí mạng 1 | ✅ Đã đo chỉ số đo trên 21 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 312 | Nhẫn Hào Kiệt | 1 |  | 60 | tấn công 7 | ✅ Đã đo chỉ số đo trên 16 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 315 | Nhẫn Đại Hiệp | 21 |  | 60 | tấn công 11 | ✅ Đã đo chỉ số đo trên 13 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 318 | Nhẫn Âu Lạc | 1 |  | 60 | tấn công 7 | ✅ Đã đo chỉ số đo trên 15 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 333 | Nhẫn Thái Cực | 21 |  | 60 | tấn công 11 | ✅ Đã đo chỉ số đo trên 12 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 342 | Nhẫn Tiên Phong | 21 |  | 60 | tấn công 11 | ✅ Đã đo chỉ số đo trên 8 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 354 | Nhẫn Đại Tướng | 51 |  | 60 | tấn công 15 | ✅ Đã đo chỉ số đo trên 7 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 357 | Anh Hùng Nhẫn | 51 |  | 60 | tấn công 15 | ✅ Đã đo chỉ số đo trên 17 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 363 | Nhẫn Long Cơ | 51 |  | 60 | tấn công 15 | ✅ Đã đo chỉ số đo trên 23 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 366 | Nhẫn Quỷ | 51 |  | 60 | tấn công 15 | ✅ Đã đo chỉ số đo trên 17 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 369 | Nhẫn Ma Cà Rồng | 51 |  | 60 | tấn công 15 | ✅ Đã đo chỉ số đo trên 14 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 372 | Nhẫn Chữ Thập | 51 |  | 60 | tấn công 15 | ✅ Đã đo chỉ số đo trên 15 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 375 | Luyện Ngục Tầng 1 — Đeo để đánh quái tại Luyện Ngục 1 | 21 |  | 60 | sinh lực 50, fixed True, hammers 0 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được, Pháp sư (ghép nhẫn Luyện Ngục) (bán ở NPC) |
| 381 | Tiên Nhẫn | 101 |  | 300 | tấn công 22, chí mạng 2, sinh lực 397, hammers 5 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được |
| 384 | Ma Nhẫn | 101 |  | 300 | tấn công 22, chí mạng 3, sinh lực 373, hammers 5 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được |
| 387 | Nhẫn Tử Thần | 101 |  | 300 | tấn công 22, chí mạng 2, sinh lực 413, hammers 5 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được |
| 390 | Nhẫn Thần Long | 101 |  | 300 | tấn công 22, chí mạng 2, sinh lực 417, hammers 5 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được |
| 402 | Luyện Ngục Tầng 2 — Đeo để đánh quái tại Luyện Ngục 1, 2 | 51 |  | 80 | sinh lực 100, fixed True, hammers 0 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được, Pháp sư (ghép nhẫn Luyện Ngục) |
| 405 | Luyện Ngục Tầng 3 — Đeo để đánh quái tại Luyện Ngục 1, 2, 3 | 51 |  | 120 | sinh lực 150, fixed True, hammers 0 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được, Pháp sư (ghép nhẫn Luyện Ngục) |
| 408 | Luyện Ngục Tầng 4 — Đeo để đánh quái tại Luyện Ngục 1, 2, 3, 4 | 101 |  | 150 | sinh lực 200, fixed True, hammers 0 | ❓ Chưa điều tra chưa có số đo nào (bậc 101 chưa có khoảng) | mặc được, Pháp sư (ghép nhẫn Luyện Ngục) |

## 4 Cánh

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 393 | Cánh Tiên | 1 | Trang bị ô Cánh (cấp mặc 101, độ bền 300): đeo vào thì bay được trên bản đồ (client cho bay khi đang mặc món loại 4). Trong trận cánh có cản đòn (chỉ đỡ đòn thường) và hồi sinh (tối đa 1 lần mỗi trận, sống lại với 30% máu). Cường hoá ở Pháp sư tới +16, chuyển hoá được. [Cẩm nang] | Chế ở Pháp sư → Chế tạo → Chế tạo cánh từ 1 Lông Vũ + 100 Kim Thạch + 100 Huyết Thạch (50%). | trang bị: cánh | 🟡 Đo một phần còn thiếu: Cản đòn trong trận; Hồi sinh trong trận | mặc được |
| 394 | Cánh Tiên cấp 2 | 1 | Trang bị ô Cánh (cấp mặc 101, độ bền 300), bản cấp 2: đeo vào thì bay được trên bản đồ (client cho bay khi đang mặc món loại 4). Trong trận cánh có cản đòn (chỉ đỡ đòn thường) và hồi sinh (tối đa 1 lần mỗi trận, sống lại với 30% máu). Cường hoá ở Pháp sư tới +16, chuyển hoá được. [Cẩm nang] | Quà VIP 10 (theo mô tả món). | trang bị: cánh | 🟡 Đo một phần còn thiếu: Cản đòn trong trận; Hồi sinh trong trận | mặc được |
| 395 | Cánh Tiên cấp 3 | 1 | Trang bị ô Cánh (cấp mặc 101, độ bền 300), bản cấp 3: đeo vào thì bay được trên bản đồ (client cho bay khi đang mặc món loại 4). Trong trận cánh có cản đòn (chỉ đỡ đòn thường) và hồi sinh (tối đa 1 lần mỗi trận, sống lại với 30% máu). Cường hoá ở Pháp sư tới +16, chuyển hoá được. [Cẩm nang] | Quà VIP 11 (theo mô tả món). | trang bị: cánh | 🟡 Đo một phần còn thiếu: Cản đòn trong trận; Hồi sinh trong trận | mặc được |
| 396 | Cánh Quỷ | 1 | Trang bị ô Cánh (cấp mặc 101, độ bền 300): đeo vào thì bay được trên bản đồ (client cho bay khi đang mặc món loại 4). Trong trận cánh có cản đòn (chỉ đỡ đòn thường) và hồi sinh (tối đa 1 lần mỗi trận, sống lại với 30% máu). Cường hoá ở Pháp sư tới +16, chuyển hoá được. [Cẩm nang] | Chế ở Pháp sư → Chế tạo → Chế tạo cánh từ 1 Vuốt Quỷ + 100 Kim Thạch + 100 Huyết Thạch (50%). | trang bị: cánh | 🟡 Đo một phần còn thiếu: Cản đòn trong trận; Hồi sinh trong trận | mặc được |
| 397 | Cánh Quỷ cấp 2 | 1 | Trang bị ô Cánh (cấp mặc 101, độ bền 300), bản cấp 2: đeo vào thì bay được trên bản đồ (client cho bay khi đang mặc món loại 4). Trong trận cánh có cản đòn (chỉ đỡ đòn thường) và hồi sinh (tối đa 1 lần mỗi trận, sống lại với 30% máu). Cường hoá ở Pháp sư tới +16, chuyển hoá được. [Cẩm nang] | Quà VIP 10 (theo mô tả món). | trang bị: cánh | 🟡 Đo một phần còn thiếu: Cản đòn trong trận; Hồi sinh trong trận | mặc được |
| 398 | Cánh Quỷ cấp 3 | 1 | Trang bị ô Cánh (cấp mặc 101, độ bền 300), bản cấp 3: đeo vào thì bay được trên bản đồ (client cho bay khi đang mặc món loại 4). Trong trận cánh có cản đòn (chỉ đỡ đòn thường) và hồi sinh (tối đa 1 lần mỗi trận, sống lại với 30% máu). Cường hoá ở Pháp sư tới +16, chuyển hoá được. [Cẩm nang] | Quà VIP 10 (theo mô tả món). | trang bị: cánh | 🟡 Đo một phần còn thiếu: Cản đòn trong trận; Hồi sinh trong trận | mặc được |

## 5 Huyết Châu, thú cưng

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 399 | Huyết Châu | 1 | Món loại 5 (chung ô với thú cưng), cấp mặc 101, độ bền 300, không có mô tả và không có hình. Chưa thấy ở túi, Chợ trời hay cửa hàng nào; có lẽ là đồ đeo ô thú cưng bậc 101 [Đoán]. [Đoán] | Chưa thấy. | thú cưng | 📖 Có tài liệu còn thiếu: Công dụng, chỉ số | có dữ liệu, chưa dùng được |
| 400 | Huyết Châu | 1 | Món loại 5 (chung ô với thú cưng), cấp mặc 101, độ bền 300, không có mô tả và không có hình. Chưa thấy ở túi, Chợ trời hay cửa hàng nào; có lẽ là đồ đeo ô thú cưng bậc 101 [Đoán]. [Đoán] | Chưa thấy. | thú cưng | 📖 Có tài liệu còn thiếu: Công dụng, chỉ số | có dữ liệu, chưa dùng được |
| 401 | Huyết Châu | 1 | Món loại 5 (chung ô với thú cưng), cấp mặc 101, độ bền 300, không có mô tả và không có hình. Chưa thấy ở túi, Chợ trời hay cửa hàng nào; có lẽ là đồ đeo ô thú cưng bậc 101 [Đoán]. [Đoán] | Chưa thấy. | thú cưng | 📖 Có tài liệu còn thiếu: Công dụng, chỉ số | có dữ liệu, chưa dùng được |
| 423 | Thú cưng Slime | 1 | Thú cưng, một món đồ đeo ở ô Thú cưng: chọn trong hành trang (Chức năng → Nhân vật) rồi Trang bị; đi theo sau lưng trên bản đồ (chạy, nhảy theo), đứng sau lưng trong trận, đứng yên thì tự làm động tác hay ngủ. Mỗi con có dòng chỉ số riêng (Slime ở Chợ trời có +16 thể lực (CT1), giá rẻ nhất 1.000 Xu); không có độ bền, không có phẩm chất. Open beta (21–24/11) đổi sang chỉ số %: 2% sinh lực, 1% hấp thu sát thương (2 nick; một con 3% / 2%). [Đo] | Vật phẩm sự kiện (mô tả món); Chợ trời mục Vật Phẩm Khác. Có trong túi nick một nick (mở khoá ô 2). | thú cưng | ✅ Đã đo  | mặc được |
| 424 | Thú cưng Chồn nhỏ | 1 | Thú cưng, một món đồ đeo ở ô Thú cưng: chọn trong hành trang (Chức năng → Nhân vật) rồi Trang bị; đi theo sau lưng trên bản đồ (chạy, nhảy theo), đứng sau lưng trong trận, đứng yên thì tự làm động tác hay ngủ. Mỗi con có dòng chỉ số riêng (Chồn nhỏ của symap có +19 cường lực (R3)); không có độ bền, không có phẩm chất. Open beta (21–24/11) đổi sang chỉ số %: 2% sức tấn công, 1% đánh xuyên giáp (3 nick); con +8 có thêm 3% sinh lực, 9% sát thương kỹ năng lên quái, 3% kinh nghiệm, 6% sức tấn công, 3% sát thương đánh thường lên quái. [Đo] | Vật phẩm sự kiện (mô tả món); Chợ trời mục Vật Phẩm Khác. | thú cưng | ✅ Đã đo  | mặc được |
| 425 | Thú cưng Dơi nhỏ | 1 | Thú cưng, một món đồ đeo ở ô Thú cưng: chọn trong hành trang (Chức năng → Nhân vật) rồi Trang bị; đi theo sau lưng trên bản đồ (bay theo), đứng sau lưng trong trận, đứng yên thì tự làm động tác hay ngủ. Mỗi con có dòng chỉ số riêng; không có độ bền, không có phẩm chất. Open beta (21–24/11) đổi sang chỉ số %: 2% chí mạng, 1% cản đòn (3 nick). [Đo] | Vật phẩm sự kiện (mô tả món); Chợ trời mục Vật Phẩm Khác. | thú cưng | ✅ Đã đo  | mặc được |
| 627 | Thú cưng Linh Điểu | 1 | Thú cưng đồng hành ô Thú cưng, tăng sức tấn công và sinh lực (số chưa đo). Chưa có hình trên bản đồ trong bảng (graphic -1). Trùng tên Trứng Linh Điểu, có lẽ ra từ trứng đó [Đoán]. [Mô tả game] | Chưa có nguồn; có lẽ Trứng Linh Điểu [Đoán]. | thú cưng | 🟡 Đo một phần còn thiếu: Mô tả; Số tấn công / sinh lực; Trứng có nở ra thú không | có dữ liệu, chưa dùng được |
| 628 | Thú cưng Thần Ưng | 1 | Thú cưng đồng hành ô Thú cưng, tăng sức tấn công và sinh lực (số chưa đo). Chưa có hình trên bản đồ trong bảng (graphic -1). Trùng tên Trứng Thần Ưng, có lẽ ra từ trứng đó [Đoán]. [Mô tả game] | Chưa có nguồn; có lẽ Trứng Thần Ưng [Đoán]. | thú cưng | 🟡 Đo một phần còn thiếu: Mô tả; Số tấn công / sinh lực; Trứng có nở ra thú không | có dữ liệu, chưa dùng được |
| 629 | Thú cưng Phượng Hoàng | 1 | Thú cưng đồng hành ô Thú cưng, tăng sức tấn công và sinh lực (số chưa đo). Chưa có hình trên bản đồ trong bảng (graphic -1). Trùng tên Trứng Phượng Hoàng, có lẽ ra từ trứng đó [Đoán]. [Mô tả game] | Chưa có nguồn; có lẽ Trứng Phượng Hoàng [Đoán]. | thú cưng | 🟡 Đo một phần còn thiếu: Mô tả; Số tấn công / sinh lực; Trứng có nở ra thú không | có dữ liệu, chưa dùng được |
| 630 | Thú cưng Thần Long | 1 | Thú cưng đồng hành ô Thú cưng, tăng sức tấn công và sinh lực (số chưa đo). Chưa có hình trên bản đồ trong bảng (graphic -1). Trùng tên Trứng Thần Long, có lẽ ra từ trứng đó [Đoán]. [Mô tả game] | Chưa có nguồn; có lẽ Trứng Thần Long [Đoán]. | thú cưng | 🟡 Đo một phần còn thiếu: Mô tả; Số tấn công / sinh lực; Trứng có nở ra thú không | có dữ liệu, chưa dùng được |

## 7 Danh hiệu

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 427 | Tân binh Cờ Lau | 1 | Danh hiệu cho tân thủ Cờ Lau Loạn Thế. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Chưa có nguồn (dành cho tân thủ). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 428 | Fan Cứng | 1 | Danh hiệu cho Fan Cứng của fanpage game. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Sự kiện fanpage (theo mô tả). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 429 | Streamer | 1 | Danh hiệu cho streamer của Thập Nhị Sứ Quân. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Chương trình streamer (theo mô tả). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 430 | Cờ Lau Loạn Thế | 1 | Danh hiệu mang tên game. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Chưa có nguồn. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 631 | Danh hiệu VIP 1 | 1 | Danh hiệu dành cho VIP 1. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 1 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 632 | Danh hiệu VIP 2 | 1 | Danh hiệu dành cho VIP 2. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 2 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 633 | Danh hiệu VIP 3 | 1 | Danh hiệu dành cho VIP 3. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 3 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 634 | Danh hiệu VIP 4 | 1 | Danh hiệu dành cho VIP 4. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 4 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 635 | Danh hiệu VIP 5 | 1 | Danh hiệu dành cho VIP 5. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 5 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 636 | Danh hiệu VIP 6 | 1 | Danh hiệu dành cho VIP 6. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 6 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 637 | Danh hiệu VIP 7 | 1 | Danh hiệu dành cho VIP 7. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 7 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 638 | Danh hiệu VIP 8 | 1 | Danh hiệu dành cho VIP 8. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 8 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 639 | Danh hiệu VIP 9 | 1 | Danh hiệu dành cho VIP 9. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 9 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 640 | Danh hiệu VIP 10 | 1 | Danh hiệu dành cho VIP 10. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Quà cấp VIP 10 ở Đặc quyền (nút Tích lũy → VIP; VIP theo tổng Kim đã nạp) [Suy luận]. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 641 | Danh hiệu mùa Bảo Điển 2 | 1 | Danh hiệu mùa 2, phần thưởng cấp 30 của Bảo Điển Cao Cấp (Chức năng → Bảo điển; cột Cao Cấp mua bằng Kim). Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Bảo Điển mùa 2, cấp 30, cột Cao Cấp. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 646 | Bá Chủ Hồng Giang | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Hồng Giang trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Hồng Giang (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 647 | Bá Chủ Cửu Phong | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Cửu Phong trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Cửu Phong (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 648 | Bá Chủ Lạc Cốc | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Lạc Cốc trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Lạc Cốc (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 649 | Bá Chủ Bạch Nham | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Bạch Nham trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Bạch Nham (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 650 | Bá Chủ Phong Nguyên | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Phong Nguyên trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Phong Nguyên (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 651 | Bá Chủ Tiên Cốc | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Tiên Cốc trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Tiên Cốc (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 652 | Bá Chủ Tam Khê | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Tam Khê trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Tam Khê (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 653 | Bá Chủ Huyền Hồ | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Huyền Hồ trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Huyền Hồ (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 654 | Bá Chủ Nguyệt Đàm | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Nguyệt Đàm trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Nguyệt Đàm (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 655 | Bá Chủ Tân Trạch | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Tân Trạch trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Tân Trạch (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 656 | Bá Chủ Lam Lĩnh | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Lam Lĩnh trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Lam Lĩnh (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 657 | Bá Chủ Cổ Phong | 1 | Danh hiệu cho Chủ soái sứ quân giữ châu Cổ Phong trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: Chủ soái sứ quân giữ Cổ Phong (BXH có tab 12 châu, 'Hồng Giang: chưa có chủ'). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 658 | Hào Kiệt Hồng Giang | 1 | Danh hiệu cho thành viên sứ quân giữ châu Hồng Giang trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Hồng Giang. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 659 | Hào Kiệt Cửu Phong | 1 | Danh hiệu cho thành viên sứ quân giữ châu Cửu Phong trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Cửu Phong. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 660 | Hào Kiệt Lạc Cốc | 1 | Danh hiệu cho thành viên sứ quân giữ châu Lạc Cốc trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Lạc Cốc. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 661 | Hào Kiệt Bạch Nham | 1 | Danh hiệu cho thành viên sứ quân giữ châu Bạch Nham trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Bạch Nham. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 662 | Hào Kiệt Phong Nguyên | 1 | Danh hiệu cho thành viên sứ quân giữ châu Phong Nguyên trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Phong Nguyên. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 663 | Hào Kiệt Tiên Cốc | 1 | Danh hiệu cho thành viên sứ quân giữ châu Tiên Cốc trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Tiên Cốc. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 664 | Hào Kiệt Tam Khê | 1 | Danh hiệu cho thành viên sứ quân giữ châu Tam Khê trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Tam Khê. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 665 | Hào Kiệt Huyền Hồ | 1 | Danh hiệu cho thành viên sứ quân giữ châu Huyền Hồ trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Huyền Hồ. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 666 | Hào Kiệt Nguyệt Đàm | 1 | Danh hiệu cho thành viên sứ quân giữ châu Nguyệt Đàm trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Nguyệt Đàm. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 667 | Hào Kiệt Tân Trạch | 1 | Danh hiệu cho thành viên sứ quân giữ châu Tân Trạch trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Tân Trạch. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 668 | Hào Kiệt Lam Lĩnh | 1 | Danh hiệu cho thành viên sứ quân giữ châu Lam Lĩnh trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Lam Lĩnh. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 669 | Hào Kiệt Cổ Phong | 1 | Danh hiệu cho thành viên sứ quân giữ châu Cổ Phong trong Tranh hùng 12 châu; hạn 7 ngày, phát lại mỗi tuần còn giữ châu. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Tranh hùng 12 châu: thành viên sứ quân giữ Cổ Phong. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 723 | Vô địch Đấu trường | 1 | Danh hiệu cho người đạt hạng 1 Đấu trường trong tuần; hạn 7 ngày. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Hạng 1 Đấu trường tuần. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 724 | Á quân Đấu trường | 1 | Danh hiệu cho người đạt hạng 2 Đấu trường trong tuần; hạn 7 ngày. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Hạng 2 Đấu trường tuần. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 725 | Hạng ba Đấu trường | 1 | Danh hiệu cho người đạt hạng 3 Đấu trường trong tuần; hạn 7 ngày. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Hạng 3 Đấu trường tuần. | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 726 | Võ sĩ Lôi Đài | 1 | Danh hiệu đổi ở Cửa hàng Lôi Đài; hạn 30 ngày kể từ lúc mua. Danh hiệu là đồ đeo ô Danh hiệu, hiện hình động trên tên nhân vật ở bản đồ (ai cũng thấy; trên dòng tên sứ quân). Đeo/tháo ở hành trang (Trang bị / Cởi ra) hoặc Sổ danh hiệu (Menu → Danh hiệu, nút Đeo/Tháo). [Mô tả game] | Cửa hàng Lôi Đài (đổi bằng Lệnh bài Lôi Đài 716 [Suy luận]). | danh hiệu | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |

## 8 Giày

| Mã | Tên | Cấp | Giới tính | Độ bền | Chỉ số trên server | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 670 | Giày Hào Kiệt | 1 | nam | 60 | phòng thủ 5, sinh lực 45 | ✅ Đã đo chỉ số đo trên 11 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 671 | Giày Chiến | 1 | nam | 60 | phòng thủ 4, thể lực 7 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 672 | Giày Lụa | 1 | nữ | 60 | phòng thủ 5, sinh lực 70 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 673 | Giày Hào Kiệt | 1 | nữ | 60 | phòng thủ 4, thân pháp 5 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 674 | Giày Âu Lạc | 1 | nam | 60 | phòng thủ 4, thân pháp 4 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 675 | Giày Âu Lạc | 1 | nữ | 60 | phòng thủ 4, sinh lực 58 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 676 | Giày Tiên Phong | 21 | nam | 60 | phòng thủ 9, sinh lực 92 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 677 | Giày Tiên Phong | 21 | nữ | 60 | phòng thủ 9, sinh lực 109 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 678 | Giày Thuật Sĩ | 21 | nam | 60 | phòng thủ 9, sinh lực 112 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 679 | Giày Thiếu Nữ | 21 | nữ | 60 | phòng thủ 9, thể lực 8 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 680 | Giày Da Thú | 21 | nam | 60 | phòng thủ 9, thân pháp 8 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 681 | Giày Chiến | 21 | nữ | 60 | phòng thủ 9 | 🟡 Khoảng của loại chưa thấy món này; khoảng chỉ số đo của loại và bậc | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 682 | Giày Long Quân | 51 | nam | 60 | phòng thủ 15, sinh lực 169 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 683 | Giày Anh Hùng | 51 | nam | 60 | phòng thủ 15, sinh lực 158 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 684 | Giày Đại Tướng | 51 | nam | 60 | phòng thủ 15, thể lực 15 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 685 | Giày Ma Cà Rồng | 51 | nam | 60 | phòng thủ 15 | 🟡 Khoảng của loại chưa thấy món này; khoảng chỉ số đo của loại và bậc | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 686 | Giày Quỷ | 51 | nam | 60 | phòng thủ 15, thể lực 19 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 687 | Giày Âu Cơ | 51 | nữ | 60 | phòng thủ 15, sinh lực 181 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 688 | Giày Đại Tướng | 51 | nữ | 60 | phòng thủ 15, sinh lực 157 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 689 | Giày Anh Hùng | 51 | nữ | 60 | phòng thủ 15, thân pháp 17 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 690 | Giày Phù Thủy | 51 | nữ | 60 | phòng thủ 15, thân pháp 13 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 691 | Giày Ma Cà Rồng | 51 | nữ | 60 | phòng thủ 15, sinh lực 215 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 692 | Tiên Hài | 101 | nam | 300 | phòng thủ 36, thân pháp 9, sinh lực 187, hammers 5 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được |
| 693 | Ma Hài | 101 | nam | 300 | phòng thủ 36, thân pháp 9, thể lực 11, hammers 5 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được |
| 694 | Giày Tử Thần | 101 | nam | 300 | phòng thủ 36, thân pháp 11, thể lực 9, hammers 5 | ✅ Đã đo chỉ số đo trên 7 món thật | mặc được |
| 695 | Giày Thần Long | 101 | nam | 300 | phòng thủ 36, thân pháp 11, sinh lực 240, hammers 5 | ✅ Đã đo chỉ số đo trên 7 món thật | mặc được |
| 696 | Tiên Hài | 101 | nữ | 300 | phòng thủ 36, hammers 5 | ❓ Chưa điều tra chưa có số đo nào (bậc 101 chưa có khoảng) | mặc được |
| 697 | Ma Hài | 101 | nữ | 300 | phòng thủ 36, thân pháp 8, thể lực 10, hammers 5 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |
| 698 | Giày Tử Thần | 101 | nữ | 300 | phòng thủ 36, thân pháp 8, nội lực 12, hammers 5 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được |
| 699 | Giày Thần Long | 101 | nữ | 300 | phòng thủ 36, hammers 5 | ❓ Chưa điều tra chưa có số đo nào (bậc 101 chưa có khoảng) | mặc được |

## 9 Dây chuyền

| Mã | Tên | Cấp | Giới tính | Độ bền | Chỉ số trên server | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 700 | Dây Chuyền Trơn | 1 |  | 60 | tấn công 9, chí mạng 1 | ✅ Đã đo chỉ số đo trên 9 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 701 | Dây Chuyền Hào Kiệt | 1 |  | 60 | tấn công 7, nội lực 11 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 702 | Dây Chuyền Âu Lạc | 1 |  | 60 | tấn công 7, nội lực 12 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được (rơi ở quái cấp 1–20; bán ở NPC) |
| 703 | Dây Chuyền Đại Hiệp | 21 |  | 60 | tấn công 11, chí mạng 1 | ✅ Đã đo chỉ số đo trên 9 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 704 | Dây Chuyền Thái Cực | 21 |  | 60 | tấn công 11, chí mạng 1 | ✅ Đã đo chỉ số đo trên 7 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 705 | Dây Chuyền Tiên Phong | 21 |  | 60 | tấn công 11, thân pháp 13 | ✅ Đã đo chỉ số đo trên 6 món thật | mặc được (rơi ở quái cấp 21–50; bán ở NPC) |
| 706 | Dây Chuyền Đại Tướng | 51 |  | 60 | tấn công 15, cường lực 28 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 707 | Dây Chuyền Anh Hùng | 51 |  | 60 | tấn công 15, nội lực 30 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 708 | Dây Chuyền Long Cơ | 51 |  | 60 | tấn công 15, cường lực 22 | ✅ Đã đo chỉ số đo trên 4 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 709 | Dây Chuyền Quỷ | 51 |  | 60 | tấn công 15, chí mạng 1 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 710 | Dây Chuyền Ma Cà Rồng | 51 |  | 60 | tấn công 15, cường lực 30 | ✅ Đã đo chỉ số đo trên 1 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 711 | Dây Chuyền Chữ Thập | 51 |  | 60 | tấn công 15, chí mạng 3 | ✅ Đã đo chỉ số đo trên 2 món thật | mặc được (rơi ở quái cấp 51–100; bán ở NPC) |
| 712 | Tiên Liên | 101 |  | 300 | tấn công 22, chí mạng 3, cường lực 22, hammers 5 | ✅ Đã đo chỉ số đo trên 5 món thật | mặc được |
| 713 | Ma Liên | 101 |  | 300 | tấn công 22, chí mạng 2, sinh lực 479, hammers 5 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được |
| 714 | Dây Chuyền Tử Thần | 101 |  | 300 | tấn công 22, chí mạng 3, cường lực 19, hammers 5 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được |
| 715 | Dây Chuyền Thần Long | 101 |  | 300 | tấn công 22, chí mạng 2, cường lực 19, hammers 5 | ✅ Đã đo chỉ số đo trên 3 món thật | mặc được |

## 10 Đá nâng cấp

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 411 | Đá cấp 1 | 999 | Đá nâng cấp, giá trị 1 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Quái M1, M2 (Sơn Tặc, Chỉ Huy Sơn Tặc); Tách đá (+1 trả 2 viên). Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (rơi ở quái cấp 1–10) |
| 412 | Đá cấp 2 | 999 | Đá nâng cấp, giá trị 4 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Quái M1, M2; luyện. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (rơi ở quái cấp 1–20) |
| 413 | Đá cấp 3 | 999 | Đá nâng cấp, giá trị 16 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Quái M2, M10 Cửu Phong; luyện. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (rơi ở quái cấp 11–40) |
| 414 | Đá cấp 4 | 999 | Đá nâng cấp, giá trị 64 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Quái M10 Cửu Phong; luyện. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (rơi ở quái cấp 21–60) |
| 415 | Đá cấp 5 | 999 | Đá nâng cấp, giá trị 256 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Luyện; quà ngày Điểm danh (×2); quà online 60 phút; quà tham gia Bạch Hổ; thư quà đạt cấp 20. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (rơi ở quái cấp 41–250; quà Phúc lợi) |
| 416 | Đá cấp 6 | 999 | Đá nâng cấp, giá trị 1.024 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Cửa hàng [Kim] 2 Kim (ô 404); luyện; Điểm danh; quà online 180 phút; Rương Đá Nâng Cấp. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (quà Phúc lợi) |
| 417 | Đá cấp 7 | 999 | Đá nâng cấp, giá trị 4.096 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Cửa hàng [Kim] 7 Kim (ô 405); luyện; Điểm danh, mốc tháng 14 ngày; Rương Đá Nâng Cấp. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (quà Phúc lợi) |
| 418 | Đá cấp 8 | 999 | Đá nâng cấp, giá trị 16.384 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Cửa hàng [Kim] 30 Kim (ô 406); luyện; Rương Đá Nâng Cấp. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) |
| 419 | Đá cấp 9 | 999 | Đá nâng cấp, giá trị 65.536 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Cửa hàng [Kim] 120 Kim (ô 407); luyện; quà thăng cấp 75 (×3). Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) (quà Phúc lợi) |
| 420 | Đá cấp 10 | 999 | Đá nâng cấp, giá trị 262.144 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Cửa hàng [Kim] 480 Kim (ô 408); luyện. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) |
| 421 | Đá cấp 11 | 999 | Đá nâng cấp, giá trị 1.048.576 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Cửa hàng [Kim] 1.900 Kim (ô 409); luyện. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) |
| 422 | Đá cấp 12 | 999 | Đá nâng cấp, giá trị 4.194.304 Đá cấp 1 (Đá cấp k = 4^(k−1) Đá cấp 1; 4 viên cấp k = 1 viên cấp k+1). Dùng ở Pháp sư: Nâng cấp (đặt tối đa 18 viên, tỉ lệ = tổng giá trị / R của lần nâng, chạm trần thì thôi tăng; mọi viên đã đặt đều mất) và Luyện đá (2–24 viên ra 1 viên cấp cao hơn, phải trên 40%; phí ⌈0,4 × giá trị viên ra⌉ tiền khoá, hoặc Xu ở Luyện đá [Xu] khi mọi viên chưa khoá). Chồng 999 viên một ô từ bảng 29. [Đo] | Chỉ luyện (4 Đá cấp 11), không bán. Đá rơi và đá Tách đá đã khoá; mua bằng Kim thì chưa khoá. | Pháp sư: nâng cấp, luyện đá | ✅ Đã đo  | Pháp sư (đá) |

## 20 Bình

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 0 | Hoàn Linh Dược | 999 | Bình máu, chỉ dùng trong trận: đến lượt mình bấm Túi đồ ở cột trái bàn cờ, chạm bình để dùng (mỗi lượt 1 món, dùng là mất lượt; đấu người chơi vẫn dùng được). Mô tả ghi 'Bơm 30% sinh lực' nhưng đo 344/344 lần hồi đúng ⌊25% HP tối đa⌋ (+36 ở 145, +140 ở 561). Ngoài trận server trả 'Vật phẩm không thể sử dụng!'. [Đo] | Lái Buôn → Dược phẩm: 109 Xu (ô 0) hoặc 120 tiền khoá (ô 4, món bị khoá); quà ngày Điểm danh (×5); quà thăng cấp 30 (×10); thư Quà Alpha Test Ngày 1 (×10). | dùng vật phẩm trong trận | ✅ Đã đo  | dùng được (quà Phúc lợi; bán ở NPC) |
| 10001 | Kim Đan Dược | 999 | Bình nội lực, chỉ dùng trong trận (nút Túi đồ): +25 nội lực mỗi viên, đúng 1 thành (25% của 100) để dùng kỹ năng; mỗi lượt 1 món, dùng là mất lượt. [Đo] | Lái Buôn → Dược phẩm: 109 Xu (ô 1) hoặc 120 tiền khoá (ô 5); quà ngày Điểm danh (×5); quà thăng cấp 30 (×10); có thể ra từ Trứng Gà (đo 1 lần). | dùng vật phẩm trong trận | ✅ Đã đo  | dùng được (quà Phúc lợi; bán ở NPC) |

## 21 Búa

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 10002 | Búa Sửa Chữa | 999 | Sửa trang bị: 1 búa sửa 1 món về đầy độ bền (0/60 → 60/60), không tốn Xu (gói c2s/48). Món hết độ bền không cộng chỉ số nào cho tới khi sửa; dưới 10% độ bền game báo 'X sắp hỏng, hãy sửa'. Cửa sổ Tự động của game có ô 'Tự sửa đồ hỏng sau trận'. [Đo] | Lái Buôn → Dược phẩm: 73 Xu (ô 2) hoặc 80 tiền khoá (ô 6); quà ngày Điểm danh (×5); Quà Alpha Test Ngày 1 (×10). | sửa đồ | ✅ Đã đo  | sửa đồ (quà Phúc lợi; bán ở NPC) |

## 22 Nguyên liệu, vật phẩm khác

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 8 | Bùa May Mắn | 999 | Bùa tăng 5% tỉ lệ thành công khi đập (nâng cấp) đồ ở Pháp sư. Chưa thấy ở cửa hàng, đồ rơi hay trong túi nick nào; chưa đo Pháp sư còn nhận bùa này không (luật nâng cấp hiện chỉ có đá và bùa bảo vệ). [Mô tả game] | Chưa có nguồn trong repo. | Pháp sư: nâng cấp | 🟡 Đo một phần còn thiếu: Còn dùng được không | có dữ liệu, chưa dùng được |
| 9 | Kim Thạch | 999 | Nguyên liệu chế đồ ở Pháp sư → Chế tạo: 100 viên mỗi lần chế cánh (cùng 1 Lông Vũ/Vuốt Quỷ và 100 viên còn lại; thất bại mất 50) và 30 viên khi chế Băng Kiếm (20 Băng Tâm + 30 Kim Thạch + 30 Huyết Thạch, 100%). Mỗi loại phải đủ số trong một ô. [Đo] | Mở Bình Huyết Linh (Đầy); phần thưởng Bạch Hổ Thống Lĩnh. Không cửa hàng nào bán. | Pháp sư: chế tạo (cánh, Băng Kiếm) | ✅ Đã đo  | có dữ liệu, chưa dùng được |
| 10 | Huyết Thạch | 999 | Nguyên liệu chế đồ ở Pháp sư → Chế tạo: 100 viên mỗi lần chế cánh (cùng 1 Lông Vũ/Vuốt Quỷ và 100 viên còn lại; thất bại mất 50) và 30 viên khi chế Băng Kiếm (20 Băng Tâm + 30 Kim Thạch + 30 Huyết Thạch, 100%). Mỗi loại phải đủ số trong một ô. [Đo] | Mở Bình Huyết Linh (Đầy); phần thưởng Bạch Hổ Thống Lĩnh; Trứng Gà (đo 1 lần ra 1 Huyết Thạch). Không cửa hàng nào bán. | Pháp sư: chế tạo (cánh, Băng Kiếm) | ✅ Đã đo  | có dữ liệu, chưa dùng được |
| 11 | Bùa Bảo Hộ | 999 | Bùa 'bảo hộ đập đồ thất bại không bị mất đồ, tối đa tụt 2 cấp'. Luật nâng cấp hiện tại không làm mất đồ (thất bại tụt về mốc +4/+8/+12/+14) và đã có Bùa bảo vệ 35–38, nên có lẽ là bùa của luật cũ [Suy luận]; chưa thấy ở đâu. [Mô tả game] | Chưa có nguồn trong repo. | Pháp sư: nâng cấp | 🟡 Đo một phần còn thiếu: Còn dùng được không | có dữ liệu, chưa dùng được |
| 13 | Lông Vũ | 999 | Mảnh hiếm chế Cánh Tiên (393) ở Pháp sư → Chế tạo → Chế tạo cánh: 1 mảnh + 100 Kim Thạch + 100 Huyết Thạch, 50% thành công, không tốn Xu; thất bại mất 1 mảnh, 50 Kim Thạch, 50 Huyết Thạch. [Cẩm nang] | Cơ hội khi mở Bình Huyết Linh (Đầy); Rương nguyên liệu hiếm (642). | Pháp sư: chế tạo (cánh) | 📖 Có tài liệu  | có dữ liệu, chưa dùng được |
| 14 | Vuốt Quỷ | 999 | Mảnh hiếm chế Cánh Quỷ (396) ở Pháp sư → Chế tạo → Chế tạo cánh: 1 mảnh + 100 Kim Thạch + 100 Huyết Thạch, 50% thành công, không tốn Xu; thất bại mất 1 mảnh, 50 Kim Thạch, 50 Huyết Thạch. [Cẩm nang] | Cơ hội khi mở Bình Huyết Linh (Đầy); Rương nguyên liệu hiếm (642). | Pháp sư: chế tạo (cánh) | 📖 Có tài liệu  | có dữ liệu, chưa dùng được |
| 15 | Bí Ngô | 999 | Vật phẩm sự kiện theo dịp; dịp: Halloween (bí ngô) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 16 | Bình Huyết Linh (Rỗng) | 999 | Bình rỗng để lấy nguyên liệu cánh: mặc Băng Kiếm (292, cấp 51) và mang bình trong túi khi đánh Bạch Hổ Thống Lĩnh; gây đủ sát thương thì bình thành Bình Huyết Linh (Đầy), tối đa 3 bình mỗi lần boss xuất hiện. Không mặc Băng Kiếm thì server báo 'Cần mặc Băng Kiếm để làm đầy Bình Huyết Linh'. [Đo] | Lái Buôn → Dược phẩm 4.000 Xu (ô 415); Pháp sư → Chế tạo → Đổi Băng Tâm lấy bình rỗng: 8 Băng Tâm đổi 1 bình (đã khoá, đo O1). | Bạch Hổ | 🟡 Đo một phần còn thiếu: Ngưỡng sát thương | có dữ liệu, chưa dùng được (rơi ở quái cấp 31–250) |
| 18 | Hỏa Linh Châu | 999 | Nguyên liệu đổi hệ trang bị: Pháp sư → Trang bị → Đổi hệ trang bị, 1 / 3 / 10 viên cho món bậc 1–21 / 51 / 101 [Đo CR1 lời cửa sổ]. Server đổi món sang hệ Hỏa (project đặt, CR1 chưa đổi thật). [Mô tả game] | Cửa hàng [Kim] 30 Kim [Đo 30/11]; server bán từ 04/12. | đổi hệ trang bị | 🟡 Đo một phần còn thiếu: Đổi hệ ở đâu, luật | Pháp sư (đổi hệ) (bán ở NPC) |
| 19 | Lôi Linh Châu | 999 | Nguyên liệu đổi hệ trang bị: Pháp sư → Trang bị → Đổi hệ trang bị, 1 / 3 / 10 viên cho món bậc 1–21 / 51 / 101 [Đo CR1 lời cửa sổ]. Server đổi món sang hệ Lôi (project đặt, CR1 chưa đổi thật). [Mô tả game] | Cửa hàng [Kim] 30 Kim [Đo 30/11]; server bán từ 04/12. | đổi hệ trang bị | 🟡 Đo một phần còn thiếu: Đổi hệ ở đâu, luật | Pháp sư (đổi hệ) (bán ở NPC) |
| 20 | Thủy Linh Châu | 999 | Nguyên liệu đổi hệ trang bị: Pháp sư → Trang bị → Đổi hệ trang bị, 1 / 3 / 10 viên cho món bậc 1–21 / 51 / 101 [Đo CR1 lời cửa sổ]. Server đổi món sang hệ Thủy (project đặt, CR1 chưa đổi thật). [Mô tả game] | Cửa hàng [Kim] 30 Kim [Đo 30/11]; server bán từ 04/12. | đổi hệ trang bị | 🟡 Đo một phần còn thiếu: Đổi hệ ở đâu, luật | Pháp sư (đổi hệ) (bán ở NPC) |
| 21 | Băng Tâm | 999 | Nguyên liệu Băng Kiếm: Pháp sư → Chế tạo → Chế Băng Kiếm cần 20 Băng Tâm + 30 Kim Thạch + 30 Huyết Thạch (100%, mặc vào thì khoá giao dịch). Hoặc Pháp sư → Chế tạo → Đổi Băng Tâm lấy bình rỗng: 8 Băng Tâm = 1 Bình Huyết Linh (Rỗng) (Đổi 1, 5 bình hay hết; không tốn Xu). [Đo] | Lái Buôn → Dược phẩm 500 Xu (ô cửa hàng 487). | Pháp sư: chế tạo (Băng Kiếm, đổi bình) | ✅ Đã đo  | có dữ liệu, chưa dùng được |
| 22 | Hộp Quà Noel | 999 | Vật phẩm sự kiện theo dịp; dịp: Noel [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 23 | Tất Noel Đỏ | 999 | Vật phẩm sự kiện theo dịp; dịp: Noel [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 24 | Tất Noel Xanh | 999 | Vật phẩm sự kiện theo dịp; dịp: Noel [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 25 | Bao Lì Xì | 999 | Vật phẩm sự kiện theo dịp; dịp: Tết (lì xì) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 26 | Dừa | 999 | Vật phẩm sự kiện theo dịp; dịp: Tết: một trong năm quả 'cầu–dừa–đủ–xoài' (Mãng Cầu, Dừa, Đu Đủ, Xoài, Sung), có lẽ gom đủ để có Mâm Ngũ Quả (31) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 27 | Sung | 999 | Vật phẩm sự kiện theo dịp; dịp: Tết: một trong năm quả 'cầu–dừa–đủ–xoài' (Mãng Cầu, Dừa, Đu Đủ, Xoài, Sung), có lẽ gom đủ để có Mâm Ngũ Quả (31) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 28 | Xoài | 999 | Vật phẩm sự kiện theo dịp; dịp: Tết: một trong năm quả 'cầu–dừa–đủ–xoài' (Mãng Cầu, Dừa, Đu Đủ, Xoài, Sung), có lẽ gom đủ để có Mâm Ngũ Quả (31) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 29 | Đu Đủ | 999 | Vật phẩm sự kiện theo dịp; dịp: Tết: một trong năm quả 'cầu–dừa–đủ–xoài' (Mãng Cầu, Dừa, Đu Đủ, Xoài, Sung), có lẽ gom đủ để có Mâm Ngũ Quả (31) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 30 | Mãng Cầu | 999 | Vật phẩm sự kiện theo dịp; dịp: Tết: một trong năm quả 'cầu–dừa–đủ–xoài' (Mãng Cầu, Dừa, Đu Đủ, Xoài, Sung), có lẽ gom đủ để có Mâm Ngũ Quả (31) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 🟡 Đo một phần còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 31 | Mâm Ngũ Quả | 999 | Vật phẩm sự kiện theo dịp; dịp: Tết: có lẽ ghép từ năm loại quả 26–30 rồi đổi quà [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 32 | Bùa Xanh | 999 | Vật phẩm sự kiện theo dịp; dịp: chưa rõ dịp [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 33 | Hộp Quà Ác Ma | 999 | Vật phẩm sự kiện theo dịp; dịp: có lẽ Halloween (ác ma) [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 34 | Ấn Rồng | 999 | Vật phẩm sự kiện theo dịp; dịp: chưa rõ dịp, có lẽ năm Rồng [Đoán]. Repo không có sự kiện nào ngoài Lật hình may mắn nên chưa biết đổi hay dùng ở đâu. [Mô tả game] | Sự kiện theo mùa (chưa có nguồn trong repo). | sự kiện | 📖 Có tài liệu còn thiếu: Đổi gì, ở đâu | có dữ liệu, chưa dùng được |
| 35 | Bùa bảo vệ sơ cấp | 999 | Bùa bảo vệ khi nâng cấp ở Pháp sư → Nâng cấp: đặt cùng đá (c2s/97 loại 1); nâng thất bại thì món giữ nguyên cấp thay vì tụt về mốc +4/+8/+12/+14. Dùng cho lần nâng tới +8 (mô tả: 'từ cấp 1 đến cấp 8'). Bùa mất cả khi thành công lẫn thất bại; chỉ có ích ở lần nâng có thể tụt cấp (+5–7, +9–11, +13, +15). [Đo] | Cửa hàng [Kim] của Lái Buôn 10 Kim (ô 301), món chưa khoá; mốc Điểm danh tháng 21 ngày. | Pháp sư: nâng cấp | ✅ Đã đo  | Pháp sư (bùa tới +8) (quà Phúc lợi; bán ở NPC) |
| 36 | Bùa bảo vệ trung cấp | 999 | Bùa bảo vệ khi nâng cấp ở Pháp sư → Nâng cấp: đặt cùng đá (c2s/97 loại 1); nâng thất bại thì món giữ nguyên cấp thay vì tụt về mốc +4/+8/+12/+14. Dùng cho lần nâng tới +12 (mô tả: 'từ cấp 1 đến cấp 12'). Bùa mất cả khi thành công lẫn thất bại; chỉ có ích ở lần nâng có thể tụt cấp (+5–7, +9–11, +13, +15). [Cẩm nang] | Cửa hàng [Kim] của Lái Buôn 45 Kim (ô 302), món chưa khoá; quà thăng cấp 101. | Pháp sư: nâng cấp | ✅ Đã đo  | Pháp sư (bùa tới +12) (quà Phúc lợi; bán ở NPC) |
| 37 | Bùa bảo vệ cao cấp | 999 | Bùa bảo vệ khi nâng cấp ở Pháp sư → Nâng cấp: đặt cùng đá (c2s/97 loại 1); nâng thất bại thì món giữ nguyên cấp thay vì tụt về mốc +4/+8/+12/+14. Dùng cho lần nâng tới +14 (mô tả: 'từ cấp 1 đến cấp 14'). Bùa mất cả khi thành công lẫn thất bại; chỉ có ích ở lần nâng có thể tụt cấp (+5–7, +9–11, +13, +15). [Cẩm nang] | Cửa hàng [Kim] của Lái Buôn 150 Kim (ô 303), món chưa khoá. | Pháp sư: nâng cấp | ✅ Đã đo  | Pháp sư (bùa tới +14) (bán ở NPC) |
| 38 | Bùa bảo vệ siêu cấp | 999 | Bùa bảo vệ khi nâng cấp ở Pháp sư → Nâng cấp: đặt cùng đá (c2s/97 loại 1); nâng thất bại thì món giữ nguyên cấp thay vì tụt về mốc +4/+8/+12/+14. Dùng cho lần nâng tới +16 (mô tả: 'từ cấp 1 đến cấp 16'). Bùa mất cả khi thành công lẫn thất bại; chỉ có ích ở lần nâng có thể tụt cấp (+5–7, +9–11, +13, +15). [Cẩm nang] | Cửa hàng [Kim] của Lái Buôn 350 Kim (ô 304), món chưa khoá. | Pháp sư: nâng cấp | ✅ Đã đo  | Pháp sư (bùa tới +16) (bán ở NPC) |
| 39 | Vé may mắn | 999 | Vé lật hình: nút Sự kiện (góc trên phải) → Lật hình may mắn, mỗi lượt lật tốn 1 vé; chạm 1 trong 9 ô rồi bấm Chọn, quà của ô vào hành trang; Lật x10 cần ít nhất 10 vé; hành trang đầy thì dừng lật. [Cẩm nang] | Cửa hàng [Kim] của Lái Buôn 5 Kim (ô 306); quà ngày Điểm danh (×1); mốc Điểm danh tháng 7 ngày và 28 ngày. | lật hình may mắn | 📖 Có tài liệu  | lật hình may mắn (quà Phúc lợi; bán ở NPC) |
| 40 | Xu | 999 | Xu: tiền dùng ở Chợ trời, góp quân lương, chế tạo trang bị, cửa hàng [Xu]. Mã này là tiền ở dạng vật phẩm trong thư quà và đồ rơi trên đất: số lượng = số tiền, nhặt hay nhận thư thì cộng thẳng vào ví, không chiếm ô túi. [Đo] | Bán đồ ở Chợ trời, Điểm năng động, đổi Kim. | tiền tệ | ✅ Đã đo tiền | tiền (ví), không phải món trong túi |
| 41 | tiền khoá | 999 | tiền khoá: tiền mua đồ ở cửa hàng NPC (đồ mua bị khoá giao dịch) và trả phí cường hoá/Pháp sư; thiếu thì lấy cả Xu. Mã này là tiền ở dạng vật phẩm trong thư quà và đồ rơi trên đất: số lượng = số tiền, nhặt hay nhận thư thì cộng thẳng vào ví, không chiếm ô túi. [Đo] | Quái rơi (44% trận thắng, 121–2.370 mỗi đống tuỳ map), nhiệm vụ ngày, Phúc lợi, đầy thanh Vàng 10.000. | tiền tệ | ✅ Đã đo tiền của game gốc, bản làm lại đã bỏ | không có: loại tiền này đã bỏ, mọi chỗ game gốc trả hay phát nó nay là Xu |
| 42 | Kim | 999 | Kim: tiền nạp, dùng cho Nâng cấp [Cẩn thận], cửa hàng [Kim], Bảo Điển, chat Thế giới (1 Kim/tin), lập sứ quân (500), đổi 50 Kim lấy 50.000 Xu hoặc 55.000 tiền khoá ở Hương Lão Trần Bá. Mã này là tiền ở dạng vật phẩm trong thư quà và đồ rơi trên đất: số lượng = số tiền, nhặt hay nhận thư thì cộng thẳng vào ví, không chiếm ô túi. [Đo] | Nạp tiền; thư quà (giftcode, đền bù). | tiền tệ | ✅ Đã đo tiền | tiền (ví), không phải món trong túi |
| 43 | Đá cấp 9 | 999 | Cùng tên, cùng mô tả 'Nguyên liệu nâng cấp vật phẩm' với Đá cấp 9 (mã 419) nhưng là loại 22. Chưa thấy ở túi, đồ rơi hay cửa hàng; chưa biết Pháp sư có nhận để nâng cấp, luyện đá không. [Mô tả game] | Chưa thấy. | Pháp sư: nâng cấp | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 44 | tiền khoá | 999 | Bản thứ hai của tiền khoá (mô tả chỉ ghi 'tiền khoá'); chưa thấy trong thư, đồ rơi hay túi nào. Có lẽ là mã cũ trùng với 41 [Đoán]. [Đoán] | Chưa thấy. | tiền tệ | 📝 Chỉ có mô tả  | chưa có |
| 45 | Đá cấp 11 | 999 | Cùng tên, cùng mô tả 'Nguyên liệu nâng cấp vật phẩm' với Đá cấp 11 (mã 421) nhưng là loại 22. Chưa thấy ở túi, đồ rơi hay cửa hàng; chưa biết Pháp sư có nhận để nâng cấp, luyện đá không. [Mô tả game] | Chưa thấy. | Pháp sư: nâng cấp | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 46 | Đá cấp 12 | 999 | Cùng tên, cùng mô tả 'Nguyên liệu nâng cấp vật phẩm' với Đá cấp 12 (mã 422) nhưng là loại 22. Chưa thấy ở túi, đồ rơi hay cửa hàng; chưa biết Pháp sư có nhận để nâng cấp, luyện đá không. [Mô tả game] | Chưa thấy. | Pháp sư: nâng cấp | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 432 | Túi vải cấp 1 | 999 | Túi vải cấp 1: dùng để mở rộng hành trang thêm 6 ô. Túi mặc định 42 ô (bản 1.1.1); túi đầy thì mua, nhặt, tách đá bị từ chối ('Rương đã đầy… mua thêm ngăn chứa'). Chồng 999 từ bảng 29. [Mô tả game] | Cửa hàng [Kim] 10 Kim [Đo 30/11]. Cửa hàng [Kim] 10 Kim (ô 307). | mở rộng túi | 🟡 Đo một phần còn thiếu: Mua ô bằng Kim (đường khác) | dùng được (bán ở NPC) |
| 433 | Túi vải cấp 2 | 999 | Túi vải cấp 2: dùng để mở rộng hành trang thêm 6 ô, phải dùng sau Túi vải cấp 1. Túi mặc định 42 ô (bản 1.1.1); túi đầy thì mua, nhặt, tách đá bị từ chối ('Rương đã đầy… mua thêm ngăn chứa'). Chồng 999 từ bảng 29. [Mô tả game] | Cửa hàng [Kim] 10 Kim [Đo 30/11]. Cửa hàng [Kim] 12 Kim (ô 403). | mở rộng túi | 🟡 Đo một phần còn thiếu: Mua ô bằng Kim (đường khác) | dùng được (bán ở NPC) |
| 592 | Da Bậc 1 | 999 | Nguyên liệu chế Nón và Áo Bậc I (cấp mặc 21) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 2.400 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Quái map cấp 40 (M10 Cửu Phong, đống 2–6); thư Quà Alpha Test có Bậc 2, 3. | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 21–50) |
| 593 | Da Bậc 2 | 999 | Nguyên liệu chế Nón và Áo Bậc II (cấp mặc 51) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 26.500 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 51–100) |
| 594 | Da Bậc 3 | 999 | Nguyên liệu chế Nón và Áo Bậc III (cấp mặc 101) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 90.000 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 101–250) |
| 595 | Da Bậc 4 | 999 | Nguyên liệu chế Nón và Áo bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 596 | Da Bậc 5 | 999 | Nguyên liệu chế Nón và Áo bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 597 | Da Bậc 6 | 999 | Nguyên liệu chế Nón và Áo bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 598 | Quặng Bậc 1 | 999 | Nguyên liệu chế Vũ khí và Nhẫn Bậc I (cấp mặc 21) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 2.400 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Quái map cấp 40 (M10 Cửu Phong, đống 2–6); thư Quà Alpha Test có Bậc 2, 3. | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 21–50) |
| 599 | Quặng Bậc 2 | 999 | Nguyên liệu chế Vũ khí và Nhẫn Bậc II (cấp mặc 51) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 26.500 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 51–100) |
| 600 | Quặng Bậc 3 | 999 | Nguyên liệu chế Vũ khí và Nhẫn Bậc III (cấp mặc 101) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 90.000 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 101–250) |
| 601 | Quặng Bậc 4 | 999 | Nguyên liệu chế Vũ khí và Nhẫn bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 602 | Quặng Bậc 5 | 999 | Nguyên liệu chế Vũ khí và Nhẫn bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 603 | Quặng Bậc 6 | 999 | Nguyên liệu chế Vũ khí và Nhẫn bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 604 | Gỗ Bậc 1 | 999 | Nguyên liệu chế Áo và Vũ khí Bậc I (cấp mặc 21) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 2.400 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Quái map cấp 40 (M10 Cửu Phong, đống 2–6); thư Quà Alpha Test có Bậc 2, 3. | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 21–50) |
| 605 | Gỗ Bậc 2 | 999 | Nguyên liệu chế Áo và Vũ khí Bậc II (cấp mặc 51) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 26.500 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 51–100) |
| 606 | Gỗ Bậc 3 | 999 | Nguyên liệu chế Áo và Vũ khí Bậc III (cấp mặc 101) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 90.000 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 101–250) |
| 607 | Gỗ Bậc 4 | 999 | Nguyên liệu chế Áo và Vũ khí bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 608 | Gỗ Bậc 5 | 999 | Nguyên liệu chế Áo và Vũ khí bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 609 | Gỗ Bậc 6 | 999 | Nguyên liệu chế Áo và Vũ khí bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 610 | Linh Thạch Bậc 1 | 999 | Nguyên liệu chế Nón và Nhẫn Bậc I (cấp mặc 21) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 2.400 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Quái map cấp 40 (M10 Cửu Phong, đống 2–6); thư Quà Alpha Test có Bậc 2, 3. | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 21–50) |
| 611 | Linh Thạch Bậc 2 | 999 | Nguyên liệu chế Nón và Nhẫn Bậc II (cấp mặc 51) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 26.500 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 51–100) |
| 612 | Linh Thạch Bậc 3 | 999 | Nguyên liệu chế Nón và Nhẫn Bậc III (cấp mặc 101) ở Pháp sư → Chế tạo → Chế tạo trang bị: mỗi món cần 24 viên của mỗi loại trong hai loại (Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch) và 90.000 Xu; Bậc II cần cấp 51, Bậc III cần cấp 101. Đồ ra có hệ ngẫu nhiên và phẩm chất (đo ra Nhẫn Thái Cực Quý). [Đo] | Thư Quà Alpha Test (×500); quái cấp cao (chưa đo map). | Pháp sư: chế tạo (trang bị) | ✅ Đã đo  | có dữ liệu, chưa dùng được (rơi ở quái cấp 101–250) |
| 613 | Linh Thạch Bậc 4 | 999 | Nguyên liệu chế Nón và Nhẫn bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 614 | Linh Thạch Bậc 5 | 999 | Nguyên liệu chế Nón và Nhẫn bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 615 | Linh Thạch Bậc 6 | 999 | Nguyên liệu chế Nón và Nhẫn bậc cao (bậc 151/201), mô tả ghi 'chưa mở'. [Mô tả game] | Chưa mở. | Pháp sư: chế tạo (trang bị) | 📝 Chỉ có mô tả  | có dữ liệu, chưa dùng được |
| 616 | Chuyển hoá trang bị sơ cấp | 999 | Chuyển cấp cường hoá: Pháp sư → Trang bị → Chuyển hoá trang bị, đặt món nguồn đã cường hoá (tối đa +10), món đích +0 cùng loại, bậc bằng hoặc cao hơn, và 1 vật phẩm này; luôn thành công, không tốn Xu; nguồn về +0, đích lên đúng cấp của nguồn (chặn ở trần của đích) và bị khoá giao dịch. Món có hạn dùng không chuyển hoá được. [Đo] | Cửa hàng [Kim] 30 Kim (ô 480). | Pháp sư: chuyển hoá | ✅ Đã đo  | Pháp sư (chuyển hoá) (bán ở NPC) |
| 617 | Chuyển hoá trang bị trung cấp | 999 | Chuyển cấp cường hoá: Pháp sư → Trang bị → Chuyển hoá trang bị, đặt món nguồn đã cường hoá (tối đa +13), món đích +0 cùng loại, bậc bằng hoặc cao hơn, và 1 vật phẩm này; luôn thành công, không tốn Xu; nguồn về +0, đích lên đúng cấp của nguồn (chặn ở trần của đích) và bị khoá giao dịch. Món có hạn dùng không chuyển hoá được. [Đo] | Cửa hàng [Kim] 150 Kim (ô 481); quà thăng cấp 51. | Pháp sư: chuyển hoá | ✅ Đã đo  | Pháp sư (chuyển hoá) (quà Phúc lợi; bán ở NPC) |
| 618 | Chuyển hoá trang bị cao cấp | 999 | Chuyển cấp cường hoá: Pháp sư → Trang bị → Chuyển hoá trang bị, đặt món nguồn đã cường hoá (tối đa +16), món đích +0 cùng loại, bậc bằng hoặc cao hơn, và 1 vật phẩm này; luôn thành công, không tốn Xu; nguồn về +0, đích lên đúng cấp của nguồn (chặn ở trần của đích) và bị khoá giao dịch. Món có hạn dùng không chuyển hoá được. [Đo] | Cửa hàng [Kim] 500 Kim (ô 482). | Pháp sư: chuyển hoá | ✅ Đã đo  | Pháp sư (chuyển hoá) (bán ở NPC) |
| 619 | Túi vải cấp 3 | 999 | Túi vải cấp 3: dùng để mở rộng hành trang thêm 6 ô, phải dùng sau Túi vải cấp 2. Túi mặc định 42 ô (bản 1.1.1); túi đầy thì mua, nhặt, tách đá bị từ chối ('Rương đã đầy… mua thêm ngăn chứa'). Chồng 999 từ bảng 29. [Mô tả game] | Game gốc: chưa thấy nguồn (Cửa hàng [Kim] open beta không bán). Server: Cửa hàng [Kim] 10 Kim (ô 567) [project đặt 03/12]. | mở rộng túi | 🟡 Đo một phần còn thiếu: Mua ô bằng Kim (đường khác) | dùng được (bán ở NPC) |
| 620 | Túi vải cấp 4 | 999 | Túi vải cấp 4: dùng để mở rộng hành trang thêm 6 ô, phải dùng sau Túi vải cấp 3. Túi mặc định 42 ô (bản 1.1.1); túi đầy thì mua, nhặt, tách đá bị từ chối ('Rương đã đầy… mua thêm ngăn chứa'). Chồng 999 từ bảng 29. [Mô tả game] | Cửa hàng [Kim] 10 Kim [Đo 30/11]. Chưa có nguồn trong repo. | mở rộng túi | 🟡 Đo một phần còn thiếu: Mua ô bằng Kim (đường khác) | dùng được (bán ở NPC) |
| 621 | Túi vải cấp 5 | 999 | Túi vải cấp 5: dùng để mở rộng hành trang thêm 6 ô, phải dùng sau Túi vải cấp 4; dùng được nhiều lần tới tối đa 90 ô. Túi mặc định 42 ô (bản 1.1.1); túi đầy thì mua, nhặt, tách đá bị từ chối ('Rương đã đầy… mua thêm ngăn chứa'). Chồng 999 từ bảng 29. [Mô tả game] | Cửa hàng [Kim] 20 Kim [Đo 30/11]. Chưa có nguồn trong repo. | mở rộng túi | 🟡 Đo một phần còn thiếu: Mua ô bằng Kim (đường khác) | dùng được (bán ở NPC) |
| 625 | Thẻ tuần | 999 | Thẻ tuần: dùng để kích hoạt thẻ, mỗi ngày nhận quà trong 7 ngày. Chưa thấy cửa sổ hay gói nhận quà thẻ trong repo, quà mỗi ngày chưa biết. [Mô tả game] | Chưa có nguồn; thường là gói nạp [Đoán]. | dùng vật phẩm ngoài trận (thẻ quà ngày) | 📖 Có tài liệu còn thiếu: Quà mỗi ngày, cách nhận | có dữ liệu, chưa dùng được |
| 626 | Thẻ tháng | 999 | Thẻ tháng: dùng để kích hoạt thẻ, mỗi ngày nhận quà trong 30 ngày. Chưa thấy cửa sổ hay gói nhận quà thẻ trong repo, quà mỗi ngày chưa biết. [Mô tả game] | Chưa có nguồn; thường là gói nạp [Đoán]. | dùng vật phẩm ngoài trận (thẻ quà ngày) | 📖 Có tài liệu còn thiếu: Quà mỗi ngày, cách nhận | có dữ liệu, chưa dùng được |
| 716 | Lệnh bài Lôi Đài | 9999 | Tiền riêng của Đấu Trường: đổi đồ ở Cửa hàng Lôi Đài trong Đấu Trường (danh hiệu Võ sĩ Lôi Đài 726 'đổi ở Cửa hàng Lôi Đài'). Chồng 9.999. Cẩm nang ghi Sảnh Lôi Đài 'không cược, không thưởng', nên chưa rõ lệnh bài có từ đâu (có lẽ Đấu trường xếp hạng) [Đoán]. [Mô tả game] | Chưa có nguồn trong repo. | Cửa hàng Lôi Đài | 📖 Có tài liệu còn thiếu: Dữ liệu mẫu của client (cờ debug f3584a = false, 'Mẫu Lôi Đài: 8 món, Bình Huyết Linh hết lượt'); Nguồn lệnh bài | có dữ liệu, chưa dùng được |
| 717 | Khai Linh Đan | 999 | Dùng ở Pháp sư → Linh thú & cánh → Khai Linh: mỗi viên nâng thú cưng +1 (tối đa +8), thêm 3% (thú Thường) vào một chỉ số ngẫu nhiên: phòng thủ, sức tấn công, kinh nghiệm, sát thương đánh thường / kỹ năng lên quái, sinh lực, đánh xuyên giáp (Slime, Dơi) [Đo ảnh 1.2.0 + người dùng 04/12]. docs/rules/smith.md#linh-thú. [Mô tả game] | Cửa hàng [Kim] 30 Kim [Đo 30/11]. Chưa có nguồn trong repo. | Pháp sư: Khai Linh thú cưng | 🟡 Đo một phần còn thiếu: Cửa sổ Khai Linh ở client; Luật Khai Linh | Pháp sư (Linh thú: Khai Linh) (bán ở NPC) |
| 718 | Tẩy Linh Phù | 99 | Dùng ở Pháp sư → Linh thú & cánh → Tẩy Linh: thú cưng về +0, xoá hết các dòng Khai Linh [người dùng 04/12]. docs/rules/smith.md#linh-thú. [Mô tả game] | Cửa hàng [Kim] 50 Kim [Đo 30/11]. Chưa có nguồn trong repo. | Pháp sư: Khai Linh thú cưng | 🟡 Đo một phần còn thiếu: Cửa sổ Khai Linh ở client; Luật Khai Linh | Pháp sư (Linh thú: Tẩy Linh) (bán ở NPC) |
| 719 | Định Linh Phù | 99 | Mô tả game: giữ lại dòng Khai Linh khi Tẩy Linh. Server chưa dùng: Tẩy Linh đưa thú về +0 (người dùng 04/12), công dụng thật chưa đo (TB11). [Mô tả game] | Chưa có nguồn trong repo (không bán). | Pháp sư: Khai Linh thú cưng | 🟡 Đo một phần còn thiếu: Cửa sổ Khai Linh ở client; Luật Khai Linh | có dữ liệu, chưa dùng được |

## 23 Tăng Kinh Nghiệm

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 7 | Tăng Kinh Nghiệm | 999 | x2 kinh nghiệm thắng trận trong 24 giờ kể từ lúc dùng, giờ trôi cả khi offline; dùng thêm khi còn hiệu lực thì cộng dồn (còn 8 giờ 23 phút + 24 giờ = 32 giờ 23 phút). Dùng ngoài trận ở túi (c2s/84 → s2c/84, hiệu ứng 'ef7' tỉ lệ 200000); hiện ngôi sao 'x2' dưới avatar. Xu không nhân đôi. [Đo] | Cửa hàng [Kim] của Lái Buôn 10 Kim (ô 3); quà ngày Điểm danh; mốc tháng 28 ngày; quà thăng cấp 21 và 40; thư quà đạt cấp 20; giftcode (Open Beta, Alpha Test). | dùng vật phẩm ngoài trận | 🟡 Đo một phần còn thiếu: Có cộng chỉ số không; Hình | dùng được (quà Phúc lợi; bán ở NPC) |
| 727 | Bùa Tự Động 1 giờ | 99 | Bùa cộng 1 giờ tự động đánh quái, cộng dồn không giới hạn; giờ chỉ trôi khi đang bật tự động. Cửa sổ Tự động (mở bằng c2s/1276) hiện 'Giờ tự động còn: H:MM:SS' và 'Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Kim.' hoặc 'Miễn phí hôm nay: a / b (đặt lại lúc 0:00)'. [Mô tả game] | Cửa hàng [Kim] 1 Kim [Đo 30/11]. Cửa hàng Kim (theo chữ của client, giá chưa đo); Chợ trời mục Vật Dụng (đã thấy). | tự động đánh | 📖 Có tài liệu còn thiếu: Giờ miễn phí; Giá | dùng được |
| 731 | Ẩn Binh Phù (7 ngày) | 999 | Trong 7 ngày kể từ lúc dùng, không nhận kinh nghiệm khi đánh, tính cả khi không đăng nhập; dùng thêm thì cộng dồn, gỡ sớm được (giữ cấp để farm). [Mô tả game] | Cửa hàng [Kim] (game gốc 15 Kim; ở đây chủ game tự thêm trong admin) | dùng vật phẩm (hiệu ứng có thời hạn) | ✅ Đã đo  | dùng được (chưa bán trong world.toml) |
| 732 | Ẩn Binh Phù (30 ngày) | 999 | Trong 30 ngày kể từ lúc dùng, không nhận kinh nghiệm khi đánh, tính cả khi không đăng nhập; dùng thêm thì cộng dồn, gỡ sớm được (giữ cấp để farm). [Mô tả game] | Cửa hàng [Kim] (game gốc 50 Kim; ở đây chủ game tự thêm trong admin) | dùng vật phẩm (hiệu ứng có thời hạn) | ✅ Đã đo  | dùng được (chưa bán trong world.toml) |

## 24 Tẩy điểm

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 47 | Tẩy Tủy Đan | 999 | Tẩy điểm tiềm năng: lấy lại toàn bộ điểm đã cộng vào Cường Lực, Nội Lực, Thân Pháp, Thể Lực để cộng lại (Chức năng → Nhân vật → Chỉ số). [Cẩm nang] | Cửa hàng [Kim] 30 Kim [Đo 30/11]. Cửa hàng [Kim] của Lái Buôn 30 Kim (ô 305). | tẩy điểm | 🟡 Đo một phần còn thiếu: Có trả cả 1 Thể Lực tự động mỗi cấp không | dùng được (bán ở NPC) |
| 645 | Tẩy Kinh Đan | 999 | Tẩy điểm kỹ năng: đưa mọi kỹ năng về cấp 0 và trả lại toàn bộ điểm kỹ năng đã cộng (học lại ở Chức năng → Nhân vật → Kỹ năng). [Cẩm nang] | Cửa hàng [Kim] 30 Kim [Đo 30/11]. Cửa hàng [Kim] của Lái Buôn 30 Kim (ô 488). | tẩy điểm | 🟡 Đo một phần còn thiếu: Có trả cả 1 Thể Lực tự động mỗi cấp không | dùng được (bán ở NPC) |

## 29 Trứng, bảo rương

| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |
|---|---|---|---|---|---|---|---|
| 10003 | Trứng Gà | 999 | Trứng đập ra 1 vật phẩm ngẫu nhiên: bấm Dùng ở túi (c2s/84), tốn 500 tiền khoá, cần 3 ô trống; server báo 'Đập … thành công, trừ …' và món ra vào ô trống. Đã thấy ra 252 tiền khoá, 1 Huyết Thạch, 1 Kim Đan Dược. [Đo] | Quái rơi (2% trận thắng, M2 Sói Xám…); Chợ trời (1.000–9.000 Xu). | đập trứng, mở rương | ✅ Đã đo  | đập được (500 Xu) (rơi ở quái cấp 1–250) |
| 10004 | Trứng Linh Điểu | 999 | Trứng đập ra 1 vật phẩm ngẫu nhiên: bấm Dùng ở túi (c2s/84), tốn 2.000 tiền khoá, cần 3 ô trống; server báo 'Đập … thành công, trừ …' và món ra vào ô trống. Tên trùng Thú cưng Linh Điểu (627), có thể trứng cho ra thú cưng đó [Đoán]. Đã đập thật được (nhật ký app 21/11). [Đo] | Chưa ghi được nguồn (nick có trong túi 21/11). | đập trứng, mở rương | ✅ Đã đo  | đập được (2.000 Xu) (rơi ở quái cấp 31–250) |
| 5 | Trứng Thần Ưng | 999 | Trứng đập ra 1 vật phẩm ngẫu nhiên: bấm Dùng ở túi (c2s/84), tốn 5.000 Xu, cần 3 ô trống; server báo 'Đập … thành công, trừ …' và món ra vào ô trống. Tên trùng Thú cưng Thần Ưng (628), có thể trứng cho ra thú cưng đó [Đoán]. [Mô tả game] | Chưa có nguồn trong repo. | đập trứng, mở rương | ✅ Đã đo  | đập được (5.000 Xu) |
| 6 | Trứng Phượng Hoàng | 999 | Trứng đập ra 1 vật phẩm ngẫu nhiên: bấm Dùng ở túi (c2s/84), tốn 15.000 Xu, cần 3 ô trống; server báo 'Đập … thành công, trừ …' và món ra vào ô trống. Tên trùng Thú cưng Phượng Hoàng (629), có thể trứng cho ra thú cưng đó [Đoán]. [Mô tả game] | Chưa có nguồn trong repo. | đập trứng, mở rương | 🟡 Đo một phần còn thiếu: Bảng quà | đập được (15.000 Xu) |
| 12 | Trứng Thần Long | 999 | Trứng đập ra 1 vật phẩm ngẫu nhiên: bấm Dùng ở túi (c2s/84), tốn 35.000 Xu, cần 3 ô trống; server báo 'Đập … thành công, trừ …' và món ra vào ô trống. Tên trùng Thú cưng Thần Long (630), có thể trứng cho ra thú cưng đó [Đoán]. [Mô tả game] | Chưa có nguồn trong repo. | đập trứng, mở rương | 🟡 Đo một phần còn thiếu: Bảng quà, nguồn | đập được (35.000 Xu) |
| 17 | Bình Huyết Linh (Đầy) | 999 | Bình đã làm đầy ở Bạch Hổ: mở (Dùng) để nhận Kim Thạch, Huyết Thạch và có cơ hội nhận Lông Vũ hoặc Vuốt Quỷ, nguyên liệu chế cánh. [Mô tả game] | Bình Huyết Linh (Rỗng) được làm đầy khi đánh Bạch Hổ với Băng Kiếm. | đập trứng, mở rương | 📝 Chỉ có mô tả còn thiếu: Quà | đập được (không phí) |
| 642 | Rương nguyên liệu hiếm | 999 | Rương mở ra ngẫu nhiên một Lông Vũ hoặc Vuốt Quỷ, mảnh hiếm để chế cánh. [Mô tả game] | Chưa có nguồn trong repo. | đập trứng, mở rương | 🟡 Đo một phần còn thiếu: Tỉ lệ, phí mở | đập được (không phí) |
| 720 | Lam Thiết Bảo Rương | 99 | Bảo rương mở ra ngẫu nhiên 1 trang bị +12 đúng hệ, đúng giới tính nhân vật; Cấp 51 đến 100 ra trang bị cấp 51, từ cấp 101 ra trang bị cấp 101. Cần cấp 51 để dùng (cấp mặc của món). [Mô tả game] | Chưa có nguồn trong repo. | đập trứng, mở rương | 🟡 Đo một phần còn thiếu: Tỉ lệ, phí mở | đập được (không phí, cần cấp 51, ra trang bị) |
| 721 | Tử Kim Bảo Rương | 99 | Bảo rương mở ra ngẫu nhiên 1 trang bị +14 đúng hệ, đúng giới tính nhân vật; ra trang bị cấp 101. Cần cấp 101 để dùng (cấp mặc của món). [Mô tả game] | Chưa có nguồn trong repo. | đập trứng, mở rương | 🟡 Đo một phần còn thiếu: Tỉ lệ, phí mở | đập được (không phí, cần cấp 101, ra trang bị) |
| 722 | Xích Long Bảo Rương | 99 | Bảo rương mở ra ngẫu nhiên 1 trang bị +16 đúng hệ, đúng giới tính nhân vật; ra trang bị cấp 101. Cần cấp 101 để dùng (cấp mặc của món). [Mô tả game] | Chưa có nguồn trong repo. | đập trứng, mở rương | 🟡 Đo một phần còn thiếu: Tỉ lệ, phí mở | đập được (không phí, cần cấp 101, ra trang bị) |
| 730 | Rương Đá Nâng Cấp | 99 | Rương mở ra ngẫu nhiên 1 đá cường hoá cấp 6, 7 hoặc 8 (dùng ở Pháp sư). [Mô tả game] | Chưa có nguồn trong repo (món mới bảng 32, game 1.1.0). | đập trứng, mở rương | 🟡 Đo một phần còn thiếu: Tỉ lệ, phí mở | đập được (không phí) |

## Tính năng chi tiết theo nhóm

Số đo và chữ đọc từ code cho các nhóm chưa có trên server (`tools/item-features.json`). Mỗi dòng: nhãn và bằng chứng. Nhãn [Code] là đọc tĩnh từ binary client 1.1.2.

### nhóm Cánh (393–398): Cánh Tiên / Cánh Quỷ cấp 1–3 (loại 4)

- **Dữ liệu bảng**: cả 6 món: cấp mặc 101, độ bền 300, chồng 1; graphic 130000 (Cánh Tiên 393–395), 130100 (Cánh Quỷ 396–398); asset captures/game-assets-137/130000.png, 130099.fx, 130100.png, 130199.fx [Mô tả game] (data/items.json id 393–398 (bảng 32))
- **Nguồn cánh cấp 2 / cấp 3**: Cánh cấp 2 = 'quà VIP 9', Cánh cấp 3 = 'quà VIP 10' (cả Tiên và Quỷ). Lưu ý: item-meanings.json ghi 398 là 'Quà VIP 11' là sai, mô tả món ghi VIP 10 [Mô tả game] (data/items.json desc 394, 395, 397, 398)
- **Công thức chế (chỉ ra cánh cấp 1)**: 1 Lông Vũ (→ Cánh Tiên) hoặc 1 Vuốt Quỷ (→ Cánh Quỷ) + 100 Kim Thạch + 100 Huyết Thạch, mỗi loại đủ số trong một ô; 50% thành công; thất bại mất 1 mảnh + 50 Kim Thạch + 50 Huyết Thạch; không tốn Xu. Pháp sư → 3 Chế tạo → 0 Chế tạo cánh, cửa sổ s2c/99 key 'abcd1006', 3 ô [Cẩm nang] (cam-nang.json 'Trang bị/Chế cánh'; lời cửa sổ trong captures/n2-2026-11-01/probe-2.jsonl; desc món 13, 14; docs/app/events/16-upgrade.md#chế-tạo. Chưa ai chế thật)
- **Không có công thức cho cấp 2 / cấp 3**: Cửa sổ Chế tạo cánh chỉ ghi 'Cánh Tiên (Lông Vũ) hoặc Cánh Quỷ (Vuốt Quỷ)'; không có dòng nâng cánh cấp 1 → 2 → 3 [Đo] (lời s2c/99 abcd1006 (n2 probe-2))
- **Cản đòn trong trận**: chỉ đỡ đòn thường (kỹ năng tấn công 'luôn trúng và không bị đỡ đòn'); mã chỉ số 12 '#% cản đòn' có trong bảng it0; con số % của từng cánh: chưa tìm thấy [Cẩm nang] (cam-nang 'Chế cánh', 'Kỹ năng trong trận'; data/items.json stats 12)
- **Hồi sinh trong trận**: tối đa 1 lần mỗi trận, sống lại với 30% máu; mã chỉ số 13 '#% hồi sinh' có trong it0 (có thể là % cơ hội hay % máu: chưa rõ); số trên từng cánh: chưa tìm thấy [Cẩm nang] (cam-nang 'Chế cánh'; data/items.json stats 13)
- **Client có hiệu ứng đỡ đòn / hồi sinh**: chuỗi native 'Đỡ đòn' (pool 0x8126), 'Hồi sinh' (0x11687, sqnc.a3 hiện chữ trên người); ảnh txt_block 87×29, txt_revive 98×33; âm atk_block, atk_revive [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so bảng chuỗi; docs/app/battle-screen.md dòng 39, 92, 226)
- **Chỉ số cộng của cánh (tấn công, sinh lực…)**: ảnh cánh game gốc (người dùng gửi 05/12: Cánh Tiên +10 hai cái, Cánh Quỷ +11, +12): món nào cũng 3 dòng trong 6 loại + sinh lực, + sức tấn công, + hấp thu sát thương, + đánh xuyên giáp, + cản đòn, + hồi sinh; tổng 3 dòng 37, 34, 41, 45; dòng lớn 15–19%, dòng nhỏ 5–10%. Khoảng gốc, bước mỗi cấp và trần trên server là project đặt cho khớp ảnh ([gear.wing]) [Đo] (4 ảnh chụp game gốc (05/12); docs/rules/items.md#cánh)
- **Cường hoá**: tới +16 (cùng trần với đồ bậc 101); chuyển hoá được (ô nguồn nhận Cánh); tự sửa đồ có ô 'Cánh' (bit 4 của com.mh.a.sqo) [Cẩm nang] (cam-nang 'Trang bị 6 bậc', 'Chuyển hoá trang bị'; docs/app/hud-windows.md dòng 123)
- **Bay trên bản đồ**: sqcc.b() (0x8ccd50) đặt ak = true khi một món đang mặc có loại 4; khi bay bấm lên/xuống để bay (sqlp.d), không rơi [Code] (docs/app/events/06-map-mobs.md dòng 420; docs/app/code-sources.md dòng 975)

### 423: Thú cưng Slime

- **Chỉ số open beta (21–24/11)**: 2% sinh lực, 1% hấp thu sát thương (2 nick; một con 3% / 2%). Chỉ số cố định 10–19 ở các dòng dưới là bản alpha (trước 03/11). [Đo] (header gear trước trận, cllt.db của app desktop (ô 5))
- **Dòng chỉ số**: đúng 1 dòng thể lực, giá trị 10–19 (n = 53 tin Chợ trời: 10×5, 11×8, 12×6, 13×7, 14×6, 15×6, 16×7, 17×2, 18×5, 19×1); một con trong túi +16 thể lực [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing; túi s2c/42 trong captures/np1-2026-11-01/19-complete-trace.jsonl)
- **Thuộc tính khác**: độ bền -1, phẩm chất 0, hệ 0xff, chồng 1, mô tả 'Vật phẩm sự kiện', graphic 9302 (pet_9302.pet kiểu 'walk', 400×191) [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing; data/items.json 423; captures/game-assets-137/pet_9302.pet)
- **Giá Chợ trời 01/11**: 1.000 – 5.000.000 Xu, trung vị 80.000 (n = 53) [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing)

### 424: Thú cưng Chồn nhỏ

- **Chỉ số open beta (21–24/11)**: 2% sức tấn công, 1% đánh xuyên giáp (3 nick); con +8 có thêm 3% sinh lực, 9% sát thương kỹ năng lên quái, 3% kinh nghiệm, 6% sức tấn công, 3% sát thương đánh thường lên quái. Chỉ số cố định 10–19 ở các dòng dưới là bản alpha (trước 03/11). [Đo] (header gear trước trận, cllt.db của app desktop (ô 5))
- **Dòng chỉ số**: 1 dòng cường lực, 10–19 (n = 36 tin Chợ trời; thêm 1 con đang mặc +19 trong s2c/9) [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing; captures/b6-2026-11-01/b6-far.jsonl s2c/9)
- **Thuộc tính khác**: độ bền -1, phẩm chất 0, hệ 0xff; graphic 9300 (pet_9300.pet kiểu 'walk', 289×451); idle gap 75–200, ngủ sau 500 (đơn vị theo file) [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing; captures/game-assets-137/pet_9300.pet)

### 425: Thú cưng Dơi nhỏ

- **Chỉ số open beta (21–24/11)**: 2% chí mạng, 1% cản đòn (3 nick). Chỉ số cố định 10–19 ở các dòng dưới là bản alpha (trước 03/11). [Đo] (header gear trước trận, cllt.db của app desktop (ô 5))
- **Dòng chỉ số**: 1 dòng thân pháp, 10–16 (n = 18 tin Chợ trời) [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing)
- **Thuộc tính khác**: độ bền -1, phẩm chất 0; graphic 9301 (pet_9301.pet kiểu 'fly', bay theo) [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing; captures/game-assets-137/pet_9301.pet)

### 426: Ngừng dùng (một loại Thú cưng Slime ở bảng 18)

- **Dòng chỉ số**: 1 dòng nội lực, 10–18 (n = 32 tin Chợ trời 01/11); 1 con trong túi +19 nội lực [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing; captures/b6-2026-11-01/b6-far.jsonl s2c/42)
- **Quy luật chung 4 thú cũ**: mỗi loài 1 chỉ số cố định (Slime thể lực, Chồn nhỏ cường lực, Dơi nhỏ thân pháp, 426 nội lực), giá trị ngẫu nhiên khoảng 10–19; tổng 139 tin [Đo] (captures/ct1-2026-11-01/scan-1.jsonl, s2c/1192 (Chợ trời, 01/11), đọc theo src/protocol/market.ts marketListing)

### 627–630: Thú cưng Linh Điểu, Thần Ưng, Phượng Hoàng, Thần Long

- **Mô tả**: 'Thú cưng đồng hành, tăng sức tấn công và sinh lực'; graphic -1 (chưa có hình), e 0 [Mô tả game] (data/items.json 627–630)
- **Số tấn công / sinh lực**: chưa tìm thấy (không bản ghi nào trong captures) [Đo] (scanrec.py)
- **Trứng có nở ra thú không**: 0/121 lần đập Trứng Linh Điểu ra Thú cưng Linh Điểu; 0/2 lần Trứng Thần Ưng ra Thú cưng Thần Ưng; Phượng Hoàng, Thần Long chưa đập [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)

### 399–401: Huyết Châu

- **Dữ liệu bảng**: loại 5, cấp mặc 101, độ bền 300 (giống cánh), không mô tả, graphic -1 [Mô tả game] (data/items.json 399–401)
- **Công dụng, chỉ số**: chưa tìm thấy: không có chuỗi 'Huyết Châu' trong client 1.1.2 (Java và libgdx-flashds.so), không có bản ghi trong captures [Code] (tìm byte UTF-8 trong captures/apk-1.1.2-vc9/lib/libgdx-flashds.so và jadx)

### 717–719: Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù

- **Dữ liệu bảng**: 717 chồng 999 'Dùng ở Pháp Sư để Khai Linh linh thú'; 718 chồng 99 'Xoá các dòng Khai Linh của linh thú'; 719 chồng 99 'Giữ lại dòng Khai Linh khi Tẩy Linh' [Mô tả game] (data/items.json 717–719)
- **Cửa sổ Khai Linh ở client**: chưa có: không chuỗi 'Khai Linh', 'Tẩy Linh', 'Định Linh', 'Phóng sinh', 'linh thú' trong client 1.1.2 và 1.2.0 (bản mới nhất trên Google Play 04/12, Java + bảng chuỗi native); cửa sổ nếu có do server gửi, chỉ đo được bằng bot; menu Pháp sư đo 01/11 chỉ có Nâng cấp, Luyện đá, Tách đá, Chế tạo [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so; captures/apk-1.2.0-vc10; captures/o1-2026-11-01/probe-10.jsonl s2c/57)
- **Luật Khai Linh**: Khai Linh Đan nâng thú +1 (tối đa +8), mỗi cấp +3% (thú Thường) một chỉ số ngẫu nhiên, trùng thì cộng dồn (ba con +8 đều 24%); Tẩy Linh Phù đưa thú về +0 [Đo ảnh 1.2.0 04/12, người dùng]. Project đặt: số ô, lời cửa sổ, % của phẩm chất khác, Phóng sinh trả 1 Khai Linh Đan mỗi cấp; Định Linh Phù chưa dùng [Đo] (docs/rules/smith.md#linh-thú; ảnh thú +8 của người dùng 04/12)

### nhóm Danh hiệu (loại 7): Danh hiệu: 427–431, 631–641, 646–669, 723–726 (44 món, có 431 ngừng dùng)

- **Có cộng chỉ số không**: chưa tìm thấy chỉ số nào: bản ghi Sổ danh hiệu com.mh.ae.sqb chỉ có (mã vật phẩm, nhóm, đã có, hạn ms, cách lấy), không có trường chỉ số; không capture nào có bản ghi vật phẩm danh hiệu; mô tả 44 món không nhắc chỉ số [Code] (docs/app/hud-windows.md dòng 151; docs/app/code-sources.md dòng 3184; scanrec.py)
- **Thời hạn**: Bá Chủ / Hào Kiệt (646–669): 7 ngày, phát lại mỗi tuần còn giữ châu; Vô địch / Á quân / Hạng ba Đấu trường (723–725): 7 ngày; Võ sĩ Lôi Đài (726): 30 ngày từ lúc mua; còn lại không ghi hạn. Sổ lưu hạn bằng ms, 0 = vĩnh viễn [Mô tả game] (data/items.json desc; com.mh.ae.sqb)
- **Hình**: sheet vfx/battle 9260–9291 cho 427–430, 646–669, 723–726 (asset có trong game-assets-137); 631–641 (VIP 1–10, mùa Bảo Điển 2) graphic -1 nên chưa có hình; 431 graphic 8 [Mô tả game] (data/items.json graphic; captures/game-assets-137/9260…9291.png/.fx)
- **Điều kiện Đấu trường (nguồn 723–725)**: 'Đạt cấp 30 để báo danh Đấu trường', '3 trận / ngày nhận thưởng' [Code] (jadx com/mh/t/sqb.java f11776m, f11779p)
- **VIP / Bảo Điển**: 631–640 'dành cho VIP n'; 641 = phần thưởng cấp 30 của Bảo Điển Cao Cấp mùa 2 [Mô tả game] (data/items.json)

### Tranh hùng 12 châu (đi kèm Bá Chủ / Hào Kiệt): Quyền lợi giữ châu (một tuần), chữ trong client

- **Cấp map của 12 châu (int[] f7183m)**: Hồng Giang 20, Cửu Phong 30, Lạc Cốc 40, Bạch Nham 50, Phong Nguyên 60, Tiên Cốc 70, Tam Khê 80, Huyền Hồ 90, Nguyệt Đàm 100, Tân Trạch 110, Lam Lĩnh 120, Cổ Phong 130 (khớp cấp vào thành của world map: Hồng Giang 20, Lam Lĩnh 120, Cổ Phong 130) [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so special_clinit_731_260 @0x21d3c28 (SetIntArrayRegion 0x14…0x82); docs/app/hud-windows.md dòng 505–511)
- **Quyền lợi riêng từng châu (String[] f7184n, '- Riêng châu: ')**: Hồng Giang +4% tiền khoá nhặt được; Cửu Phong +1 lượt Tiễu phỉ mỗi tuần; Lạc Cốc +4% tiền khoá; Bạch Nham Đá rơi 25% (thường 20%); Phong Nguyên +6% tiền khoá; Tiên Cốc Đá rơi 30%; Tam Khê +1 lượt Tiễu phỉ; Huyền Hồ Đá rơi 30%; Nguyệt Đàm +8% tiền khoá; Tân Trạch +8% tiền khoá; Lam Lĩnh +1 lượt Tiễu phỉ và +1 lượt Phỉ tướng mỗi tuần (sứ quân cấp 3 trở lên); Cổ Phong Đá rơi 35% (thường 20%) [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so clinit 731 @0x21d4d28–0x21d51cc (SetObjectArrayElement chỉ số 1–12 lấy chuỗi bảng 71–78 của com.mh.ad.sqc); strref.py table com_mh_ad_sqc_731)
- **Quyền lợi chung**: 'Chủ soái nhận 1 Trứng Phượng Hoàng'; 'Thuế châu vào quỹ: ' + '10.000 + 1.000 x cấp map Xu' + ' và 1.000 Thanh thế' [Code] (bảng chuỗi com.mh.ad.sqc (chỉ số 9–12))
- **Điều kiện, lịch**: 'Dành cho thành viên ở sứ quân từ 3 ngày, từ trước giờ chốt danh sách'; 'Khởi binh từ thứ Hai đến thứ Bảy. Công thành Chủ nhật 19:00 đến 21:00.'; 'Chỉ Chủ soái mới khởi binh được' [Code] (jadx com/mh/ad/sqc.java f7180j; bảng chuỗi com.mh.ad.sqc)
- **Quyền lợi gắn với danh hiệu hay với việc giữ châu**: chữ client gọi là 'Quyền lợi giữ châu'; không có dòng nào nói danh hiệu Bá Chủ/Hào Kiệt tự cộng chỉ số [Suy luận] (như trên)

### 3: Trứng Gà

- **Phí, điều kiện**: 500 tiền khoá mỗi quả (1.320/1.320 lần 'trừ 500 tiền khoá'); thiếu ô: server 'Cần ít nhất 3 ô trống trong hành trang để đập trứng'; thiếu tiền: client 'Bạn không đủ tiền khoá để đập trứng' [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB; jadx chuỗi Java)
- **Bảng quà và tỉ lệ (n = 1.320, 31/10–23/11, nhiều nick)**: tiền khoá 61,4% (250–434, trung bình 327); 1 Búa Sửa Chữa 17,0%; 1 Kim Đan Dược 5,5%; 1 Hoàn Linh Dược 5,5%; 1 Đá cấp 3 5,0%; 1 Kim Thạch 2,8%; 1 Băng Tâm 0,9%; 1 Huyết Thạch 0,8%; 1 Trứng Linh Điểu 0,8%; 2 Búa / 2 Hoàn Linh / 2 Kim Đan mỗi loại 0,1% (1 lần). Mỗi lần đập ra đúng 1 phần [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)

### 4: Trứng Linh Điểu

- **Phí**: 2.000 tiền khoá (121/121 lần) [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)
- **Bảng quà và tỉ lệ (n = 121, 21–23/11)**: tiền khoá 56,2% (1.302–2.195, trung bình 1.746); 4 Búa Sửa Chữa 10,7%; 3 Búa 8,3%; 2 Hoàn Linh Dược 6,6%; 3 Hoàn Linh Dược 5,0%; 1 Đá cấp 4 3,3%; 3 Kim Đan Dược 3,3%; 2 Kim Đan Dược 3,3%; 2 Kim Thạch 1,7%; 1 Kim Thạch 0,8%; 1 Băng Tâm 0,8%. Không ra Thú cưng Linh Điểu [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)
- **Nguồn**: ra từ Trứng Gà 0,8% [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)

### 5: Trứng Thần Ưng

- **Phí**: 5.000 Xu (2/2 lần 'trừ 5.000 Xu') [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)
- **Quà**: 2/2 lần ra 1 Đá cấp 6 (mẫu quá nhỏ cho tỉ lệ) [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)

### 6: Trứng Phượng Hoàng

- **Phí**: 15.000 Xu, cần 3 ô trống; thiếu Xu thì client hỏi 'Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không' [Mô tả game] (data/items.json 6; chuỗi Java)
- **Nguồn**: Chủ soái sứ quân giữ châu nhận 1 Trứng Phượng Hoàng (Quyền lợi giữ châu) [Code] (bảng chuỗi com.mh.ad.sqc)
- **Bảng quà**: chưa tìm thấy (chưa đập) [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)
- **Trên server**: mở được (OpenItem hay UseItem), 15.000 Xu: 1–2 Đá cấp 6 70%, 1 Đá cấp 7 25%, 1 Đá cấp 8 5% [project đặt] (docs/rules/open.md#project-đặt; data/world.toml [[open]])

### 12: Trứng Thần Long

- **Phí**: 35.000 Xu, cần 3 ô trống [Mô tả game] (data/items.json 12)
- **Bảng quà, nguồn**: chưa tìm thấy [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)
- **Trên server**: mở được, 35.000 Xu: 1–2 Đá cấp 7 70%, 1 Đá cấp 8 30% [project đặt] (docs/rules/open.md#project-đặt; data/world.toml [[open]])

### 17: Bình Huyết Linh (Đầy)

- **Quà**: 'Mở ra nhận Kim Thạch, Huyết Thạch và có cơ hội nhận Lông Vũ hoặc Vuốt Quỷ'; số lượng và tỉ lệ: chưa tìm thấy (không log mở bình nào) [Mô tả game] (data/items.json 17; logs không có)
- **Trên server**: mở được, phí 0: 5–10 Kim Thạch 45%, 5–10 Huyết Thạch 45%, 1 Lông Vũ 5%, 1 Vuốt Quỷ 5%; một phần quà mỗi lần như mọi trứng đã đo (mô tả game kể nhiều món) [project đặt] (docs/rules/open.md#project-đặt; data/world.toml [[open]])

### 16: Bình Huyết Linh (Rỗng)

- **Làm đầy**: mặc Băng Kiếm + mang bình khi đánh Bạch Hổ, đủ sát thương; tối đa 3 bình mỗi lần boss; không mặc Băng Kiếm: server 'Cần mặc Băng Kiếm để làm đầy Bình Huyết Linh' (21 lần trong log) [Đo] (data/items.json 16; captures/f3-2026-11-23/data/cllt.db logs)
- **Ngưỡng sát thương**: chưa tìm thấy [Đo] (docs/app/events/17-bach-ho.md dòng 185)

### 642, 720–722, 730: Rương nguyên liệu hiếm, Lam Thiết / Tử Kim / Xích Long Bảo Rương, Rương Đá Nâng Cấp

- **Dữ liệu bảng**: 642 chồng 999 (1 Lông Vũ hoặc Vuốt Quỷ); 720 cấp 51 chồng 99 (trang bị +12, cấp 51–100 ra đồ 51, từ 101 ra đồ 101); 721, 722 cấp 101 chồng 99 (đồ 101 +14 / +16); 730 cấp 0 chồng 99 (Đá cấp 6, 7 hoặc 8); tất cả 'đúng hệ, đúng giới' với 720–722 [Mô tả game] (data/items.json)
- **Tỉ lệ, phí mở**: chưa tìm thấy (không log, không capture mở rương) [Đo] (logs, captures)
- **Trên server**: mở được, phí 0: 642 Lông Vũ / Vuốt Quỷ 50 : 50; 730 Đá cấp 6 / 7 / 8 70 : 25 : 5; 720–722 một trang bị đúng giới tính, hệ nhân vật, +12 / +14 / +16, phẩm chất Hiếm, bốc đều trong danh sách món của [[open]] (720: đồ cấp 51 cho nhân vật 51–100, đồ cấp 101 từ 101), cần cấp 51 / 101 / 101 ("Cần đạt cấp 51 mới mở được Lam Thiết Bảo Rương") [project đặt] (docs/rules/open.md#project-đặt; data/world.toml [[open]])

### Chế tạo trang bị (Pháp sư): Chế tạo trang bị Bậc I–III

- **Công thức**: mỗi món 24 + 24 viên nguyên liệu cùng bậc: Nón = Da + Linh Thạch, Áo = Da + Gỗ, Vũ khí = Quặng + Gỗ, Nhẫn = Quặng + Linh Thạch; phí 2.400 Xu (Bậc I, cấp 21), 26.500 Xu (Bậc II, cấp 51), 90.000 Xu (Bậc III, cấp 101); server lấy đúng 24 dù client gửi cả chồng [Đo] (docs/app/events/16-upgrade.md#chế-tạo (menu J3, chế thật O1))
- **Tỉ lệ thành công Bậc I**: 33/33 lần thành công (Nón 19, Vũ khí 9, Áo 4, Nhẫn 1), không lần nào thất bại [Đo] (logs 'Bắt đầu: Chế tạo …' → 'Chế tạo thành công' trong app/cllt.db (4) và captures/f3-2026-11-23/data/cllt.db (29))
- **Món ra ở Bậc I**: Nón: Nón Hào Kiệt 6, Búi Tóc 5, Nón Tiên Phong 5, Tử Kim Quan 3; Vũ khí: Lam Dù 3, Cự Chùy 2, Vũ Phiến 2, Thiết Côn 2; Áo: Áo Da Thú 2, Áo Chiến 1, Áo Thiếu Nữ 1; Nhẫn: Nhẫn Đại Hiệp 1, Nhẫn Thái Cực 1 (O1, +12 sức tấn công, +20 thể lực, hệ Lôi, Quý). Món chế ra chưa khoá [Đo] (logs 'đã chế tạo …'; 16-upgrade.md O1)
- **Bậc II, III**: chưa chế thật (nick cấp thấp bị 'Cần đạt cấp 51/101 mới chế tạo được …'); tỉ lệ, món ra: chưa tìm thấy [Đo] (16-upgrade.md)
- **Nguyên liệu Bậc 4–6**: mô tả 'bậc cao (chưa mở)', không có công thức [Mô tả game] (data/items.json 595–597, 601–603, 607–609, 613–615)

### 292: Băng Kiếm

- **Dữ liệu bảng**: vũ khí hệ Lôi (elementBits 2), cấp mặc 51, độ bền 60, graphic 83200, gender 2 [Mô tả game] (data/items.json 292)
- **Công thức**: 20 Băng Tâm + 30 Kim Thạch + 30 Huyết Thạch, 100%, mỗi loại đủ trong một ô, mặc vào thì khoá giao dịch (cửa sổ abcd1007); thiếu: 'Cần 20 Băng Tâm, 30 Kim Thạch và 30 Huyết Thạch' [Đo] (16-upgrade.md dòng 107, 120)
- **Chỉ số**: chưa tìm thấy (chưa chế, không bản ghi) [Đo] (item-stats-observed.json không có 292)

### Đổi Băng Tâm: Pháp sư → 3 Chế tạo → 3 Đổi Băng Tâm lấy bình rỗng

- **Tỉ giá**: 8 Băng Tâm = 1 Bình Huyết Linh (Rỗng), bình ra đã khoá; Đổi 1 / 5 / hết; không tốn Xu [Đo] (16-upgrade.md (J3, O1))

### 9, 10, 21 (nguồn thêm): Kim Thạch, Huyết Thạch, Băng Tâm

- **Nguồn ngoài Bạch Hổ / Bình**: Trứng Gà: Kim Thạch 2,8%, Băng Tâm 0,9%, Huyết Thạch 0,8% (1 viên); Trứng Linh Điểu: Kim Thạch 1–2 viên 2,5%, Băng Tâm 0,8%. Mô tả món 9, 10 chỉ ghi 'Bình Huyết Linh và phần thưởng Bạch Hổ' [Đo] (app/cllt.db + captures/f3-2026-11-23/data/cllt.db, bảng logs: dòng "Bạn vừa nhận được …" ngay trước "Đập … thành công" của cùng nick (1.443/1.443 cặp cách nhau ≤ 200 ms), bỏ trùng giữa hai DB)
- **Bán ở NPC**: Băng Tâm 500 Xu (Dược phẩm, ô 487); Kim Thạch, Huyết Thạch không cửa hàng nào [Đo] (docs/app/events/15-shops.md)

### 432, 433, 619–621: Túi vải cấp 1–5

- **Hiệu quả**: +6 ô mỗi túi; cấp 3, 4, 5 phải dùng sau cấp trước; cấp 5 dùng nhiều lần tới tối đa 90 ô; chồng 999 [Mô tả game] (data/items.json)
- **Giá**: open beta: cấp 1, 2, 4: 10 Kim (ô 307, 403, 569), cấp 5: 20 Kim (ô 570) ở Cửa hàng [Kim], game gốc không bán cấp 3; bản alpha: cấp 1: 10, cấp 2: 12 Kim [Đo] (s2c/1190 Cửa hàng [Kim], nick cấp 121 30/11; docs/app/events/15-shops.md dòng 201–202)
- **Mua ô bằng Kim (đường khác)**: client có hộp 'Mua Ô Trống': 'Bạn có chắc muốn mua thêm ô trống rương đồ không? Phí mua 1 ô trống là … Kim' (com.mh.sqhe); số Kim không là hằng trong code, chưa tìm thấy [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so bảng chuỗi com_mh_sqhe_179 chỉ số 50, 60, 63)
- **Túi lúc đầu**: một nick có 54 ô (J3); docs 1.1.1 ghi mặc định 42 [Đo] (16-upgrade.md#túi-đầy)
- **Trên server**: dùng được (c2s UseItem, ngoài trận): sức chứa lưu theo nhân vật (42 + ô mở thêm, migration 0022), cấp 1–4 mỗi cấp một lần theo thứ tự (cấp k khi túi đúng 42 + 6 × (k − 1) ô), cấp 5 dùng lại tới 90; câu báo và luật cấp 1–4 chỉ dùng một lần do project đặt; bán ở Cửa hàng [Kim] theo giá open beta, thêm cấp 3 giá 10 Kim ở ô 567 (03/12: người dùng chọn bán vì game gốc không có nguồn cấp 3 đã thấy) [project đặt] (docs/rules/items.md#túi-vải)

### 47, 645: Tẩy Tủy Đan, Tẩy Kinh Đan

- **Hiệu quả**: 47: đặt lại toàn bộ điểm cường lực, nội lực, thân pháp, thể lực đã cộng; 645: đưa mọi kỹ năng về cấp 0, trả lại toàn bộ điểm kỹ năng [Cẩm nang] (cam-nang 'Chỉ số', 'Kỹ năng'; data/items.json)
- **Giá**: 30 Kim mỗi viên (ô 305, ô 488) [Đo] (15-shops.md)
- **Có trả cả 1 Thể Lực tự động mỗi cấp không**: chưa tìm thấy (chưa dùng thật) [Đo] (—)
- **Trên server**: dùng được (c2s UseItem, ngoài trận): 47 trả mọi điểm đã cộng về điểm tiềm năng, giữ Thể Lực tự cộng theo cấp; 645 xoá mọi kỹ năng đã học, trả đủ điểm đã tốn cho từng cấp; không có gì để trả thì từ chối, không mất món; câu báo do project đặt; bán ở Cửa hàng [Kim] 30 Kim [project đặt] (docs/rules/characters.md#tẩy-điểm)

### 727–729: Bùa Tự Động 1 / 8 / 24 giờ

- **Hiệu quả**: 727: +1 giờ tự động đánh quái, cộng dồn không giới hạn, giờ chỉ trôi khi đang bật; chồng 99. 728, 729: 'Đã ngừng dùng, thay bằng Bùa Tự Động 1 giờ' [Mô tả game] (data/items.json)
- **Giờ miễn phí**: cửa sổ Tự động có dòng 'Miễn phí hôm nay: a / b (đặt lại lúc 0:00)', 'Hôm nay đã hết giờ tự động', 'Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ.', 'Đạt cấp n để dùng tự động.'; số a/b và n do server gửi, chưa tìm thấy [Code] (jadx com/mh/a/sqf.java; bảng chuỗi native; docs/app/hud-windows.md dòng 118)
- **Giá**: chỉ biết bán ở cửa hàng Kim ('Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Kim.'); số Kim chưa tìm thấy [Code] (com.mh.a.sqf f6817e)

### 625, 626: Thẻ tuần, Thẻ tháng

- **Hiệu quả**: kích hoạt thẻ, mỗi ngày nhận quà trong 7 / 30 ngày; chồng 999 [Mô tả game] (data/items.json)
- **Quà mỗi ngày, cách nhận**: chưa tìm thấy: client 1.1.2 không có chuỗi 'Thẻ tuần'/'Thẻ tháng' [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so + jadx)

### 716: Lệnh bài Lôi Đài

- **Là tiền của Cửa hàng Lôi Đài**: com.mh.s.sqv.f8697a = 716 (mã tiền), chồng 9.999; cửa hàng có giới hạn lượt mua theo tuần: 'Đã hết lượt mua tuần này', 'Làm mới lượt mua: sáng thứ Hai', 'Hết' [Code] (jadx com/mh/s/sqv.java)
- **Dữ liệu mẫu của client (cờ debug f3584a = false, 'Mẫu Lôi Đài: 8 món, Bình Huyết Linh hết lượt')**: 8 dòng int[3]: {413 Đá cấp 3, 2, 10}, {414 Đá cấp 4, 4, 6}, {415 Đá cấp 5, 8, 3}, {21 Băng Tâm, 2, 10}, {16 Bình Huyết Linh (Rỗng), 3, 3}, {9 Kim Thạch, 3, 5}, {10 Huyết Thạch, 5, 3}, {7 Tăng Kinh Nghiệm, 10, 1}. Là dữ liệu mẫu để vẽ thử, không phải bảng giá thật; nghĩa cột 2, 3 (giá Lệnh bài? lượt/tuần?) chưa rõ [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so com.g.e.sql special_clinit_983_30 @0x2849574)
- **Nguồn lệnh bài**: chưa tìm thấy (Cẩm nang: Sảnh Lôi Đài 'không cược, không thưởng'; Đấu trường '3 trận / ngày nhận thưởng' có thể là nguồn) [Suy luận] (cam-nang 'Lôi đài'; com/mh/t/sqb.java)

### 18–20: Hỏa / Lôi / Thủy Linh Châu

- **Hiệu quả**: 'Nguyên liệu đổi hệ trang bị' (chồng 999) [Mô tả game] (data/items.json)
- **Đổi hệ ở đâu, luật**: Pháp sư → Trang bị → Đổi hệ trang bị (cửa sổ 2 ô: 1 trang bị và Linh Châu); bậc 1, 21: 1 viên, bậc 51: 3 viên, bậc 101: 10 viên. Hệ mới theo loại Linh Châu, 100%, không tốn Xu là project đặt (CR1 chưa đổi thật lần nào) [Đo] (captures/cr1-2026-12-03 (abcd1005); docs/rules/smith.md#đổi-hệ-trang-bị)

### 8, 11: Bùa May Mắn, Bùa Bảo Hộ

- **Hiệu quả theo mô tả**: 8: +5% tỉ lệ thành công khi đập đồ; 11: đập thất bại không mất đồ, tối đa tụt 2 cấp [Mô tả game] (data/items.json)
- **Còn dùng được không**: chưa tìm thấy: không có trong cửa hàng, Chợ trời CT1, túi nào; client không có chuỗi riêng [Đo] (15-shops.md; CT1)

### 35–38: Bùa bảo vệ sơ / trung / cao / siêu cấp (đối chiếu)

- **Giá**: 10 / 45 / 150 / 350 Kim [Đo] (15-shops.md)

### 15, 22–34: Vật phẩm sự kiện (Bí Ngô, Hộp Quà Noel, Tất Noel Đỏ/Xanh, Bao Lì Xì, Dừa, Sung, Xoài, Đu Đủ, Mãng Cầu, Mâm Ngũ Quả, Bùa Xanh, Hộp Quà Ác Ma, Ấn Rồng)

- **Mô tả**: tất cả chỉ ghi 'Vật phẩm sự kiện', chồng 999 [Mô tả game] (data/items.json)
- **Đổi gì, ở đâu**: chưa tìm thấy: client 1.1.2 chỉ có sự kiện 'Lật hình may mắn' (nút Sự kiện); không chuỗi Noel, Lì Xì, Ngũ Quả, Bí Ngô, Ác Ma, Ấn Rồng trong Java hay native; Cẩm nang chỉ nói Lật hình [Code] (captures/apk-1.1.2-vc9/lib/libgdx-flashds.so; cam-nang 'Sự kiện')

### 402 (Luyện Ngục Tầng 2): Nhẫn Luyện Ngục Tầng 2

- **Chỉ số**: 100 sinh lực (1 dòng) [Đo] (header gear trước trận, cllt.db của app desktop)

### 731, 732: Ẩn Binh Phù (7 ngày / 30 ngày), bảng it1 bản 33

- **Công dụng**: trong 7 / 30 ngày kể từ lúc dùng không nhận kinh nghiệm khi đánh (tính cả lúc không đăng nhập), dùng thêm thì cộng dồn, không huỷ sớm [Mô tả game] (data/items.json bản 33 (kéo từ điện thoại 30/11))
- **Giá**: 15 Kim (7 ngày), 50 Kim (30 ngày) ở Cửa hàng [Kim] [Đo] (s2c/1190 Cửa hàng [Kim], nick cấp 121 30/11)

### Cửa hàng [Kim] (30/11): 23 dòng hàng, giá Kim

- **Giá**: Tăng Kinh Nghiệm 7; Tẩy Tủy Đan 30; Tẩy Kinh Đan 30; Khai Linh Đan 30; Tẩy Linh Phù 50; Bùa Tự Động 1 giờ 1; Ẩn Binh Phù 7 ngày 15, 30 ngày 50; Bùa bảo vệ sơ / trung / cao / siêu cấp 10 / 45 / 75 / 250; Vé may mắn 5; Túi vải cấp 1, 2, 4: 10; cấp 5: 20 (cấp 3 không bán); Chuyển hoá sơ / trung / cao cấp 30 / 75 / 250; Hỏa / Lôi / Thủy Linh Châu 30 [Đo] (s2c/1190 Cửa hàng [Kim], nick cấp 121 30/11 (chỉ mở xem))

## Món ngừng dùng

Game gốc đánh dấu "Ngừng dùng" trong tên hay mô tả; server không khai các món này.

- **Nón** (128): 49 Ngừng dùng, 52 Ngừng dùng, 53 Ngừng dùng, 55 Ngừng dùng, 56 Ngừng dùng, 57 Ngừng dùng, 58 Ngừng dùng, 61 Ngừng dùng, 62 Ngừng dùng, 64 Ngừng dùng, 65 Ngừng dùng, 66 Ngừng dùng, 67 Ngừng dùng, 70 Ngừng dùng, 71 Ngừng dùng, 73 Ngừng dùng, 74 Ngừng dùng, 76 Ngừng dùng, 77 Ngừng dùng, 79 Ngừng dùng, 80 Ngừng dùng, 81 Ngừng dùng, 82 Ngừng dùng, 83 Ngừng dùng, 85 Ngừng dùng, 86 Ngừng dùng, 88 Ngừng dùng, 89 Ngừng dùng, 91 Ngừng dùng, 92 Ngừng dùng, 94 Ngừng dùng, 95 Ngừng dùng, 96 Ngừng dùng, 97 Ngừng dùng, 98 Ngừng dùng, 100 Ngừng dùng, 101 Ngừng dùng, 102 Ngừng dùng, 103 Ngừng dùng, 106 Ngừng dùng, 107 Ngừng dùng, 108 Ngừng dùng, 109 Ngừng dùng, 112 Ngừng dùng, 113 Ngừng dùng, 115 Ngừng dùng, 116 Ngừng dùng, 117 Ngừng dùng, 118 Ngừng dùng, 121 Ngừng dùng, 122 Ngừng dùng, 124 Ngừng dùng, 125 Ngừng dùng, 126 Ngừng dùng, 128 Ngừng dùng, 129 Ngừng dùng, 131 Ngừng dùng, 132 Ngừng dùng, 133 Ngừng dùng, 134 Ngừng dùng, 136 Ngừng dùng, 137 Ngừng dùng, 139 Ngừng dùng, 140 Ngừng dùng, 142 Ngừng dùng, 143 Ngừng dùng, 145 Ngừng dùng, 146 Ngừng dùng, 434 Ngừng dùng, 435 Ngừng dùng, 436 Ngừng dùng, 437 Ngừng dùng, 438 Ngừng dùng, 439 Ngừng dùng, 440 Ngừng dùng, 441 Ngừng dùng, 442 Ngừng dùng, 443 Ngừng dùng, 444 Ngừng dùng, 445 Ngừng dùng, 446 Ngừng dùng, 447 Ngừng dùng, 448 Ngừng dùng, 449 Ngừng dùng, 450 Ngừng dùng, 451 Ngừng dùng, 452 Ngừng dùng, 453 Ngừng dùng, 454 Ngừng dùng, 455 Ngừng dùng, 456 Ngừng dùng, 457 Ngừng dùng, 458 Ngừng dùng, 459 Ngừng dùng, 460 Ngừng dùng, 461 Ngừng dùng, 462 Ngừng dùng, 463 Ngừng dùng, 464 Ngừng dùng, 465 Ngừng dùng, 466 Ngừng dùng, 467 Ngừng dùng, 468 Ngừng dùng, 469 Ngừng dùng, 470 Ngừng dùng, 471 Ngừng dùng, 472 Ngừng dùng, 473 Ngừng dùng, 474 Ngừng dùng, 475 Ngừng dùng, 476 Ngừng dùng, 477 Ngừng dùng, 478 Ngừng dùng, 479 Ngừng dùng, 480 Ngừng dùng, 481 Ngừng dùng, 482 Ngừng dùng, 483 Ngừng dùng, 484 Ngừng dùng, 485 Ngừng dùng, 486 Ngừng dùng, 487 Ngừng dùng, 488 Ngừng dùng, 489 Ngừng dùng, 490 Ngừng dùng, 491 Ngừng dùng, 492 Ngừng dùng, 493 Ngừng dùng
- **Áo** (119): 148 Ngừng dùng, 151 Ngừng dùng, 152 Ngừng dùng, 153 Ngừng dùng, 154 Ngừng dùng, 155 Ngừng dùng, 156 Ngừng dùng, 157 Ngừng dùng, 158 Ngừng dùng, 159 Ngừng dùng, 160 Ngừng dùng, 161 Ngừng dùng, 162 Ngừng dùng, 163 Ngừng dùng, 164 Ngừng dùng, 165 Ngừng dùng, 166 Ngừng dùng, 167 Ngừng dùng, 168 Ngừng dùng, 169 Ngừng dùng, 170 Ngừng dùng, 171 Ngừng dùng, 172 Ngừng dùng, 173 Ngừng dùng, 174 Ngừng dùng, 176 Ngừng dùng, 177 Ngừng dùng, 180 Ngừng dùng, 181 Ngừng dùng, 182 Ngừng dùng, 184 Ngừng dùng, 185 Ngừng dùng, 190 Ngừng dùng, 191 Ngừng dùng, 193 Ngừng dùng, 194 Ngừng dùng, 195 Ngừng dùng, 196 Ngừng dùng, 197 Ngừng dùng, 199 Ngừng dùng, 201 Ngừng dùng, 202 Ngừng dùng, 203 Ngừng dùng, 204 Ngừng dùng, 205 Ngừng dùng, 206 Ngừng dùng, 207 Ngừng dùng, 208 Ngừng dùng, 209 Ngừng dùng, 210 Ngừng dùng, 211 Ngừng dùng, 212 Ngừng dùng, 213 Ngừng dùng, 214 Ngừng dùng, 215 Ngừng dùng, 216 Ngừng dùng, 218 Ngừng dùng, 219 Ngừng dùng, 220 Ngừng dùng, 221 Ngừng dùng, 222 Ngừng dùng, 223 Ngừng dùng, 224 Ngừng dùng, 225 Ngừng dùng, 228 Ngừng dùng, 230 Ngừng dùng, 231 Ngừng dùng, 232 Ngừng dùng, 233 Ngừng dùng, 235 Ngừng dùng, 236 Ngừng dùng, 241 Ngừng dùng, 242 Ngừng dùng, 244 Ngừng dùng, 245 Ngừng dùng, 494 Ngừng dùng, 495 Ngừng dùng, 496 Ngừng dùng, 497 Ngừng dùng, 498 Ngừng dùng, 499 Ngừng dùng, 500 Ngừng dùng, 501 Ngừng dùng, 503 Ngừng dùng, 504 Ngừng dùng, 505 Ngừng dùng, 506 Ngừng dùng, 507 Ngừng dùng, 508 Ngừng dùng, 510 Ngừng dùng, 511 Ngừng dùng, 512 Ngừng dùng, 513 Ngừng dùng, 514 Ngừng dùng, 515 Ngừng dùng, 516 Ngừng dùng, 517 Ngừng dùng, 518 Ngừng dùng, 520 Ngừng dùng, 521 Ngừng dùng, 522 Ngừng dùng, 523 Ngừng dùng, 524 Ngừng dùng, 525 Ngừng dùng, 527 Ngừng dùng, 528 Ngừng dùng, 529 Ngừng dùng, 530 Ngừng dùng, 531 Ngừng dùng, 532 Ngừng dùng, 533 Ngừng dùng, 534 Ngừng dùng, 535 Ngừng dùng, 537 Ngừng dùng, 538 Ngừng dùng, 539 Ngừng dùng, 540 Ngừng dùng, 542 Ngừng dùng, 543 Ngừng dùng
- **Vũ khí** (77): 250 Ngừng dùng, 251 Ngừng dùng, 253 Ngừng dùng, 254 Ngừng dùng, 256 Ngừng dùng, 258 Ngừng dùng, 259 Ngừng dùng, 260 Ngừng dùng, 262 Ngừng dùng, 263 Ngừng dùng, 265 Ngừng dùng, 266 Ngừng dùng, 268 Ngừng dùng, 269 Ngừng dùng, 271 Ngừng dùng, 272 Ngừng dùng, 274 Ngừng dùng, 275 Ngừng dùng, 276 Ngừng dùng, 279 Ngừng dùng, 280 Ngừng dùng, 281 Ngừng dùng, 284 Ngừng dùng, 289 Ngừng dùng, 290 Ngừng dùng, 291 Ngừng dùng, 293 Ngừng dùng, 295 Ngừng dùng, 296 Ngừng dùng, 298 Ngừng dùng, 301 Ngừng dùng, 304 Ngừng dùng, 305 Ngừng dùng, 544 Ngừng dùng, 545 Ngừng dùng, 546 Ngừng dùng, 547 Ngừng dùng, 549 Ngừng dùng, 550 Ngừng dùng, 551 Ngừng dùng, 552 Ngừng dùng, 553 Ngừng dùng, 554 Ngừng dùng, 556 Ngừng dùng, 557 Ngừng dùng, 558 Ngừng dùng, 559 Ngừng dùng, 561 Ngừng dùng, 562 Ngừng dùng, 563 Ngừng dùng, 564 Ngừng dùng, 566 Ngừng dùng, 567 Ngừng dùng, 568 Ngừng dùng, 569 Ngừng dùng, 570 Ngừng dùng, 571 Ngừng dùng, 572 Ngừng dùng, 573 Ngừng dùng, 575 Ngừng dùng, 576 Ngừng dùng, 577 Ngừng dùng, 578 Ngừng dùng, 579 Ngừng dùng, 580 Ngừng dùng, 582 Ngừng dùng, 583 Ngừng dùng, 584 Ngừng dùng, 585 Ngừng dùng, 586 Ngừng dùng, 587 Ngừng dùng, 588 Ngừng dùng, 589 Ngừng dùng, 590 Ngừng dùng, 591 Ngừng dùng, 643 Ngừng dùng, 644 Ngừng dùng
- **Nhẫn** (76): 307 Ngừng dùng, 308 Ngừng dùng, 309 Ngừng dùng, 310 Ngừng dùng, 311 Ngừng dùng, 313 Ngừng dùng, 314 Ngừng dùng, 316 Ngừng dùng, 317 Ngừng dùng, 319 Ngừng dùng, 320 Ngừng dùng, 321 Ngừng dùng, 322 Ngừng dùng, 323 Ngừng dùng, 324 Ngừng dùng, 325 Ngừng dùng, 326 Ngừng dùng, 327 Ngừng dùng, 328 Ngừng dùng, 329 Ngừng dùng, 330 Ngừng dùng, 331 Ngừng dùng, 332 Ngừng dùng, 334 Ngừng dùng, 335 Ngừng dùng, 336 Ngừng dùng, 337 Ngừng dùng, 338 Ngừng dùng, 339 Ngừng dùng, 340 Ngừng dùng, 341 Ngừng dùng, 343 Ngừng dùng, 344 Ngừng dùng, 345 Ngừng dùng, 346 Ngừng dùng, 347 Ngừng dùng, 348 Ngừng dùng, 349 Ngừng dùng, 350 Ngừng dùng, 351 Ngừng dùng, 352 Ngừng dùng, 353 Ngừng dùng, 355 Ngừng dùng, 356 Ngừng dùng, 358 Ngừng dùng, 359 Ngừng dùng, 360 Ngừng dùng, 361 Ngừng dùng, 362 Ngừng dùng, 364 Ngừng dùng, 365 Ngừng dùng, 367 Ngừng dùng, 368 Ngừng dùng, 370 Ngừng dùng, 371 Ngừng dùng, 373 Ngừng dùng, 374 Ngừng dùng, 376 Ngừng dùng, 377 Ngừng dùng, 378 Ngừng dùng, 379 Ngừng dùng, 380 Ngừng dùng, 382 Ngừng dùng, 383 Ngừng dùng, 385 Ngừng dùng, 386 Ngừng dùng, 388 Ngừng dùng, 389 Ngừng dùng, 391 Ngừng dùng, 392 Ngừng dùng, 403 Ngừng dùng, 404 Ngừng dùng, 406 Ngừng dùng, 407 Ngừng dùng, 409 Ngừng dùng, 410 Ngừng dùng
- **Huyết Châu, thú cưng** (1): 426 Ngừng dùng
- **Danh hiệu** (1): 431 Danh hiệu 'Top 3' (ngừng dùng)
- **Nguyên liệu, vật phẩm khác** (3): 622 Ngừng dùng, 623 Ngừng dùng, 624 Ngừng dùng
- **Tăng Kinh Nghiệm** (2): 728 Bùa Tự Động 8 giờ, 729 Bùa Tự Động 24 giờ

## Câu hỏi còn mở

- Hoàn Linh Dược: mô tả 30% nhưng đo ⌊25%⌋ HP tối đa (344/344): game có đổi số không, bản remake theo số đo.
- Trứng 4–6, 12: bảng quà và tỉ lệ; Trứng Linh Điểu… có cho đúng thú cưng 627–630 không; ba loại trả Xu chưa đập thử.
- Bùa May Mắn (8), Bùa Bảo Hộ (11): còn dùng được ở Pháp sư không, đặt thế nào.
- Linh Châu (18–20): Đổi hệ trang bị có tốn Xu, có tỉ lệ thất bại không, hệ mới theo loại Linh Châu hay ngẫu nhiên (CR1 chỉ đọc lời cửa sổ).
- Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù: cửa sổ Khai Linh ở Pháp sư (sau bảng 29) chưa đo; số dòng, chỉ số.
- Đá cấp 9/11/12 loại 22 (43, 45, 46) và tiền khoá 44: còn dùng không.
- Túi vải: túi gốc 42 ô hay 48; cấp 3–5 lấy ở đâu; bảng giá.
- Cánh, Huyết Châu, thú cưng 627–630: chỉ số thật (cản đòn %, hồi sinh %, tấn công, sinh lực); Huyết Châu là gì.
- Vật phẩm sự kiện 15, 22–34: sự kiện nào, đổi gì; nguồn Vé may mắn ngoài Phúc lợi; bảng quà Lật hình.
- Thẻ tuần/tháng: quà mỗi ngày, cách nhận; nguồn Bảo Rương, Rương Đá Nâng Cấp, Lệnh bài Lôi Đài; giá Bùa Tự Động 1 giờ.
- Danh hiệu: có cộng chỉ số không; cách lấy 427–430; Tranh hùng 12 châu chưa thấy chạy.
- Tẩy Tủy Đan: có trả cả Thể Lực tự động mỗi cấp không.
