# Tự động đánh quái

Server giữ giờ tự động của mỗi nhân vật; client (cửa sổ Tự động, thanh trên HUD, vòng tìm quái) ở
[docs/app/auto-fight-original.md](../../../docs/app/auto-fight-original.md). Code: `crates/core/src/auto/` (luật thuần),
`crates/server/src/handlers/auto.rs` (gói, đếm giờ), migration `0039_auto_time.sql`. Gói Auto 210 / AutoStatus 210 ở bảng
giao thức của README, như `c2s/1276` / `s2c/1276` của game gốc.

Nhãn: **[game gốc]** đọc từ client hay gói bắt được; **[project đặt]** server game gốc làm gì chưa đo (cần game chạy, mục
"Còn mở" của auto-fight-original), project tự chọn.

## Giờ tự động

**Không giới hạn** (`[auto].unlimited = true`, đang bật trong `world.toml` từ 04/12, người dùng chốt) [project đặt]: không đếm giờ, không
trừ miễn phí hay giờ Bùa, bắt đầu không bao giờ bị từ chối vì hết giờ, không thức dậy để chốt (không có lúc hết giờ; qua 0:00 không gửi
gì). AutoStatus gửi còn lại = `i64::MAX` (`auto::UNLIMITED_LEFT_MS`; không dùng `u64::MAX` vì client đọc thành −1 rồi kẹp về 0 = hết giờ): client hiểu là không giới hạn, không hiện giờ còn lại. Bùa Tự
Động vẫn cộng giờ, để dành cho khi tắt cờ. Đang chạy mà quản trị tắt cờ (sửa cấu hình lúc chạy) thì chỉ tính giờ từ lúc tắt:
khi cờ bật, mỗi lần `watch` dời đầu đoạn tới bây giờ. Các mục dưới là cách tính khi tắt cờ.

- **Còn lại** = phút miễn phí còn hôm nay + giờ của Bùa Tự Động [project đặt]. Gói `s2c/1276` của game gốc có ba số: còn lại,
  đã dùng miễn phí hôm nay, hạn miễn phí mỗi ngày [game gốc]; cách server gốc ghép chúng chưa đo.
- **Miễn phí mỗi ngày**: `[auto].free_minutes`, đặt lại lúc 0:00 giờ Việt Nam [game gốc: chữ "(đặt lại lúc 0:00)"]. Số phút là
  [project đặt] 60; gói bắt được của game gốc (nick còn 0 giờ) có hạn 0.
- **Chỉ trôi khi đang chạy** [game gốc: mô tả của Bùa Tự Động "Giờ chỉ trôi khi đang bật tự động"]. Trôi cả lúc trong trận.
  Tạm dừng là dừng ở server (client gửi gói dừng), nên không trôi.
- **Thứ tự trừ**: miễn phí của hôm nay trước, rồi giờ của Bùa [project đặt].
- **Chốt**: giờ đã chạy chỉ ghi vào database khi dừng, tạm dừng, bắt đầu lại, rời game, hết giờ, qua 0:00. Giữa hai lần chốt,
  server tính số còn lại từ lúc bắt đầu đoạn chạy, không ghi mỗi giây. Đoạn chốt vắt qua 0:00 (chốt trễ, hay thức dậy đúng
  0:00) cắt ở 0:00: phần trước trừ theo ngày cũ, phần sau theo ngày mới.

## Gói

