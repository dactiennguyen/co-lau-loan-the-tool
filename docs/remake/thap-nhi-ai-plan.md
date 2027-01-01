# Vượt Tháp (Thập Nhị Ải): kế hoạch 12 tầng

Cập nhật 01/01/2027. Trạng thái: đã gộp main, chưa phát hành, công tắc mặc định **tắt**. Đã có 12 thẻ, quay lên bậc và mốc đồ +18.
App 1.0.14 (mã 51c3c6dd4) đọc gói TrialInfo, TrialCharge kiểu cũ nên không mở được cửa sổ với server có 12 thẻ: phát app mới trước, rồi mới bật chế độ.
App dev 1.0.15 đọc gói TrialCharge kiểu cũ: vào được tầng nhưng không hiện khung chiêu. Cũng phải phát app mới trước khi bật.
Server đã lưu bản sửa `trials` từ trước 01/01/2027 thì bấm Về mặc định rồi bật lại: số cũ của Phá Trận và Hấp Tinh không còn hợp lệ, còn Hồi Xuân 30% nay tính theo từng lượt.
Luật đang chạy và cách tính: [trials.md](../../game-server/docs/rules/trials.md). Mọi con số sửa được ở trang quản trị.

## 1. Tóm tắt

Mỗi ngày một lượt leo tháp 12 tầng, mỗi tầng một sứ quân. Máu giữ từ tầng này sang tầng sau. Sứ quân báo trước tuyệt chiêu, người chơi chọn
**Đỡ** cho chắc hay **Phản** để ăn lớn. Qua tầng thì được một món quà ngẫu nhiên và một lần
quay lên bậc cho thẻ đang mang (30% trúng); qua tầng 1, 3, 5, 7, 9, 11 thì chọn 1 trong 3 thẻ Quân Lệnh.

```
Bắt đầu → đánh → thắng: quà + quay lên bậc + thẻ (cách một tầng) → (sau tầng 3, 6, 9: Nghỉ quân hay Liều) → Tiếp tục, hay Nhận hết quà (dừng)
                 → thua: trả Kim đánh tiếp, hoặc hết lượt và mất quà của tầng vừa qua
                 → lên tới đỉnh: hết lượt, bấm "Nhận hết quà" trong cửa sổ trước 0:00
```

## 2. 12 tầng: mỗi tầng một chiêu, một lối chơi

Tầng 1–6 để làm quen, mỗi tầng thêm một điều nhỏ. Từ tầng 7, mỗi tầng đổi hẳn cách nhìn bàn cờ.

