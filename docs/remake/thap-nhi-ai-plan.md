# Vượt Tháp (Thập Nhị Ải): kế hoạch 12 tầng

Cập nhật 31/12/2026. Trạng thái: đang làm trên nhánh `thap-nhi-ai`, chưa gộp main, chưa phát hành, công tắc mặc định **tắt**.
Luật đang chạy và cách tính: [trials.md](../../game-server/docs/rules/trials.md). Mọi con số sửa được ở trang quản trị.

## 1. Tóm tắt

Mỗi ngày một lượt leo tháp 12 tầng, mỗi tầng một sứ quân. Máu giữ từ tầng này sang tầng sau. Sứ quân báo trước tuyệt chiêu, người chơi chọn
**Đỡ** cho chắc hay **Phản** để ăn lớn. Qua tầng thì được một món quà ngẫu nhiên và chọn 1 trong 3 thẻ Quân Lệnh.

```
Bắt đầu → đánh → thắng: quà + thẻ → (sau tầng 3, 6, 9: Nghỉ quân hay Liều) → Tiếp tục, hay Nhận hết quà (dừng)
                 → thua: trả Kim đánh tiếp, hoặc hết lượt và mất quà của tầng vừa qua
                 → lên tới đỉnh: hết lượt, bấm "Nhận hết quà" trong cửa sổ trước 0:00
```

## 2. 12 tầng: mỗi tầng một chiêu, một lối chơi

Tầng 1–6 để làm quen, mỗi tầng thêm một điều nhỏ. Từ tầng 7, mỗi tầng đổi hẳn cách nhìn bàn cờ.

| Tầng | Vừa sức | Sứ quân | Chiêu | Chuyện xảy ra | Người chơi phải làm |
|---|---|---|---|---|---|
| 1 | cấp 51, +4 | Ngô Nhật Khánh | Lăng Vân Kiếm | chiêu còn sơ hở: Phản cần ít hơn 2 viên | học Đỡ và Phản |
| 2 | cấp 60, +5 | Kiều Thuận | Hồi Xuân | trúng đòn thì sứ quân còn hồi 30% máu | đừng để trúng khi sứ quân sắp hết máu |
| 3 | cấp 70, +6 | Kiều Công Hãn | Loạn Tiễn | lượt nào không ăn viên Đỡ (đào) thì trúng tên, mất 6% máu | lượt nào cũng phải có đào |
| 4 | cấp 85, +7 | Nguyễn Thủ Tiệp | Thiết Thuẫn | lúc tụ chiêu giảm 50% sát thương | Phản để vỡ khiên và đánh gấp đôi |
| 5 | cấp 100, +8 | Nguyễn Khoan | Hiệu Triệu | tụ càng lâu đánh thường càng mạnh, mỗi lượt thêm 25% | Phản sớm |
| 6 | cấp 115, +9 | Lý Khuê | Hấp Tinh | trúng đòn mất sạch nội lực | dùng kỹ năng trước khi đòn ra |
| **7** | cấp 130, +10 | Phạm Bạch Hổ | **Bạch Hổ Đoạt Phách** | **cướp chỉ số**: mỗi lượt vuốt hổ chụp 4 ô ở một chỗ khác. Phá trúng thì lấy lại 10% sức đánh, để sót thì mất thêm 10% và sứ quân mạnh lên bấy nhiêu, cộng dồn tới 60% | đuổi theo vuốt hổ, vừa đuổi vừa lo Đỡ hay Phản |
| **8** | cấp 145, +12 | Nguyễn Siêu | **Hỏa Lôi Đạn** | **pháo ngắm**: khung đỏ trùm 2 cột, mỗi lần một chỗ khác | Đỡ bằng cách phá bất cứ viên nào trong khung |
| **9** | cấp 155, +13 | Trần Lãm | **Thủy Triều** | **nước dâng**: mỗi lượt ngập thêm 1 hàng từ dưới lên, viên phá dưới nước không có tác dụng gì; hai thanh cần ít hơn 2 viên | ăn viên ở phía trên, càng sớm càng dễ |
| **10** | cấp 170, +14 | Lữ Đường | **Biến Trận** | **giằng co**: bàn chia đôi, phá nửa xanh thì Đỡ tăng và Phản tụt, phá nửa cam thì ngược lại; mỗi lượt hai nửa đổi chỗ | không nhìn loại viên nữa mà nhìn **chỗ**: chọn một bên và theo tới cùng: Đỡ cần 8 viên cho chắc, Phản cần 12 viên để ăn lớn |
| **11** | cấp 185, +15 | Đỗ Cảnh Thạc | **Phá Thành Trảm** | **gạch thành** nằm trên 4 ô của bàn, chặn 60% sát thương lúc tụ chiêu | phá viên đúng ô có gạch; vỡ hết là thành sập, gạch đã vỡ không mọc lại |
| **12** | cấp 200, +16 | Ngô Xương Xí | **Vương Kiếm → Thiên Uy → Định Quốc** | **ba chiêu xoay vòng**: ăn kiếm làm đòn mạnh thêm, pháo ngắm 2 cột, nước dâng; dưới 35% máu thì **nổi giận**, tụ nhanh hơn 1 lượt | nhớ hết bài của các tầng trước, để dành sức cho đoạn cuối |

