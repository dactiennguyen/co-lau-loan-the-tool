# Sự kiện Noel "Cây Thông Noel & Đắp Người Tuyết": kế hoạch (17/12/2026)

Trạng thái: **đã làm xong phần code, chưa deploy, chưa đặt giờ** (công tắc mặc định tắt). Mọi con số dưới đây là số mặc định,
chủ game sửa được ở trang quản trị › Sự kiện mùa lễ › Noel, kể cả quà trong hai hộp. Luật như code đang chạy:
[snow.md](../../game-server/docs/rules/snow.md).

## 1. Tóm tắt

Trong 14 ngày, người chơi đánh quái nhặt nguyên liệu Noel, đem về NPC **Cây Thông Noel** ở Làng Thanh Khê chế thành hai loại
hộp quà, mở hộp nhận đồ. Mở đủ số hộp thì nhận quà mốc. Mở hộp còn ra Khối Tuyết để Đắp Người Tuyết, cũng có quà mốc.

```
Map thường ──► Khăn Choàng, Nón Giáng Sinh, Người Tuyết Đỏ ─┐
Luyện Ngục ──► Người Tuyết Xanh ────────────────────────────┼─► chế hộp ─► mở hộp ─► quà + đếm mốc
Cây Thông phát, nhiệm vụ ngày, mua Kim ──► Hoa Tuyết ───────┘                  └─► Khối Tuyết ─► Đắp Người Tuyết
```

### Thời gian

| Giai đoạn | Thời gian (đề xuất) | Làm được gì |
|---|---|---|
| Diễn ra | 00:00 thứ Ba 22/12/2026 đến hết thứ Hai 04/01/2027 (14 ngày) | Mọi việc |
| Thu dọn | 3 ngày, đến hết thứ Năm 07/01/2027 | Chế hộp, mở hộp, đắp, nhận mốc. Không rơi đồ, không phát và không bán Hoa Tuyết |
| Kết thúc | sau đó | NPC biến mất, quà mốc chưa nhận tự gửi vào Hòm thư, đồ sự kiện còn thừa chỉ để vứt |

Ngày mở còn tuỳ lúc deploy xong. Đổi ngày ở trang quản trị, không phải sửa code.

### Khác với bản chủ game gửi

| Bản đầu | Bản này | Vì sao |
|---|---|---|
| Thưởng cuối: 1.000 Hộp Xanh **và** 1.000 Hộp Đỏ | 5 mốc theo **tổng số hộp**: 50, 100, 200, 300, 500 | 2.000 hộp cần 6.000 món nhặt. Treo 8 giờ/ngày đủ 14 ngày được khoảng 8.400 trận, tức 10 trận phải rơi hơn 7 món. Người chơi cấp thấp không vào được Luyện Ngục nên không bao giờ có Hộp Xanh |
| "Shop KIM (Khóa)" | Mua bằng Kim, món nhận về khoá giao dịch | Game chỉ có Xu, Xu khóa, Kim; không có Kim khóa |
| Khối Tuyết chỉ từ Hộp Xanh | Hộp Xanh 20 %, Hộp Đỏ 5 % | Để người chưa vào được Luyện Ngục vẫn đắp được |
| Lời thoại gọi "Sứ Quân" | Gọi "bạn" | Trong game "Sứ quân" là bang hội |

## 2. Vật phẩm

Tám món mới (817–824, icon 435–442). Tất cả xếp chồng 999, **khoá giao dịch** (không bán Chợ trời, không gửi thư), để không dồn đồ từ nick phụ.

| Mã | Tên | Lấy từ đâu |
|---|---|---|
| 817 | Người Tuyết Đỏ | Đánh quái map thường |
| 818 | Nón Giáng Sinh | Đánh quái map thường |
| 819 | Khăn Choàng | Đánh quái map thường |
| 820 | Người Tuyết Xanh | Đánh quái Luyện Ngục |
| 821 | Hoa Tuyết | Phát hằng ngày, nhiệm vụ ngày, mua bằng Kim |
| 822 | Khối Tuyết | Rơi thêm khi mở hộp |
| 823 | Hộp Quà Tuyết Đỏ | Chế ở NPC |
| 824 | Hộp Quà Tuyết Xanh | Chế ở NPC |

