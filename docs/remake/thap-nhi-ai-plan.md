# Thập Nhị Ải: kế hoạch (30/12/2026)

Trạng thái: **bước 0 đã làm xong trên nhánh `thap-nhi-ai`**, chờ chủ game chơi thử (cách chạy ở mục 13); chưa gộp main, chưa phát hành. Chủ game chốt 30/12: làm chế độ này, trọng tâm là phá chiêu, **được dùng auto**.
Chỗ ghi [đề xuất] là bản này tự đặt; mọi con số sẽ sửa được ở trang quản trị.

## 1. Tóm tắt

Mỗi ngày một lượt leo 12 ải, mỗi ải một sứ quân. Máu giữ từ ải này sang ải sau. Sứ quân báo trước tuyệt chiêu, người chơi
chọn **Đỡ** cho chắc hay **Phản** để ăn lớn. Qua ải thì chọn 1 trong 3 thẻ Quân Lệnh, chỉ có tác dụng trong lượt leo đó.

```
Xuất trận → đánh ải → thắng: chọn thẻ → (sau ải 3, 6, 9: Nghỉ quân hay Liều) → ải kế
                    → thua hay phá đủ 12 ải: hết lượt, quà theo số ải đã qua gửi qua thư
```

Làm **bước 0 trước** (3 sứ quân đánh hai vòng, 6 thẻ, hình có sẵn). Chủ game chơi thử thấy cuốn mới làm tiếp bước 1.

## 2. Luật

| Việc | Luật |
|---|---|
| Cấp vào | 30 [đề xuất, như Đấu Trường] |
| Lượt | 1 lượt mỗi ngày, ngày mới lúc 0:00 giờ Việt Nam; chưa bán thêm lượt [đề xuất] |
| Nơi mở | cửa sổ Thập Nhị Ải, mở từ Đội Trưởng Lê Dũng (NPC 111, Làng Thanh Khê) [đề xuất]; trận mở thẳng từ cửa sổ, không cần bản đồ riêng. Không mở được ở Đấu Trường, Tranh Bá, Tiễu phỉ, khu Công thành |
| Máu | máu riêng của lượt leo, bắt đầu đầy, lưu theo phần nghìn nên đổi đồ giữa chừng không được lợi máu; máu ngoài bản đồ không đổi |
| Nội lực, nộ | về 0 mỗi ải như trận thường |
| Bình | không dùng được; hồi máu bằng viên tim, kỹ năng và thẻ |
| Hồi sinh của cánh | nhiều nhất một lần **cả lượt leo**, không phải mỗi trận |
| Cấp quái | cấp người chơi lúc xuất trận, giữ tới hết lượt dù lên cấp giữa chừng |
| Thua, bỏ lượt | hết lượt leo; không mất EXP, không hao độ bền. Bỏ lượt là nút riêng, có hỏi lại |
| Đứng mạng, app ở nền | 10 giây không có gói nào (trong trận app gửi Ping mỗi 2 giây) thì dừng đồng hồ của trận, có gói lại thì chạy tiếp. Không thì server chờ tới 120 giây mới biết, người chơi mất vài lượt oan |
| Rớt mạng, tắt app giữa trận | server **cất trận**, vào lại thì đánh tiếp đúng chỗ đó, không giới hạn số lần. Cất đủ: bàn, máu, nội lực, nộ, hiệu ứng, lượt thêm, đã hồi sinh, chiêu, **số giây còn lại**. Không bốc lại giờ đòn kế, nếu không người ta ngắt mạng để né đòn Phạm Bạch Hổ |
| Server khởi động lại giữa trận | trận không còn trong bộ nhớ: đánh lại ải với máu lúc vào ải, không tính lỗi cho người chơi |
| Quản trị sửa số giữa lượt | trận đang đánh giữ số cũ, ải sau dùng số mới |
| Nghỉ giữa hai ải | được, lượt giữ tới 0:00; quá giờ thì chốt với số ải đã qua. Trận **đang đánh** lúc 0:00 được đánh xong và tính cho ngày cũ; trận **đang cất** thì huỷ |
| Mỗi lần vào ải | kiểm lại: không trong trận khác, không ở nơi cấm. Đang ở hàng chờ Đấu Trường vẫn vào được: như lúc đánh quái, đang trong trận thì chưa bị ghép. Đang leo thì Tự động ngoài bản đồ tạm dừng. Giữa hai ải nhân vật vẫn đứng trên bản đồ, nhận lời mời bình thường |
| Thưởng từng ải | EXP bằng **4 trận** thắng quái cùng cấp [đề xuất, xem mục 7]; không Xu, không đồ rơi; không tính nhiệm vụ ngày, điểm năng động |
| Nhắc | chấm đỏ khi hôm nay chưa leo hay lượt đang dở |