**Không khoá theo cấp** [chủ game chọn 31/12]: tháp mở từ cấp 51 và ai cũng leo tiếp được, chỉ là sứ quân tầng cao quá mạnh. Cột "Vừa sức" chỉ để cân chỉ số
sứ quân [chủ game chốt 31/12]: game không hiện cho người chơi, admin có ghi.

Phạm Bạch Hổ và Trần Lãm có đền thờ, nên lời thoại giữ kính trọng: thua là "nhận thua, mở tầng", không có cảnh chết.

## 3. Sức các tầng

Sức mỗi sứ quân **cố định**, không theo cấp người leo: lên cấp, lên đồ thì leo cao hơn được. Mốc chủ game đặt (31/12): cấp 200, đồ cả bộ khoảng +16 mới qua được
tầng 12, và tùy từng nhân vật.

Đo bằng máy đánh của app (Đánh hộ) trên máy chủ thật, không trả Kim. Nhân vật mẫu: đủ sáu món Sử Thi hợp hệ của cấp đó; từ cấp 100 có thêm thú Kỳ Lân và cánh Phượng
Hoàng +8; không bảo thạch. % lượt qua được từng tầng (24 lượt mỗi dòng, từ cấp 155 là 18; ba hệ chia đều):

| Nhân vật | T1 | T2 | T3 | T4 | T5 | T6 | T7 | T8 | T9 | T10 | T11 | T12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| cấp 51 +4 | **100** | 95 | 41 | – | – | – | – | – | – | – | – | – |
| cấp 60 +5 | 100 | **100** | 62 | 12 | – | – | – | – | – | – | – | – |
| cấp 70 +6 | 100 | 100 | **79** | 41 | 8 | – | – | – | – | – | – | – |
| cấp 85 +7 | 100 | 100 | 95 | **95** | 50 | – | – | – | – | – | – | – |
| cấp 100 +8 | 100 | 100 | 100 | 100 | **95** | 54 | – | – | – | – | – | – |
| cấp 115 +9 | 100 | 100 | 100 | 100 | 100 | **100** | 45 | 4 | – | – | – | – |
| cấp 130 +10 | 100 | 100 | 100 | 100 | 100 | 100 | **87** | 37 | 4 | – | – | – |
| cấp 145 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | **91** | 37 | 4 | – | – |
| cấp 155 +13 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | **94** | 72 | – | – |
| cấp 170 +14 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | **77** | 44 | – |
| cấp 185 +15 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 94 | **88** | 16 |
| cấp 200 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 88 | 72 | **0** |
| cấp 200 +14 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 94 | 66 | **33** |
| cấp 200 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 88 | **61** |

Số đậm là tầng vừa sức của nhân vật đó. Người vừa sức qua khoảng 77–100% (tầng 12: 61%), kém một bậc 16–72% (tầng 2: 95%), kém hai bậc 0–12% (tầng 3: 41%).

- **Trâu hơn, đánh nhẹ hơn.** Đánh hộ hầu như lúc nào cũng Phản kịp tuyệt chiêu (4–8 lần mỗi trận) và hồi máu bằng viên tim, nên người thắng thường còn trên 80% máu, còn người
  thua thì chết vì vài nước liền bị sứ quân dồn đánh thường. Trận ngắn thì chuyện đó là xui, yếu cũng qua, đủ sức cũng chết. Máu sứ quân tầng 2–12 vì thế cao gấp 1,6 lần bản
  trước, tấn công tầng 3–12 còn 73–100% (tầng 2: 140%): trận dài 40–60 nước, ai yếu thì không trụ nổi. Muốn chặt hơn nữa thì tăng máu trước, đừng tăng % của chiêu.