### Tỉ lệ rơi

Bốc riêng, **thêm vào** đồ rơi thường, chỉ khi thắng và chỉ trong lúc sự kiện diễn ra. Quái thấp hơn quá 20 cấp không rơi, như đồ
thường. Sự kiện tăng tỉ lệ rơi của server không nhân vào đồ Noel.

| Nơi | Tỉ lệ mỗi trận thắng | Ra món gì | Tối đa mỗi ngày |
|---|---|---|---|
| Map thường | 20 % ra 1 món | Khăn 40 %, Nón 40 %, Người Tuyết Đỏ 20 % | 100 món |
| Luyện Ngục | 15 % ra 1 món | Người Tuyết Xanh | 20 món |

Giới hạn tính theo nhân vật, đếm lúc đồ rơi, về 0 lúc 0 giờ.

### Nguồn Hoa Tuyết

| Nguồn | Số lượng |
|---|---|
| Nhận ở Cây Thông Noel | 5 bông/ngày |
| Hoàn thành nhiệm vụ ngày ở Hương Lão | 1 bông mỗi nhiệm vụ, tối đa 3 bông/ngày |
| Mua ở Cây Thông Noel | 1 Kim/bông, tối đa 12 bông/ngày |

## 3. NPC Cây Thông Noel

Đứng ở Làng Thanh Khê, có người tuyết bên cạnh. Chỉ hiện từ lúc sự kiện mở đến hết 3 ngày thu dọn. Lúc đó Gà Điên
trên nền đất này đi hai bên, không vào gần cây hơn 3 ô (sửa được).

> Giáng Sinh an lành! Đem nguyên liệu Noel tới đây chế hộp quà, rồi cùng đắp Người Tuyết nhé.

| Dòng | Việc |
|---|---|
| Chế tạo hộp quà | Mở thẻ Chế tạo: chọn Đỏ hoặc Xanh, số lượng chọn sẵn mức cao nhất (tối đa 1000; cả đợt mỗi loại 1000, sửa trong admin). Cuối thẻ có nhận và mua Hoa Tuyết |
| Quà mốc mở hộp | Mở thẻ Quà mốc: số hộp đã mở, các mốc, nhận từng mốc hay tất cả |
| Đắp Người Tuyết | Mở thẻ Người Tuyết: hình người tuyết của mình, Đắp 1, Đắp hết, các mốc |
| Hướng dẫn | Lời hướng dẫn, sửa được ở trang quản trị |

### Công thức

| Hộp | Nguyên liệu | Phí | Tỉ lệ |
|---|---|---|---|
| Đỏ | 1 Khăn Choàng + 1 Nón Giáng Sinh + 1 Người Tuyết Đỏ | 10.000 Xu khóa (chủ game đặt) | 100 % |
| Xanh | 1 Khăn Choàng + 1 Nón Giáng Sinh + 1 Người Tuyết Xanh + 1 Hoa Tuyết | Không phí (bản đầu không ghi) | 100 % |

Không giới hạn cấp. Hộp Xanh tự nhiên cần vào được Luyện Ngục.

## 4. Quà

Trong bảng dưới, số sau "×" là số lượng. Quà mở hộp và quà mốc đều khoá giao dịch.

### Mở hộp

Mỗi hộp ra **một** phần quà, và bốc riêng thêm một lần Khối Tuyết.