| Tầng | Vừa sức | Sứ quân | Chiêu | Chuyện xảy ra | Người chơi phải làm |
|---|---|---|---|---|---|
| 1 | cấp 51, +4 | Ngô Nhật Khánh | Lăng Vân Kiếm | chiêu còn sơ hở: Phản cần ít hơn 2 viên | học Đỡ và Phản |
| 2 | cấp 60, +5 | Kiều Thuận | Hồi Xuân | lúc tụ, lượt nào không ăn viên Phản thì sứ quân hồi 8% máu | lượt nào cũng ăn ít nhất một viên Phản |
| 3 | cấp 70, +6 | Kiều Công Hãn | Loạn Tiễn | lượt nào không ăn viên Đỡ (đào) thì trúng tên, mất 6% máu | lượt nào cũng phải có đào |
| 4 | cấp 85, +7 | Nguyễn Thủ Tiệp | Thiết Thuẫn | lúc tụ chiêu giảm 50% sát thương | Phản để vỡ khiên và đánh gấp đôi |
| 5 | cấp 100, +8 | Nguyễn Khoan | Hiệu Triệu | tụ càng lâu đánh thường càng mạnh, mỗi lượt thêm 25% | Phản sớm |
| 6 | cấp 115, +9 | Lý Khuê | Hấp Tinh | lúc tụ, mỗi lượt hút 20% nội lực; Phản được thì lấy lại hết | dùng kỹ năng ngay khi đủ, hoặc Phản cho được |
| **7** | cấp 130, +10 | Phạm Bạch Hổ | **Bạch Hổ Đoạt Phách** | **cướp chỉ số**: mỗi lượt vuốt hổ chụp 4 ô ở một chỗ khác. Phá trúng thì lấy lại 10% sức đánh, để sót thì mất thêm 10% và sứ quân mạnh lên bấy nhiêu, cộng dồn tới 60% | đuổi theo vuốt hổ, vừa đuổi vừa lo Đỡ hay Phản |
| **8** | cấp 145, +12 | Nguyễn Siêu | **Hỏa Lôi Đạn** | **pháo ngắm**: khung đỏ trùm 2 cột, mỗi lần một chỗ khác | Đỡ bằng cách phá bất cứ viên nào trong khung |
| **9** | cấp 155, +13 | Trần Lãm | **Thủy Triều** | **nước dâng**: mỗi lượt ngập thêm 1 hàng từ dưới lên, viên phá dưới nước không có tác dụng gì; hai thanh cần ít hơn 2 viên | ăn viên ở phía trên, càng sớm càng dễ |
| **10** | cấp 170, +15 | Lữ Đường | **Biến Trận** | **giằng co**: bàn chia đôi, phá nửa xanh thì Đỡ tăng và Phản tụt, phá nửa cam thì ngược lại; mỗi lượt hai nửa đổi chỗ | không nhìn loại viên nữa mà nhìn **chỗ**: chọn một bên và theo tới cùng: Đỡ cần 8 viên cho chắc, Phản cần 12 viên để ăn lớn |
| **11** | cấp 185, +17 | Đỗ Cảnh Thạc | **Phá Thành Trảm** | **gạch thành** nằm trên 4 ô của bàn, chặn 60% sát thương lúc tụ chiêu | phá viên đúng ô có gạch; vỡ hết là thành sập, gạch đã vỡ không mọc lại |
| **12** | cấp 200, +18 | Ngô Xương Xí | **Vương Kiếm → Thiên Uy → Định Quốc** | **ba chiêu xoay vòng**: ăn kiếm làm đòn mạnh thêm, pháo ngắm 2 cột, nước dâng; Phản cần 10 viên (tầng khác 6), riêng Định Quốc 8; dưới 35% máu thì **nổi giận**, tụ nhanh hơn 1 lượt | nhớ hết bài của các tầng trước, để dành sức cho đoạn cuối |

Từ tầng 7, sứ quân còn dưới 30% máu cũng nổi giận (tầng 12: 35%).

**Trong trận** (`BattleBossView`): lúc tụ chiêu có quầng sáng và đốm sáng theo màu của từng chiêu, đậm dần theo lượt, lượt cuối thì đỏ; chiêu đánh ra, bị Phản
hay nổi giận thì có băng chữ ngang màn; choáng thì sao quay trên đầu; mỗi chiêu có một câu nói, nói một lần mỗi trận. Số lượt còn lại là các chấm ở góc khung chiêu.

**Không khoá theo cấp** [chủ game chọn 31/12]: tháp mở từ cấp 51 và ai cũng leo tiếp được, chỉ là sứ quân tầng cao quá mạnh. Cột "Vừa sức" chỉ để cân chỉ số
sứ quân [chủ game chốt 31/12]: game không hiện cho người chơi, admin có ghi.

Phạm Bạch Hổ và Trần Lãm có đền thờ, nên lời thoại giữ kính trọng: thua là "nhận thua, mở tầng", không có cảnh chết.

## 3. Sức các tầng

Sức mỗi sứ quân **cố định**, không theo cấp người leo: lên cấp, lên đồ thì leo cao hơn được. Mốc chủ game đặt (31/12): cấp 200, đồ cả bộ khoảng +18 mới qua được
tầng 12, và tùy từng nhân vật.

Đo bằng máy đánh của app (Đánh hộ) trên máy chủ thật, không trả Kim. Nhân vật mẫu: đủ sáu món Sử Thi hợp hệ của cấp đó; từ cấp 100 có thêm thú Kỳ Lân và cánh Phượng
Hoàng +8; không bảo thạch. % lượt qua được từng tầng (24 lượt mỗi dòng, ba hệ chia đều):