- **Cùng đời đồ thì khó tách.** Đồ chỉ đổi đời ở cấp 51, 101, 151: cấp 115 và 130, cấp 155, 170 và 185 có chỉ số gần bằng nhau, nên hai tầng kề nhau trong một đời đồ không thể
  chặn sạch người kém một bậc.
- Trả Kim đánh tiếp, tối đa 2 lần mỗi tầng, lên tới đỉnh: cấp 170 9%, cấp 185 66%, cấp 200 +12 33%, +14 83%, +16 91% (12 lượt mỗi dòng), mỗi lượt trả trung bình 46–203 Kim, nhiều
  nhất 260. Trả Kim làm yếu mốc +16: muốn giữ chặt thì đặt số lần đánh tiếp của tầng 12 bằng 0 trong admin.
- Số lượt mỗi dòng còn ít nên lệch 10–20% là thường.

Mô phỏng nhanh khi chỉnh số: `trials::balance` (`floors_by_plus`, `runs_by_plus`). Người chơi trong mô phỏng kém hơn máy đánh thật nhiều (cấp 200 +16: 2% so với 53%, đo với số cũ), nên chỉ
dùng để so tầng này với tầng kia, số chốt phải đo trận thật.

## 4. Hình

- Tháp 12 tầng trong cửa sổ: chủ game chọn bản B (`design/ui-art/tower6`).
- Thẻ Quân Lệnh là lá bài đứng: 6 tranh và 2 khung (gỗ bậc I, vàng bậc II) ở `design/ui-art/trial-cards`, đưa vào game bằng `install.py`; hình nhỏ dùng cho thẻ đang mang trong trận và bảng Hướng dẫn.
- 12 sứ quân: dáng đứng đã vẽ. Bộ động tác đánh, trúng đòn: `design/mob-art/ai/trials12.py`.
- 12 phòng đánh, mỗi tầng một phòng: `design/ui-art/battle-bg/scripts/tower.py`.

## 5. Chủ game đã chốt

| Việc | Chốt |
|---|---|
| Tự đánh | chỉ có **Đánh hộ** từng trận; không tự leo: tự vào từng tầng, tự chọn thẻ, tự trả Kim |
| Quà | mỗi tầng một món ngẫu nhiên, thấy ngay; bấm nhận trong cửa sổ, qua 0:00 là mất, không gửi thư |
| Dừng hay leo tiếp | sau mỗi tầng: "Nhận hết quà" (dừng, quà vào túi ngay) hoặc "Tiếp tục" |
| Màn Vượt Tháp | không có nhân vật trên tháp; góc phải đếm ngược tới 0:00; ghi hôm nay đang ở tầng mấy; quà, chiêu, cách phá tuyệt chiêu nằm trong nút "?" của từng tầng |
| Thua | trả Kim đánh tiếp: sứ quân giữ máu, người chơi đầy máu; giá và số lần riêng từng tầng (mặc định 2 lần). Không trả thì mất quà của tầng vừa qua |
| Cấp | không khoá tầng theo cấp; sức sứ quân cố định, tầng 1 vừa sức cấp 51, tầng 12 cần khoảng cấp 200 đồ +16 |
| Chiêu | mỗi tầng một chiêu khác nhau; tầng 1–6 đơn giản, tầng 7 trở lên phải khác hẳn |

## 6. Còn lại

- Chủ game chơi thử, rồi chỉnh sức, giá Kim, quà.
- Chưa làm: EXP mỗi tầng, chấm đỏ nhắc, bảng xếp hạng tuần, danh hiệu cho người lên đỉnh, 6 thẻ còn lại (Liệt Hỏa, Hỏa Trận, Huyết Thuẫn, Phản Kích, Tiết Khí, Thừa Thế).
- Phát hành: server + trang quản trị trước, app sau, rồi chủ game bật công tắc. Kiểm hai điều: production đã lưu bản sửa khoá `npcs` thì phải bỏ, không thì dòng
  "Vượt Tháp" của NPC 111 không hiện; app có ảnh mới nên dữ liệu tải sau phải sang đời mới (g6 → g7).