| Hộp Quà Tuyết Đỏ | Tỉ lệ | | Hộp Quà Tuyết Xanh | Tỉ lệ |
|---|---|---|---|---|
| 8.000–15.000 Xu khóa | 35 % | | 15.000–25.000 Xu khóa | 25 % |
| Đá cấp 5 ×1–2 | 20 % | | Đá cấp 6 ×1–2 | 23,4 % |
| Đá cấp 6 ×1 | 13 % | | Đá cấp 7 ×1 | 14 % |
| Hoàn Linh Dược ×3 | 9 % | | Vé may mắn ×1 | 10 % |
| Kim Đan Dược ×3 | 8 % | | Kim Thạch ×1–2 | 6 % |
| Vé may mắn ×1 | 6 % | | Huyết Thạch ×1–2 | 6 % |
| Đá cấp 7 ×1 | 3 % | | Khai Linh Đan ×1 | 5 % |
| Kim Thạch ×1 | 2,5 % | | Bùa bảo vệ sơ cấp ×1 | 4 % |
| Huyết Thạch ×1 | 2,5 % | | Đá cấp 8 ×1 | 3,5 % |
| Rương Thú Cưng ×1 | 0,8 % | | Hỏa, Lôi, Thủy Linh Châu ×1 | 1,5 % (mỗi loại 0,5 %) |
| Rương Cải Trang ×1 | 0,2 % | | Rương Thú Cưng ×1 | 1 % |
| | | | Rương Cải Trang ×1 | 0,4 % |
| | | | Rương Thần Thú ×1 | 0,2 % |
| **Khối Tuyết ×1 (thêm)** | **5 %** | | **Khối Tuyết ×1 (thêm)** | **20 %** |

Tính trung bình, một Hộp Đỏ trả lại khoảng 4.000 Xu khóa, thấp hơn phí 10.000, nên không ai chế hộp để cày Xu khóa. Các món đang bán
bằng Kim trong một Hộp Xanh đáng giá khoảng 1 Kim, ngang giá một Hoa Tuyết.

### Mốc mở hộp

Đếm tổng hộp Đỏ và Xanh **đã mở trong sự kiện**, theo nhân vật. Mỗi mốc nhận một lần.

| Số hộp | Quà |
|---|---|
| 50 | 100.000 Xu khóa + Đá cấp 6 ×5 |
| 100 | Rương Thú Cưng ×1 + Vé may mắn ×5 |
| 200 | Rương Cải Trang ×1 + Đá cấp 7 ×5 |
| 300 | Rương Thần Thú ×1 + Đá cấp 8 ×3 |
| 500 | Rương Thiên Diện ×1 + Đá cấp 9 ×2 |

### Đắp Người Tuyết

Mỗi nhân vật đắp người tuyết riêng. Qua mỗi mốc, hình người tuyết trong cửa sổ lớn thêm một bước: quả tuyết nhỏ, có thân, có đầu, đủ khăn
và nón. Mỗi mốc nhận một lần.

| Số Khối Tuyết | Quà |
|---|---|
| 5 | 50.000 Xu khóa + Vé may mắn ×3 |
| 15 | Đá cấp 7 ×3 + Khai Linh Đan ×3 |
| 30 | Rương Phi Vũ ×1 |
| 50 | Rương Thiên Dực ×1 |

### Mỗi kiểu chơi được bao nhiêu

Tính cho 14 ngày, 75 trận/giờ (số đo ở game gốc, **chưa đo ở game mình**), khoảng 2/3 thời gian ở map thường và 1/3 ở Luyện Ngục,
nhận đủ 8 Hoa Tuyết miễn phí mỗi ngày.

| Kiểu chơi | Hộp đã mở | Mốc hộp tới | Khối Tuyết | Mốc đắp tới |
|---|---|---|---|---|
| 2 giờ/ngày, chưa vào Luyện Ngục | khoảng 84 | 50 | khoảng 4 | chưa tới |
| 2 giờ/ngày | khoảng 112 | 100 | khoảng 21 | 15 |
| 4 giờ/ngày | khoảng 224 | 200 | khoảng 28 | 15 |
| 8 giờ/ngày, chưa vào Luyện Ngục | khoảng 280 | 200 | khoảng 14 | 5 |
| 8 giờ/ngày, không mua | khoảng 364 | 300 | khoảng 35 | 30 |
| 8 giờ/ngày, mua đủ Hoa Tuyết | khoảng 504 | 500 | khoảng 67 | 50 |
| Treo 24/24, không mua | khoảng 392 | 300 | khoảng 36 | 30 |
| Treo 24/24, mua đủ | 560 (cao nhất) | 500 | khoảng 70 | 50 |