- **Mở cửa sổ** (`[0]`): trả AutoStatus loại 0 với số giờ hiện tại (đang chạy thì gồm cả đoạn chưa chốt).
- **Bắt đầu** (`[1] n, mã quái × n, cờ`): kiểm theo thứ tự của client game gốc (`com.g.b.sqa.j()`), rồi thêm ba bước của server.
  Bị từ chối thì AutoStatus loại 1 có mã khác 0 và lời; client hiện lời bằng toast (game gốc: "Nếu chuỗi c khác rỗng thì hiện
  toast c"). Server không gửi Notice để khỏi báo hai lần.

  | Bước | Mã | Lời |
  |---|---|---|
  | đang trong trận | 4 | "Đang trong trận" [project đặt] |
  | không có quái | 1 | "Hãy chọn ít nhất một loại quái." [game gốc] |
  | cấp < `[auto].level` | 2 | "Đạt cấp n để dùng tự động." [game gốc] |
  | mã quái lạ hay không có điểm sinh ở bản đồ đang đứng | 5 | "Quái đã chọn không có ở bản đồ này." [project đặt] |
  | tầng Luyện Ngục mà không đeo nhẫn tầng đó trở lên còn độ bền ([luyen-nguc.md](luyen-nguc.md)) | 6 | "Cần đeo Nhẫn Luyện Ngục N trở lên còn độ bền để đánh quái ở đây" [project đặt] |
  | còn 0 | 3 | "Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ." [game gốc] |

  Được thì mã 0, đang chạy 1. Đang chạy mà bắt đầu lại (client chạy tiếp sau tạm dừng gửi lại gói này) thì chốt đoạn cũ rồi mở
  đoạn mới. Cờ kỹ năng, bình máu là việc của client; server đọc rồi bỏ qua.
- **Dừng** (`[2] lý do`): chốt, trả AutoStatus loại 2, đang chạy 0. Ba lý do (0 Dừng hay tạm dừng, 1 dừng có lời báo, 2 bấm "Tự
  chơi" trong trận) server xử lý như nhau. Dừng khi không chạy vẫn trả số giờ.
- **Server tự gửi** (loại 100):
  - Hết giờ: đang chạy 0, lời "Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ.". Client game gốc dừng khi nhận gói
    server tự gửi mà giờ không còn chạy [game gốc]; server gốc có gửi đúng lúc hết giờ không thì chưa đo.
  - Qua 0:00 lúc đang chạy: chốt vào ngày cũ, vẫn chạy, gửi số mới (miễn phí về lại đủ).
  - Rời bản đồ lúc đang chạy (qua cổng, bị đưa về): dừng, không lời (client tự báo "Đã rời bản đồ, dừng tự động" và tự gửi gói
    dừng).
  - Dùng Bùa Tự Động: số mới, giữ trạng thái chạy.
- Router thức dậy ở lúc hết giờ hay 0:00 đầu tiên sau lúc bắt đầu đoạn (cái nào tới trước), như đếm phút online của Phúc lợi.

## Bùa Tự Động

Món 727 "Bùa Tự Động 1 giờ" có `use = { auto_minutes = 60 }`: dùng ngoài trận cộng 60 phút vào giờ của Bùa, cộng dồn không
giới hạn [game gốc: mô tả món]. Notice "Đã dùng Bùa Tự Động 1 giờ: giờ tự động còn H:MM:SS" [project đặt], rồi AutoStatus loại
100. 728, 729 (8 giờ, 24 giờ) đã ngừng dùng ở game gốc, không có công dụng. Cửa hàng [Ken] chưa bán Bùa
([shops](shops.md), giá đo 1 Ken); bật bằng `tools/shops-from-docs.py`.

## Cấu hình

`[auto]` của `data/world.toml` (từ 08/12 sửa lúc chạy bằng khoá `auto`, màn Năng động & tự động › Giờ tự động,
[admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)):

| Khoá | Mặc định | Ý nghĩa |
|---|---|---|
| `level` | 10 (world.toml: 1) | cấp mở tự động (`sqg.g`, gói bắt được: 10); chủ game chọn 1 từ 09/12 (bật tự động từ cấp 1), client mặc định cũng 1 (`AutoFarmSpec.DefaultLevel`) |
| `free_minutes` | 0 (world.toml: 60) | phút miễn phí mỗi ngày, 0 là không có; tối đa 1440 |
| `unlimited` | false (world.toml: true) | không tính giờ (mục [Giờ tự động](#giờ-tự-động)) |

## Lưu

`character_welfare.auto_bought_ms`, `auto_day`, `auto_free_used_ms` (migration 0039), ghi trong transaction của
`update_player` như các cột Phúc lợi khác. `auto_day` khác hôm nay thì coi như chưa dùng miễn phí.

## Giao thức

Opcode mới (210), gói cũ không đổi nên `PROTOCOL_VERSION` giữ 3. Client cũ không gửi Auto. Client mới nối server cũ thì gói Auto
làm server đóng kết nối ("Opcode không hỗ trợ"), nên cần cập nhật server trước khi phát bản client có Tự động.