## 3. Phá chiêu

Sứ quân tụ chiêu trong **4 lượt**. Trên đầu hiện tên chiêu, số lượt còn lại và **hai thanh** cùng đếm:

| | Đỡ | Phản |
|---|---|---|
| Cần | 7 viên loại A | 6 viên loại B |
| Loại viên | viên có ích: âm dương, đào hay tim | viên thường không ai muốn ăn: giọt, sao hay vàng |
| Ăn thiếu | đòn yếu đi theo số viên: 5/7 thì chỉ chịu hai phần bảy | không được gì |
| Ăn đủ | chặn hết đòn | chặn hết đòn, sứ quân **mất lượt kế** và chịu **gấp đôi** sát thương tới hết lượt đó của người chơi |

Người chơi phải chọn: Đỡ cho chắc, Phản để ăn lớn, hay mặc kệ và đánh cho nhanh.

1. Mọi viên đúng loại mà **người chơi** làm vỡ đều tính, kể cả viên bị kiếm lửa, kỹ năng hay chuỗi rơi phá.
2. Lượt chỉ trừ khi chuyển sang quái. Lượt thêm không trừ, nên ghép 4 viên có lợi hẳn.
3. Nước vừa Phản thành công chưa được gấp đôi. Còn lượt thêm thì đánh hết lượt thêm, việc mất lượt áp lúc sắp sang quái.
4. Tụ chiêu **ngay lượt đầu**, xong một chiêu nghỉ 2 lượt rồi tụ chiêu sau, nên người mạnh hạ nhanh vẫn gặp ít nhất một chiêu.
5. Tuyệt chiêu trừ **55–70% máu tối đa** tuỳ ải (đo ở bước 0: 30% thì mặc kệ vẫn thắng), như đòn của boss lang thang: không hụt, không cản, không theo P.Thủ. Đánh
   thường của sứ quân vẫn theo công thức cũ.
6. **Trận tính giờ không có lượt**: chiêu thay cho đòn theo giờ kế tiếp, đồng hồ đếm giây thay số lượt. Chặn được thì đòn đó không đánh.
   Phản được thì thêm **15 giây** gây gấp đôi.
7. Các % sát thương của thẻ **cộng** với nhau rồi mới nhân, tổng tối đa +100%. Nếu nhân dồn (choáng, nộ, Tử Chiến, Thừa Thế, chí mạng)
   thì một nước có thể mạnh gấp khoảng 16 lần, hạ sứ quân ngay.

### Vì sao hai lối

Bản đầu chỉ có một thanh "ăn 9 viên hai loại". Mô phỏng cho thấy cách đó không bắt người chơi quyết định gì: cặp kiếm + tim thì cứ đánh
bình thường cũng tự phá, cặp giọt + sao thì lúc nào cũng nên phá.

Mô hình đơn giản **trước khi làm bước 0** (Đỡ 6 âm dương, Phản 7 sao, 1.200 trận mỗi ô, không có kỹ năng). Các số đang dùng lấy từ phép đo ở cuối mục này:

| Tuyệt chiêu | Máu lúc vào ải | Mặc kệ | Luôn Đỡ | Luôn Phản | Tuỳ máu |
|---|---|---:|---:|---:|---:|
| 25% | đầy | **89%** | 74% | 82% | 80% |
| 25% | 55% | 68% | 73% | 65% | **74%** |
| 30% | đầy | **79%** | 73% | 76% | 76% |
| 30% | 55% | 52% | **67%** | 52% | 65% |
| 40% | đầy | 54% | **67%** | 57% | 64% |
| 40% | 55% | 30% | **50%** | 33% | 47% |

- Cách tốt nhất **đổi theo máu còn lại và theo ải**: đó là điều cần có. Máu giữ qua ải nên người chơi lúc nào cũng phải cân.
- Số viên Phản rất nhạy: 6 viên thì Phản gần như luôn tốt nhất, 8 viên thì gần như không ai nên Phản. Bắt đầu từ 7.
- Phản hiện chưa tốt nhất ở ô nào. Mô hình **không có kỹ năng và nộ**, trong khi để dành chưởng cho lúc gấp đôi là cái lợi chính của Phản;
  trận trong mô hình cũng dài hơn thật. Chỉ dùng bảng để so cách chơi; bước 0 đo lại với kỹ năng, Phản vẫn thua thì tăng phần thưởng của nó.
- Đo lại ở bước 0 bằng luật thật của server, có kỹ năng và nộ: Đỡ 7, Phản 6, nghỉ 2 lượt, chiêu 55–70% thì mặc kệ kém hẳn (trung bình qua 3,9 ải,
  luôn Đỡ 5,0, luôn Phản 4,9, tuỳ máu 4,9; đồ vừa, trước khi tăng sức quái ở mục 10).
- Kỹ năng phá n ô trung bình được khoảng n/7 viên của một loại, nên một chưởng phá 16 ô giúp 2–3 viên cho mỗi thanh.

## 4. 12 sứ quân

Thứ tự ải và tuyệt chiêu là [đề xuất], tên theo sử. Phạm Bạch Hổ, Trần Lãm có đền thờ, nên lời thoại giữ kính trọng: thua là
"nhận thua, mở ải", không có cảnh chết.

| Ải | Sứ quân | Bài toán | Đổi luật bàn cờ |
|---|---|---|---|
| 1 | Ngô Nhật Khánh | chiêu nhẹ, dạy Đỡ và Phản | không |
| 2 | Kiều Thuận | chiêu hồi máu lớn thay vì đánh | không |
| 3 | Kiều Công Hãn | vào trận đầy nộ, ăn đào tăng nộ gấp đôi; Đỡ bằng đào nên hai bên tranh nhau | không |
| 4 | Nguyễn Thủ Tiệp | dựng khiên, phải phá khiên trước | không |
| 5 | Lý Khuê | hút nội lực | không |
| 6 | Nguyễn Khoan | gọi quân: mỗi lượt thêm một đòn nhỏ tới khi phá | không |
| 7 | Lữ Đường | đổi loại viên của hai thanh giữa chừng | không |
| 8 | Phạm Bạch Hổ | trận tính giờ, đòn càng lúc càng nhanh | không |
| 9 | Nguyễn Siêu | đặt bom đếm ngược lên bàn | **có** |
| 10 | Trần Lãm | dâng nước, khoá dần hàng dưới | **có** |
| 11 | Đỗ Cảnh Thạc | đòn rất nặng, thủ dày | không |
| 12 | Ngô Xương Xí | lần lượt dùng 3 chiêu của các ải trước | không |

"Có" nghĩa là phải sửa luật bàn cờ ở **cả** Rust và C#, vì client chạy lại từng lượt rồi so CRC. Hai ải này để bước 2; bước 1 dùng
tạm chiêu không đổi bàn.