- Mốc 500 **bắt buộc mua Hoa Tuyết**: treo suốt phải mua ít nhất 108 bông (108 Kim); mua kịch trần là 168 Kim.
- Giới hạn ngày làm treo 24/24 chỉ hơn chơi 8 giờ khoảng 10 %.
- Làm Hộp Đỏ suốt 14 ngày tốn tối đa 2.800.000 Xu khóa. Người cấp thấp (dưới 50) kiếm Xu khóa chậm, 10.000 mỗi hộp có thể là chỗ nghẽn
  chứ không phải nguyên liệu. Nếu muốn nhẹ tay thì hạ còn 3.000.

## 5. Chủ game xem lại trước khi mở

Tất cả sửa ở trang quản trị, không phải sửa code. Không sửa thì chạy theo số mặc định.

1. Giờ bắt đầu, kết thúc và công tắc (phải có cả hai thì sự kiện mới chạy).
2. Bốn bảng quà ở mục 4.
3. Giá Hoa Tuyết 1 Kim, tối đa 12 bông một ngày; mốc 500 bắt buộc mua Hoa Tuyết.
4. Phí Hộp Đỏ 10.000 Xu khóa, có thể nặng với người cấp thấp.
5. Tên, chỗ đứng và lời thoại của NPC.

## 6. Hình đã vẽ

| Hình | Chỗ |
|---|---|
| 8 icon túi đồ | `items/i435`–`i442`, mô tả ở `design/icon-art/jobs/noel_*.json`, tô lại bằng tay ở `design/icon-art/noel_tay.py`. Icon cũ 22–24 (Hộp Quà Noel, Tất Noel) giữ nguyên |
| Cây thông có người tuyết bên cạnh (NPC) | tấm 110580 ([npc-art.md](npc-art.md#cây-thông-noel-1712-đã-gắn)) |
| Người tuyết 5 hình trong cửa sổ | `ui/snow_stage_0`–`4`, dựng bằng `design/icon-art/snow_stage.py` |

Ảnh nền làng phủ tuyết và nền trận Noel không nằm trong đợt này.

## 7. Phần kỹ thuật

| Phần | Ở đâu |
|---|---|
| Cấu hình | `[snow_event]` của `game-server/data/world.toml`, khoá `snow_event` của trang quản trị |
| Luật | `game-server/crates/core/src/snow/` |
| Gói, việc nền | opcode 290 hai chiều, không đổi phiên bản giao thức; `handlers/snow.rs`, `tasks/snow.rs` |
| Lưu trữ | `character_welfare.snow_*`, migration 0078 |
| Trang quản trị | `admin/src/pages/snow/` |
| Client | `Core/Snow/`, `SnowWindow` ([hud-windows.md](../app/hud-windows.md#sự-kiện-noel)) |

NPC theo giờ không đổi gói Map: server gửi NPC trong thông tin sự kiện, client tự đặt và tự bỏ.

Các chỗ dễ sai đã có test: bấm hai lần liền; trận thắng sau giờ đóng; qua 0 giờ; túi đầy khi nhận mốc; món kèm theo khi túi đầy gửi thư;
đợt sau đếm lại từ 0.

## 8. Đưa lên

1. Deploy **server → trang quản trị → bản game mới**.
2. Đợi phần lớn người chơi cập nhật bản game mới, vì bản cũ không có cửa sổ, NPC và icon của sự kiện.
3. Ở Sự kiện mùa lễ › Noel: đặt giờ, bật công tắc, Áp dụng.
4. Ngày đầu: so số món rơi và số hộp thật với bảng ở mục 4, lệch nhiều thì chỉnh tỉ lệ.