| Nhân vật | T1 | T2 | T3 | T4 | T5 | T6 | T7 | T8 | T9 | T10 | T11 | T12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| cấp 51 +4 | **100** | 91 | 62 | – | – | – | – | – | – | – | – | – |
| cấp 60 +5 | 100 | **95** | 54 | 8 | – | – | – | – | – | – | – | – |
| cấp 70 +6 | 100 | 100 | **79** | 50 | 4 | – | – | – | – | – | – | – |
| cấp 85 +7 | 100 | 100 | 95 | **83** | 29 | 4 | – | – | – | – | – | – |
| cấp 100 +8 | 100 | 100 | 100 | 95 | **87** | 33 | – | – | – | – | – | – |
| cấp 115 +9 | 100 | 100 | 100 | 95 | 95 | **91** | 70 | 4 | – | – | – | – |
| cấp 130 +10 | 100 | 100 | 100 | 100 | 100 | 100 | **83** | 50 | 4 | – | – | – |
| cấp 145 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | **100** | 41 | 4 | – | – |
| cấp 155 +13 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | **91** | 37 | 4 | – |
| cấp 170 +15 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | **87** | 37 | 4 |
| cấp 185 +17 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 91 | **83** | 20 |
| cấp 200 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 91 | 91 | 75 | 37 | 0 |
| cấp 200 +14 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 62 | 8 |
| cấp 200 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 91 | 83 | 20 |
| cấp 200 +18 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 87 | **54** |
| cấp 200 +20 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 87 | 62 |

Số đậm là tầng vừa sức của nhân vật đó: qua khoảng 79–100% (tầng 12: 54%, đồ +16 còn 20%, +14 còn 8%). Kém một bậc thì qua 20–70% (tầng 2: 91%), kém hai bậc 0–8% (cấp 51 ở tầng 3: 62%).

**Lưới cấp × mức đồ** (31/12, **đo trước khi chỉnh thẻ và chiêu ngày 01/01**, chỉ còn để tham khảo):