**Sức quái**: dùng cách của Tiễu phỉ (chỉ số cấp 124 nhân `(cấp / 124)^pow`), nhân thêm hệ số từng ải. Hệ số do mô phỏng chọn, không
đoán. Quái của các ải khai trong `[trials]`, không đứng trên bản đồ nào và không vào danh sách quái thường.

## 5. Thẻ Quân Lệnh

Không gọi là Binh Phù để khỏi lẫn với món "Ẩn Binh Phù" (731, 732).

- Mỗi lần ra 3 thẻ khác nhau; server bốc và lưu ngay, thoát ra vào lại vẫn là 3 thẻ đó.
- **Mang tối đa 4 thẻ.** Chọn lại thẻ đang có thì lên **bậc 2** (mạnh gấp rưỡi, thẻ bậc 2 không ra nữa). Đủ 4 thẻ mà lấy thẻ mới thì phải
  bỏ một thẻ. Không giới hạn thì 11 lần chọn trong 12 thẻ, ai leo sâu cũng có bộ gần y như nhau.

| Thẻ | Bộ | Tác dụng [đề xuất] | Bước |
|---|---|---|---|
| Hỏa Công | Lửa | 25% kiếm mới là kiếm lửa (thường 10%); bàn chung nên quái cũng ăn được | 0 |
| Liên Hoàn | Lửa | nước được thêm lượt gây thêm 20% sát thương | 0 |
| Dưỡng Quân | Máu | qua ải hồi 25% máu | 0 |
| Tử Chiến | Máu | dưới 30% máu gây thêm 50% sát thương | 0 |
| Khí Thịnh | Chưởng | vào trận có sẵn 50 nội lực | 0 |
| Phá Trận | Chưởng | viên đúng loại tính 1,5 ở thanh Phản | 0 |
| Liệt Hỏa | Lửa | kiếm lửa nổ thì cộng nộ | 1 |
| Hỏa Trận | Lửa | vào trận bàn có sẵn 4 kiếm lửa | 1 |
| Huyết Thuẫn | Máu | máu hồi dư thành khiên | 1 |
| Phản Kích | Máu | khiên vỡ thì gây sát thương | 1 |
| Tiết Khí | Chưởng | kỹ năng tốn ít hơn 20% nội lực | 1 |
| Thừa Thế | Chưởng | kỹ năng đánh lúc sứ quân choáng thêm 50% sát thương | 1 |

12 thẻ này đều do server tính, không đổi luật bàn cờ. Dưỡng Quân và Khí Thịnh dễ thành thẻ lúc nào cũng nên lấy: bước 0 xem tỉ lệ chọn
rồi chỉnh.

Sau ải 3, 6, 9 cho **xem trước sứ quân và chiêu của ải kế**, rồi chọn một:

- **Nghỉ quân**: hồi 30% máu.
- **Liều**: ải kế mạnh hơn 25%; thắng thì lần chọn thẻ đó cả 3 thẻ đều là bậc 2, và thêm quà.

## 6. Auto

| Việc | Khi bật "Tự leo" |
|---|---|
| Đánh | dùng thuật toán tự đánh đang có (`AutoAi`), giữ nguyên nhịp đánh |
| Đỡ, Phản | chọn theo máu còn lại và số viên còn thiếu; để dành chưởng cho lúc gấp đôi. `AutoAi` xếp nước theo hạng cứng (`EatRank`) trước rồi mới tới điểm, nên phải **thêm hạng** cho nước hoàn thành Đỡ hay Phản, cộng điểm thôi thì không ăn thua |
| Máu | tim luôn có giá trị vì máu còn dùng cho ải sau (trận tính giờ `AutoAi` đang cho tim bằng 0 lúc an toàn) |
| Học sát thương | không học từ đòn lúc gấp đôi, đòn có thẻ và tuyệt chiêu, để số đã nhớ cho trận thường không sai |
| Bình | tắt |
| Thẻ | người chơi chọn trước bộ ưa thích; máy lấy thẻ của bộ đó, không có thì theo thứ tự mặc định; đủ 4 thẻ thì ưu tiên lên bậc |
| Nghỉ quân / Liều | luôn Nghỉ quân |
| Sang ải | tự đi tiếp tới khi hết lượt; bị từ chối vào ải thì dừng và báo; tắt được bất cứ lúc nào để tự đánh |