| Nhân vật | T1 | T2 | T3 | T4 | T5 | T6 | T7 | T8 | T9 | T10 | T11 | T12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| cấp 51 +0 | 100 | 62 | 12 | – | – | – | – | – | – | – | – | – |
| cấp 51 +4 | 100 | 91 | 25 | 8 | – | – | – | – | – | – | – | – |
| cấp 51 +8 | 100 | 100 | 87 | 58 | 8 | – | – | – | – | – | – | – |
| cấp 51 +12 | 100 | 100 | 95 | 87 | 45 | 4 | – | – | – | – | – | – |
| cấp 51 +16 | 100 | 100 | 100 | 91 | 87 | 50 | – | – | – | – | – | – |
| cấp 60 +4 | 100 | 100 | 75 | 8 | – | – | – | – | – | – | – | – |
| cấp 60 +8 | 100 | 100 | 95 | 62 | 12 | – | – | – | – | – | – | – |
| cấp 60 +12 | 100 | 100 | 95 | 87 | 62 | 25 | – | – | – | – | – | – |
| cấp 60 +16 | 100 | 100 | 100 | 91 | 87 | 45 | 8 | – | – | – | – | – |
| cấp 70 +4 | 100 | 100 | 91 | 37 | – | – | – | – | – | – | – | – |
| cấp 70 +8 | 100 | 100 | 87 | 70 | 20 | – | – | – | – | – | – | – |
| cấp 70 +12 | 100 | 100 | 100 | 100 | 70 | 41 | – | – | – | – | – | – |
| cấp 70 +16 | 100 | 100 | 100 | 95 | 87 | 62 | 12 | – | – | – | – | – |
| cấp 85 +4 | 100 | 100 | 70 | 45 | 8 | – | – | – | – | – | – | – |
| cấp 85 +8 | 100 | 100 | 95 | 83 | 41 | 4 | – | – | – | – | – | – |
| cấp 85 +12 | 100 | 100 | 100 | 100 | 91 | 33 | – | – | – | – | – | – |
| cấp 85 +16 | 100 | 100 | 100 | 100 | 100 | 87 | 25 | 4 | – | – | – | – |
| cấp 100 +8 | 100 | 100 | 95 | 91 | 70 | 25 | – | – | – | – | – | – |
| cấp 100 +12 | 100 | 100 | 100 | 100 | 95 | 83 | 20 | 4 | – | – | – | – |
| cấp 100 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 70 | 25 | – | – | – | – |
| cấp 101 +4 | 100 | 100 | 95 | 91 | 75 | 41 | – | – | – | – | – | – |
| cấp 101 +8 | 100 | 100 | 95 | 95 | 95 | 83 | 33 | – | – | – | – | – |
| cấp 101 +12 | 100 | 100 | 100 | 100 | 100 | 95 | 83 | 41 | – | – | – | – |
| cấp 101 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 83 | 54 | 4 | – | – |
| cấp 115 +8 | 100 | 100 | 100 | 100 | 100 | 83 | 54 | 4 | – | – | – | – |
| cấp 115 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 58 | 8 | – | – | – |
| cấp 115 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 70 | 4 | – | – |
| cấp 130 +8 | 100 | 100 | 100 | 100 | 100 | 95 | 66 | 8 | – | – | – | – |
| cấp 130 +12 | 100 | 100 | 100 | 100 | 100 | 95 | 91 | 75 | 16 | – | – | – |
| cấp 130 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 70 | 29 | – | – |
| cấp 150 +8 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 45 | – | – | – | – |
| cấp 150 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 83 | 45 | 4 | – | – |
| cấp 150 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 91 | 54 | 4 | – |
| cấp 151 +4 | 100 | 100 | 100 | 100 | 95 | 91 | 66 | 8 | – | – | – | – |
| cấp 151 +8 | 100 | 100 | 100 | 100 | 100 | 95 | 91 | 66 | 4 | – | – | – |
| cấp 151 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 95 | 70 | 29 | – | – |
| cấp 151 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 83 | 12 | – |
| cấp 151 +18 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 91 | 70 | – |
| cấp 170 +8 | 100 | 100 | 100 | 100 | 100 | 95 | 95 | 91 | 16 | 4 | 4 | – |
| cấp 170 +12 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 86 | 60 | 8 | – |
| cấp 170 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 87 | 54 | 4 |
| cấp 170 +18 | 100 | 100 | 95 | 95 | 95 | 95 | 95 | 95 | 95 | 95 | 62 | 4 |
| cấp 185 +8 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 54 | 8 | – | – |
| cấp 185 +12 | 100 | 100 | 100 | 100 | 100 | 95 | 95 | 95 | 91 | 66 | 12 | – |
| cấp 185 +16 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 45 | – |
| cấp 185 +18 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 83 | 16 |
| cấp 200 +8 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 100 | 95 | 58 | – | – |

- **Trâu hơn, đánh nhẹ hơn.** Đánh hộ hầu như lúc nào cũng Phản kịp tuyệt chiêu (4–8 lần mỗi trận) và hồi máu bằng viên tim, nên người thắng thường còn trên 80% máu, còn người
  thua thì chết vì vài nước liền bị sứ quân dồn đánh thường. Trận ngắn thì chuyện đó là xui, yếu cũng qua, đủ sức cũng chết. Vì thế máu sứ quân để cao cho trận dài: tầng 10–11 khoảng 40–50 nước,
  tầng 12 khoảng 55–65 nước, ai yếu thì không trụ nổi. Muốn chặt hơn nữa thì tăng máu trước, đừng tăng % của chiêu.
- **Cùng đời đồ thì khó tách.** Đồ chỉ đổi đời ở cấp 51, 101, 151: cấp 115 và 130, cấp 155, 170 và 185 có chỉ số gần bằng nhau, nên hai tầng kề nhau trong một đời đồ không thể
  chặn sạch người kém một bậc.
- **Trả Kim làm yếu mốc +18** (số đo 31/12, trước khi chỉnh). Trả tối đa 2 lần mỗi tầng thì lên tới đỉnh: cấp 200 +12 8%, +14 75%, +16 83%, +18 100% (12 lượt mỗi dòng), mỗi lượt trả trung bình 75–189 Kim, nhiều
  nhất 260. Muốn giữ chặt thì đặt số lần đánh tiếp của tầng 12 bằng 0 trong admin.
- Số lượt mỗi dòng còn ít nên lệch 10–20% là thường.

Mô phỏng nhanh khi chỉnh số: `trials::balance` (`floors_by_plus`, `runs_by_plus`). Người chơi trong mô phỏng kém hơn máy đánh thật nhiều (cấp 200 +16: 2% so với 53%, đo với số cũ), nên chỉ
dùng để so tầng này với tầng kia, số chốt phải đo trận thật.

## 4. Hình

- Tháp 12 tầng trong cửa sổ: chủ game chọn bản B (`design/ui-art/tower6`).
- Thẻ Quân Lệnh là lá bài đứng: 12 tranh, 3 khung theo bậc (gỗ, thép, son vàng) và mặt sau ở `design/ui-art/trial-cards`, đưa vào game bằng `install.py`; hình nhỏ dùng cho thẻ đang mang trong trận và bảng Hướng dẫn. Bản đầu bị chê "nhìn hơi AI" (31/12: tia nắng sau lưng, viền đen đều, đồ vật bóng như hình dán) nên vẽ lại: tranh tô theo tranh kỹ năng gốc, cận cảnh, nét cọ sáng trên nền tối.
- Bậc thẻ là số sao trên lá. Lá được đưa ra ghi "Nâng cấp" (thẻ đang mang, có số cũ và số mới) hay "Thẻ mới". Chia bài lật từ mặt sau; lá được chọn vào giữa, thẻ nâng cấp lật từ bậc cũ sang bậc mới (`TrialsCard.cs`).
- 12 sứ quân: dáng đứng đã vẽ. Bộ động tác đánh, trúng đòn: `design/mob-art/ai/trials12.py`.
- 12 phòng đánh, mỗi tầng một phòng: `design/ui-art/battle-bg/scripts/tower.py`.

## 5. Chủ game đã chốt

| Việc | Chốt |
|---|---|
| Tự đánh | chỉ có **Đánh hộ** từng trận; không tự leo: tự vào từng tầng, tự chọn thẻ, tự trả Kim |
| Quà | mỗi tầng một món ngẫu nhiên, thấy ngay; bấm nhận trong cửa sổ, qua 0:00 là mất, không gửi thư |
| Dừng hay leo tiếp | sau mỗi tầng: "Nhận hết quà" (dừng, quà vào túi ngay) hoặc "Tiếp tục" |
| Màn Vượt Tháp | không có nhân vật trên tháp (hình sứ quân của tầng kế nằm ở khung bên phải); góc phải đếm ngược tới 0:00; ghi hôm nay đang ở tầng mấy; quà, chiêu, cách phá tuyệt chiêu nằm trong nút "?" của từng tầng |
| Thua | trả Kim đánh tiếp: sứ quân giữ máu, người chơi đầy máu; giá và số lần riêng từng tầng (mặc định 2 lần). Không trả thì mất quà của tầng vừa qua |
| Cấp | không khoá tầng theo cấp; sức sứ quân cố định, tầng 1 vừa sức cấp 51, tầng 12 cần khoảng cấp 200 đồ +18 |
| Thẻ | 12 thẻ, 3 bậc, mang tối đa 3; cách một tầng mới ra thẻ; qua tầng nào cũng quay một lần, 30% trúng thì một thẻ đang mang lên bậc, trượt không mất gì; chỉ số thẻ hạ xuống |
| Chiêu | mỗi tầng một chiêu khác nhau; tầng 1–6 đơn giản, tầng 7 trở lên phải khác hẳn |

## 6. Còn lại

- Chủ game chơi thử, rồi chỉnh sức, giá Kim, quà.
- Chưa làm: EXP mỗi tầng, chấm đỏ nhắc, bảng xếp hạng tuần, danh hiệu cho người lên đỉnh.
- Phát hành: server + trang quản trị trước, app sau, rồi chủ game bật công tắc. Kiểm ba điều: production đã lưu bản sửa khoá `npcs` thì phải bỏ, không thì dòng
  "Vượt Tháp" của NPC 111 không hiện; app có ảnh mới nên dữ liệu tải sau phải sang đời mới (g6 → g7).
  Máy chủ nào đã lưu bản sửa khoá `trials` (số cũ của thẻ và sứ quân) thì bấm "Về mặc định" trước, rồi mới bật chế độ.