- Tên là **Tự leo**, tách khỏi "Tự động" (ngoài bản đồ) và "Đánh hộ" (một trận).
- Không cố ý làm auto kém. Mức nhắm tới: auto ải 6–8, đánh tay khéo thêm 2–3 ải.
- Gói 370 báo cờ Tự leo để lịch sử trận ghi là đánh tự động; không thì cảnh báo `fast_actions` thấy nhịp đều như máy và nghi oan người chơi.
- Bảng xếp hạng tính chung. Server chỉ biết chắc nước đi; cờ auto do client báo nên không dùng để chia bảng.

## 7. Quà

Hai phần:

- **EXP** cộng ngay khi qua ải, bằng 4 trận thắng quái cùng cấp: chỉ EXP gốc, không tính giọt, sao, thú cưng, x2, sự kiện; đang khoá EXP
  (Ẩn Binh Phù) thì 0. Phá đủ 12 ải được cỡ 48 trận. Cùng thời gian đó (20–26 phút, mục 10) cày Luyện Ngục được khoảng 35–45 trận quy
  đổi, nên người leo không thiệt.
- **Vật phẩm khoá** theo mốc, cộng dồn, gửi **một thư** khi hết lượt. **Không phát Xu**: Xu không khoá được, phát mỗi ngày thì lập nhiều
  nick phụ để gom.

Số ban đầu [đề xuất], ít hơn thưởng ngày của Đấu Trường cùng bậc (bậc 30–50 đang có 5 Đá cấp 4, bậc 51–100 có 10 Đá cấp 5):

| Mốc | 30–50 | 51–100 | 101–150 | 151+ |
|---|---|---|---|---|
| 3 ải | 1 Đá cấp 4 | 1 Đá cấp 5 | 1 Đá cấp 5 | 2 Đá cấp 5 |
| 6 ải | 1 Đá cấp 4 | 1 Đá cấp 5 | 2 Đá cấp 5 | 2 Đá cấp 5 |
| 9 ải | 1 Đá cấp 4 | 1 Đá cấp 5 | 2 Đá cấp 5 | 3 Đá cấp 5 |
| 12 ải | 1 Đá cấp 4 | 2 Đá cấp 5 | 3 Đá cấp 5 | 4 Đá cấp 5 |

Lần đầu phá đủ 12 ải: một danh hiệu (bước 3).

## 8. Làm thế nào

### Server (`game-server/`)

| Phần | Việc |
|---|---|
| Luật thuần | module mới `crates/core/src/trials/`: lượt leo, chiêu, thẻ, quà, cấu hình; thời gian và số ngẫu nhiên truyền vào để test |
| `core/src/battle/` | `Battle` thêm trạng thái ải (chiêu, thẻ) dạng tuỳ chọn; trận thường không có thì chạy y như cũ. Móc ở `play`, `cast`, lúc chuyển lượt, `mob_turn`, `timed_blow`. Mất lượt đi bằng BattleSkip bên quái như choáng của trận thường; bước 0 chạy thật với server thì client nhận lượt lại ngay |
| `match3` | tỉ lệ kiếm lửa thành tham số của `RandomRefill`, mặc định 0,1. Client nhận danh sách viên rơi từ server nên không phải đổi |
| `handlers/fight` | mở trận với spawn 0 như tỷ thí NPC; `Fight` giữ vé của ải, trận tính giờ bật theo vé (spawn 0 không được coi là Luyện Ngục hay boss). `next` đang tra lại quái theo mã để lấy kỹ năng, độ khôn: phải dùng quái của ải. `finish` rẽ nhánh **trước** `act` để không ghi máu, EXP thua, độ bền ra ngoài, nhưng **vẫn phải** gửi BattleEnd và CharacterInfo (hộp kết quả chờ gói này), ghi lịch sử, gửi lại danh sách quái, cộng EXP. `use_item` từ chối |
| Cất trận | `abandon` cất trận vào bộ nhớ trước khi phiên cũ đóng; rớt giữa lượt quái hay khi đã có kết quả thì chạy nốt rồi mới cất. Gói Flee trong trận ải cũng là cất trận, vì client tự gửi Flee khi nhận trận lúc bản đồ chưa sẵn: tính là đầu hàng thì mất cả lượt leo |
| `router.rs` | khai gói 370 là gói trong game; trong trận chỉ nhận lệnh hỏi trạng thái và bỏ lượt |
| Lưu | migration kế tiếp (hiện `0007`): bảng lượt leo theo nhân vật (ngày, ải, máu phần nghìn, cấp, thẻ, 3 thẻ đang chờ chọn, đã dùng hồi sinh, đã gửi quà). Ghi lúc vào ải và lúc xong ải |
| Thư quà | khoá thư theo nhân vật + ngày để không gửi hai lần; lượt bỏ dở chốt khi sang ngày, đăng nhập hay mở cửa sổ |
| Cấu hình | `[trials]` của `world.toml`, khoá `trials` ở trang quản trị; công tắc mặc định **tắt** |

**Gói mới** (khối 370–379 còn trống), không đổi byte của gói cũ nên giữ giao thức 1:

| Gói | Nội dung |
|---|---|
| C2S 370 Trials | hỏi trạng thái (app mới gửi lúc vào game), xuất trận, vào ải, **đánh tiếp** trận đang cất, chọn / bỏ thẻ, Nghỉ quân / Liều, bỏ lượt, cờ Tự leo |
| S2C 370 TrialInfo | trạng thái lượt leo, ải, máu, thẻ đang có, 3 thẻ chờ chọn, có trận đang cất hay không |
| S2C 371 TrialCharge | chiêu đang tụ, hai thanh đã ăn / cần, lượt hay giây còn lại, đang gấp đôi. Gửi **ngay trước** gói trận nó đi kèm, client gắn vào gói trận kế tiếp |

Vào lại game: server chỉ gửi TrialInfo báo có trận đang cất. Client gửi "đánh tiếp" khi bản đồ đã sẵn, server mới gửi BattleStart, kèm
TrialCharge mang những gì BattleStart không có (lượt thêm, đã hồi sinh).

Tuyệt chiêu ở trận theo lượt đi bằng BattleCast với mã kỹ năng quái có sẵn (1004, 4003, 1005; đã chạy ở bước 0), trận tính giờ bằng BattleBlow.

Server biết app mới nhờ gói hỏi trạng thái lúc vào game. Kết nối chưa gửi gói đó mà chọn dòng NPC thì nhận câu "Cần cập nhật game để vào Thập Nhị Ải".

### Client (`games/`)

| Phần | Việc |
|---|---|
| Cửa sổ | `TrialsWindow`: 12 ải, máu, thẻ đang có, quà mốc, nút Xuất trận, Tự leo |
| Chọn thẻ | hộp 3 thẻ sau mỗi ải, kèm bỏ thẻ, Nghỉ quân / Liều và xem trước ải kế ở ải 3, 6, 9 |
| NPC | icon cho dòng mới trong `ServerTextSpec`, sửa `test/npc-menu-labels.test.ts`; server gửi gói đóng hộp chờ khi mở cửa sổ |
| Trong trận | hai thanh Đỡ, Phản trên sứ quân, viên cần ăn viền sáng hai màu trên bàn, chữ "Đỡ!", "Phản!", hàng thẻ nhỏ; ẩn nút Túi. Màn ngang và màn dọc |
| Auto | `AutoAi` nhận trạng thái chiêu; bộ điều khiển Tự leo giữa các ải |

### Trang quản trị

Một trang Thập Nhị Ải: công tắc, cấp vào, sức từng ải, chiêu (loại viên và số viên của Đỡ, Phản, số lượt, sức đòn), thẻ, quà mốc; thống kê bao
nhiêu người dừng ở từng ải để chỉnh độ khó; nút **đặt lại lượt hôm nay** cho một nhân vật (để thử và để đền khi lỗi). Lịch sử trận ghi các
trận ải tách khỏi quái thường, để không làm sai thống kê và cảnh báo có sẵn.

## 9. Các bước

| Bước | Làm gì | Xong khi |
|---|---|---|
| **0. Chơi thử** | 3 sứ quân Đỗ Cảnh Thạc, Kiều Công Hãn, Lữ Đường **đánh hai vòng (6 ải)**, vòng sau mạnh hơn; Đỡ và Phản; 6 thẻ, mang tối đa 3; Nghỉ quân / Liều sau ải 3; auto biết Đỡ, Phản. Phạm Bạch Hổ để bước 1 vì trận tính giờ cần luật riêng; giao diện đơn giản, hình quái có sẵn; chưa lưu database, chưa cất trận khi rớt mạng, chưa có quà, leo lại bao nhiêu lần cũng được. Nhánh riêng, server chạy tại máy, chưa gộp main | chủ game chơi cả tay lẫn auto rồi quyết định làm tiếp, đổi hay dừng |
| **1. Bản đầy đủ** | 12 ải (ải 9, 10 dùng chiêu tạm), 12 thẻ, Nghỉ quân / Liều, lưu lượt, quà, trang quản trị, giao diện hoàn chỉnh, cân bằng | mọi test đạt, mô phỏng đạt mục 10, review xong; phát hành với công tắc tắt |
| **2. Hình và bàn cờ** | vẽ 12 sứ quân (skill mob-art), thẻ (icon-art), chủ game duyệt hình trước; bom và khoá ô ở Rust + C# + auto | test bàn cờ hai bên ra cùng CRC |
| **3. Thi đua** | bảng xếp hạng tuần theo 4 bậc cấp như Đấu Trường, xếp theo số ải rồi tổng số lượt ít hơn; danh hiệu | |

Phát hành: server + trang quản trị trước, app sau, rồi chủ game bật công tắc. Kiểm trước khi phát:

- Production đã lưu bản sửa khoá `npcs` thì dòng "Thập Nhị Ải" của NPC 111 không hiện, phải bỏ bản sửa đó.
- App có ảnh mới trong HudArt thì dữ liệu tải sau phải sang đời mới (g6 → g7, có thể đi chung với menu NPC).

## 10. Cân bằng và kiểm tra

- **Mô phỏng**: `core/src/sim` hiện chỉ đánh một trận, phải viết thêm phần chạy cả lượt leo ở cấp 30, 60, 100, 150 với ba mức đồ (yếu, vừa, mạnh). `AutoAi` bên C# chạy riêng, vì đó
  mới là auto người chơi dùng.
- **Đích**: đồ vừa dừng ở ải 4–6 khi không để ý chiêu, ải 6–8 với auto; chỉ đồ mạnh phá đủ 12 ải. Không thẻ nào khiến lượt leo đi
  xa hơn hẳn các thẻ khác.
- **Test bắt buộc**: trận thường ra kết quả y như trước khi thêm trạng thái ải; rớt mạng rồi vào lại đúng bàn, đúng chiêu; server khởi động lại giữa trận;
  sang ngày giữa trận; không gửi quà hai lần; thoát ra không đổi được 3 thẻ; máu, EXP, độ bền ngoài bản đồ không đổi.
- **Thời gian [ước tính]**: agent chạy thử nhịp auto của client được 6,84 giây một vòng (mình + quái). Nhắm **12–16 vòng mỗi ải** (khoảng 2 chiêu),
  tức 1,4–1,8 phút; 12 ải cùng lúc chọn thẻ khoảng 20–26 phút. Nghỉ giữa hai ải được nên không phải chơi một mạch.
- **Trận tính giờ**: auto đi được khoảng 8 nước giữa hai đòn.
- **Đo ở bước 0**: thời gian một ải (đánh tay và auto), tỉ lệ Đỡ / Phản / mặc kệ và cách nào thắng nhiều hơn, thẻ nào luôn được
  chọn, số chiêu gặp mỗi ải ở đồ yếu và đồ mạnh.

- **Đã đo ở bước 0** (30/12, `AutoAi` thật của app đánh với server thật qua `NetTrialsTests`, nhân vật cấp 124 mặc bộ cấp 101, 5 lượt mỗi mức):
  bộ số đầu quá dễ, đồ vừa qua đủ 6 ải cả 5 lượt; tăng máu quái 1,25 lần và công 1,6 lần thì đồ +0 qua 3–5 ải (trung bình 4), đồ +7 qua đủ 3/5 lượt,
  đồ +10 phẩm 3 qua đủ 5/5. Mỗi ải 4–48 nước, phần lớn 10–20. Mẫu nhỏ, chỉ để chọn số cho lần chơi thử.

## 11. Rủi ro

| Rủi ro | Cách giữ |
|---|---|
| 12 ải quá dài | đo ở bước 0; dài quá thì giảm máu quái, không giảm nhịp auto |
| Có một cách chơi luôn tốt nhất | chỉnh số viên Phản, sức đòn theo từng sứ quân; đo ở bước 0 |
| Phá chiêu hên xui | Đỡ thiếu vẫn giảm đòn; Phản là phần tự chọn mạo hiểm |
| Hỏng trận thường | trạng thái ải tuỳ chọn, test so kết quả cũ |
| Đồ quá mạnh nên hạ xong trước khi chiêu có nghĩa | tụ chiêu ngay lượt đầu, trần % sát thương, máu ải cuối cân theo đồ mạnh |
| Quà làm mất giá đồ, nick phụ gom quà | không phát Xu, vật phẩm khoá, theo dõi số quà phát ra |
| Leo thì thiệt EXP so với đi cày | EXP mỗi ải, chỉnh ở trang quản trị |
| Người chơi không hiểu phá chiêu | ải 1 nhẹ và có lời chỉ dẫn lần đầu; viên cần ăn sáng lên |

## 12. Chủ game chốt

| # | Câu hỏi | Đang chọn |
|---|---|---|
| 1 | Tự động | **đã chốt: có** |
| 2 | Tên sứ quân | tên thật theo sử [đề xuất] |
| 3 | Bán thêm lượt bằng Kim | chưa bán [đề xuất] |
| 4 | Quà | mục 7: EXP + đá khoá, không Xu [đề xuất] |
| 5 | Nơi vào | Đội Trưởng Lê Dũng [đề xuất] |

## 13. Chơi thử bước 0

Công tắc `[trials] enabled` trong `game-server/data/world.toml` mặc định tắt. Chạy tại máy, trong thư mục `game-server` của nhánh:

```
sed '/^\[trials\]$/,/^npc/ s/^enabled = false/enabled = true/' data/world.toml > data/world.trials.toml
cargo run -- --data data/world.trials.toml
```

Rồi mở app trỏ vào `tcp://127.0.0.1:7777`, đến Đội Trưởng Lê Dũng ở Làng Thanh Khê, chọn "Thập Nhị Ải". Nhân vật cần từ cấp 30.

Chưa có ở bước 0: lưu lượt leo (tắt server là mất), đánh tiếp khi rớt mạng (rớt là hết lượt leo, xuất trận lại được), quà, EXP, trang quản trị, hình riêng cho sứ quân, giới hạn
một lượt mỗi ngày.
