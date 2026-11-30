# Dữ liệu và lựa chọn của màn tạo nhân vật

Gói **s2c/8** đầy đủ đã bắt được ngày 29/11 (CO1, tài khoản chưa có nhân vật): **18 mục**, mỗi giới **5 khuôn mặt, 3 kiểu tóc, 15 màu tóc, 5 màu da**, cộng 2 giới tính và 3 hệ do client đặt sẵn. Mỗi giới có 5 × 3 × 15 × 5 × 3 = 3.375 tổ hợp, hai giới 6.750. Unity hiện đúng tên, thứ tự, tấm và bảng màu của gói này. [Toàn bộ gói](#toàn-bộ-gói-2911) · [Hex 80 byte đầu của mẫu 20/11](events/02-login.md#s2c8)

## Sáu hàng người chơi nhìn thấy

Chỉ số hàng dưới đây lấy từ mảng tiêu đề trong client 1.1.1. Bản đo giao diện 1.1.2 cho cùng thứ tự. Chỉ số lựa chọn trên giao diện tính từ 0.

| Hàng gốc | Nguồn và thứ tự trong game | Dữ liệu Unity hiện tại |
|---|---|---|
| 0 · Giới Tính | Client đặt sẵn 0 Nam, 1 Nữ | Khớp cả tên và thứ tự |
| 1 · Hệ | Client đặt sẵn Hỏa, Lôi, Thủy. Chọn ô 0, 1, 2 lần lượt gửi mã 1, 2, 4 | Khớp tên và mã. Unity lưu Hệ ở hàng nội bộ 5 |
| 2 · Khuôn Mặt | Lấy tên từng mục mặt của giới đang chọn, giữ thứ tự trong dữ liệu nhận | Khớp: 5 mặt mỗi giới, tên và thứ tự như s2c/8 |
| 3 · Kiểu Tóc | Lấy tên từng mục tóc của giới đang chọn | Khớp: 3 tóc mỗi giới, tên và thứ tự như s2c/8 |
| 4 · Màu Tóc | Khi dựng danh sách theo giới, game lấy tên màu từ mục tóc đầu. Khi áp màu, game truy cập danh sách màu của tóc đang chọn | Khớp: một danh sách chung 15 ô, tên và màu như s2c/8 (mọi kiểu tóc có cùng 15 tên, cùng màu) |
| 5 · Màu Da | Lấy danh sách màu của mục thân theo giới | Khớp: 5 ô Vàng, Trắng, Đen, Tái, Đỏ (hai giới giống nhau) |

Unity hiển thị đúng thứ tự nhờ `DisplayOrder`. Thứ tự lưu nội bộ của Unity và server Rust là giới, mặt, tóc, da, màu tóc, hệ. Dùng chỉ số hàng của Unity để gọi thẳng hàm gốc sẽ gán nhầm lựa chọn. [Mã Unity](../../games/Assets/Games/Core/Auth/CharacterOptions.cs) · [Bản đo 1.1.2](../../captures/cc1-2026-11-29/layout.out)

## Gói danh sách từ server · s2c/8

Hàm nhận `com.mh.sqpr.i(sqk)` trong client 1.1.1 đọc một danh sách phẳng các mục ngoại hình. Số và độ dài nhiều byte dùng big-endian. `string` có độ dài i32 tính theo byte UTF-8. `bytes` có độ dài i32 rồi đến số byte tương ứng. Bố cục dưới đây đọc từ native và được đối chiếu với phần đầu mẫu thực tế.

```text
i32 số mục
lặp theo số mục
    byte loại                 0 tóc, 1 mặt, 2 thân
    i32 mã tấm
    string tên mục
    byte giới                 0 vào nhóm nam, khác 0 vào nhánh nữ của hàm đọc
    i32 mã bảng màu mặc định
    bytes bảng màu mặc định   4 byte ARGB mỗi màu
    string tên màu mặc định
    i32 số biến thể
    lặp theo số biến thể
        i32 mã bảng màu
        string tên màu
        bytes bảng màu
```

Một mục `sqeq` giữ mã tấm, tên, giới, bảng màu gốc `d`, bảng màu đang chọn `e` và mảng biến thể `f`. Mỗi `sqer` giữ mã, tên và mảng màu. Hàm đọc đưa màu mặc định vào ô đầu của danh sách trong bộ nhớ. Khi đọc các biến thể, nó so mã với mã mặc định để tránh thêm mục cùng mã lần thứ hai. Một mã như `100`, một vị trí UI như `0` và số màu `1` quan sát trong gói người chơi là ba giá trị có vai trò riêng. [Kiểu mục](../../captures/apk-1.1.1/jadx/sources/com/mh/sqeq.java) · [Kiểu bảng màu](../../captures/apk-1.1.1/jadx/sources/com/mh/sqer.java)

Hàm đọc chia mục theo giới và loại, giữ thứ tự gặp trong từng nhóm. Hàm nạp màn `sqda.a` nhận sáu mảng theo thứ tự **tóc nam, mặt nam, thân nam, tóc nữ, mặt nữ, thân nữ**. Màn lưu hai danh sách tóc vào `p`, hai danh sách mặt vào `q` và lấy mục thân đầu tiên của mỗi giới vào `r`. Script chụp ảnh từng truyền sáu bộ giả theo giả định mỗi tham số là một hàng trên form. Ảnh đó xác minh được bố cục, còn tên gán thử phải đối chiếu với gói thật. [Hàm nạp màn](../../captures/apk-1.1.1/jadx/sources/com/mh/sqda.java) · [Script dựng mẫu](../../.claude/skills/mock-ui/scripts/frida/creation-character.js) · [Ghi chú ảnh](../../captures/cc1-2026-11-29/README.txt)

<a id="toàn-bộ-gói-2911"></a>

### Toàn bộ gói 29/11

Bắt ngày 29/11/2026: bot TS ([client.ts](../../src/net/client.ts)) đăng nhập tài khoản mới chưa có nhân vật, máy chủ Thanh Khê; sau `c2s/9` server trả `s2c/8` 4.008 byte, bot dừng ở đó, không gửi gói tạo nhân vật. Bố cục trên đọc hết đúng 4.008/4.008 byte. 80 byte đầu trùng từng byte với mẫu 20/11. Gói và bản giải ở `captures/co1-2026-11-29/` (`bot-login.jsonl`, `s2c8-items.json`, không đưa lên git). [Đo 1 lần]

Thứ tự mục trong gói (cột “#”), loại, giới, tấm, tên; mã bảng mặc định; số biến thể:

| # | Loại | Giới | Tấm | Tên | Mã mặc định | Biến thể |
|---:|---|---|---:|---|---:|---:|
| 1 | tóc | nam | 50100 | Ngố | 100 | 15 |
| 2 | tóc | nam | 50400 | Nhím | 101 | 15 |
| 3 | tóc | nam | 50500 | Thư Sinh | 102 | 15 |
| 4 | tóc | nữ | 50000 | Đuôi Gà | 103 | 15 |
| 5 | tóc | nữ | 50200 | Ngắn | 104 | 15 |
| 6 | tóc | nữ | 50300 | Búi | 105 | 15 |
| 7 | mặt | nữ | 60000 | Dễ Thương | 106 | 1 |
| 8 | mặt | nữ | 60100 | Chất Phác | 207 | 1 |
| 9 | mặt | nữ | 60200 | Vui Vẻ | 308 | 1 |
| 10 | mặt | nam | 60300 | Khôi Ngô | 409 | 1 |
| 11 | mặt | nam | 60400 | Vui Vẻ | 510 | 1 |
| 12 | mặt | nam | 60500 | Chất Phác | 611 | 1 |
| 13 | mặt | nam | 60600 | Đa Nghi | 712 | 1 |
| 14 | mặt | nam | 60700 | Kiên Định | 813 | 1 |
| 15 | mặt | nữ | 60800 | Kiên Định | 914 | 1 |
| 16 | mặt | nữ | 60900 | Ngây Thơ | 1015 | 1 |
| 17 | thân | nam | 99000 | Vàng | 116 | 5 |
| 18 | thân | nữ | 99000 | Vàng | 117 | 5 |

- **Tóc:** mỗi mục có 15 biến thể, biến thể đầu trùng mã mặc định. Mã biến thể = 100 × số màu + (số thứ tự mục tóc − 1): Ngố 100, 200 … 1500; Búi 105, 205 … 1505. Tên 15 màu giống nhau ở mọi tóc: **Đen, Bạc, Xám, Đỏ, Cam, Vàng, Hồng, Nâu, Xanh dương, Xanh da trời, Xanh xám, Xanh ngọc lam, Xanh lá, Xanh neon, Tím**. Đen mang 9 màu gốc (giữ màu vẽ), 14 màu kia mỗi màu một ARGB, đúng bảng “Tất cả màu đã quan sát” bên dưới.
- **Mặt:** một biến thể, tên trùng tên mặt, “bảng màu” 3 phần tử `00000001 00000002 00000003` (không phải màu). Hàng mặt không có màu để chọn.
- **Thân (màu da):** 5 biến thể **Vàng** (5 màu gốc, giữ màu vẽ), **Trắng** FFE9D4, **Đen** A27A4B, **Tái** E2E1E6, **Đỏ** FF925C; mã 116, 216 … 516 cho nam, 117 … 517 cho nữ.
- Hàm đọc chia mục theo giới và loại (xem trên), nên thứ tự mặt nữ trên màn là Dễ Thương, Chất Phác, Vui Vẻ, Kiên Định, Ngây Thơ dù mục 15–16 nằm sau các mặt nam.

### Đọc toàn bộ 80 byte đã lưu

| Offset thập phân, tính từ 0 | Nội dung | Giá trị đọc được |
|---|---|---|
| 0–3 | Số mục ngoại hình | 18 |
| 4 | Loại mục đầu | 0, tóc |
| 5–8 | Mã tấm | `00 00 C3 B4` = 50100 |
| 9–17 | Độ dài 5 và 5 byte UTF-8 | Ngố |
| 18 | Giới | 0, nam |
| 19–22 | Mã bảng mặc định | 100 |
| 23–62 | Độ dài 36 và 36 byte màu | 9 màu ARGB của tóc, liệt kê bên dưới |
| 63–70 | Độ dài 4 và 4 byte UTF-8 | Đen |
| 71–74 | Số biến thể trong mục tóc này | 15 |
| 75–78 | Mã của biến thể đầu tiên | 100, trùng mã mặc định |
| 79 | Byte đầu của độ dài tên biến thể | `00`. Ba byte độ dài tiếp theo và phần sau đều thiếu |

Như vậy chuỗi byte `C3 B4` thuộc **số tấm**. “Khôi Ngô” trong ghi chép cùng ngày là mặt nam đầu tiên (tấm 60300), như gói 29/11 cho thấy. [Mẫu hex](events/02-login.md#s2c8) · [Ghi chép ngày 20/11](apk-1.1.0.md)

## Tóc, mặt và thân

Vị trí trên màn (tính từ 1) theo gói s2c/8 ngày 29/11. Cùng các tấm này xuất hiện trong dữ liệu `s2c/1167` của 237 người chơi, mỗi tấm đúng nhóm giới của nó.

| Vị trí | Tóc nam | Tóc nữ | Mặt nam | Mặt nữ |
|---:|---|---|---|---|
| 1 | 50100 · Ngố | 50000 · Đuôi Gà | 60300 · Khôi Ngô | 60000 · Dễ Thương |
| 2 | 50400 · Nhím | 50200 · Ngắn | 60400 · Vui Vẻ | 60100 · Chất Phác |
| 3 | 50500 · Thư Sinh | 50300 · Búi | 60500 · Chất Phác | 60200 · Vui Vẻ |
| 4 | — | — | 60600 · Đa Nghi | 60800 · Kiên Định |
| 5 | — | — | 60700 · Kiên Định | 60900 · Ngây Thơ |

Hai giới dùng thân 99000, mỗi giới một mục thân: 6 tóc + 10 mặt + 2 thân = 18 mục. [Dữ liệu ngoại hình](character-sprites.md#giới-tính) · [Script đọc người chơi](../../.claude/skills/mock-ui/scripts/players.py)

## Tất cả màu đã quan sát

Số thứ tự trong bảng là số màu ghi trong **s2c/1167**. Các ô sáu chữ số là RGB, đều có alpha `FF`. Cột Rust liệt kê chính xác tên và màu server của dự án trả về ở vị trí tương ứng. Dấu gạch biểu thị danh sách đó đã hết.

| Số | Tóc gốc / Unity (tên s2c/8) | Tóc Rust | Da gốc / Unity (tên s2c/8) | Da Rust |
|---:|---|---|---|---|
| 1 | Đen · giữ 9 màu | Đen · 2B1B10 | Vàng · giữ 5 màu | Sáng · F6D7BC |
| 2 | Bạc · D1F9FF | Nâu đậm · 5A3A22 | Trắng · FFE9D4 | Hồng · F1C9A5 |
| 3 | Xám · 82817E | Nâu · 9C6B3C | Đen · A27A4B | Ngăm · E0AC84 |
| 4 | Đỏ · CA1C19 | Vàng · D8C08A | Tái · E2E1E6 | Nâu · C68B62 |
| 5 | Cam · D35616 | Đỏ · 8E2F2F | Đỏ · FF925C | Đậm · 8D5A3B |
| 6 | Vàng · D8CE27 | Lam · 3A3F6B | — | — |
| 7 | Hồng · EA2783 | Bạc · B9B9C2 | — | — |
| 8 | Nâu · 7D2909 | — | — | — |
| 9 | Xanh dương · 335AA3 | — | — | — |
| 10 | Xanh da trời · 49D2FF | — | — | — |
| 11 | Xanh xám · 355C52 | — | — | — |
| 12 | Xanh ngọc lam · 3BB4B2 | — | — | — |
| 13 | Xanh lá · 278821 | — | — | — |
| 14 | Xanh neon · 43D540 | — | — | — |
| 15 | Tím · B934B7 | — | — | — |

- **Bảng tóc mặc định** gồm `FF525252 FFBFBFBF FFFFFFFF FFA8A8A8 FFBDC3FF FF3A3B59 FF262640 FF56566C FF77778D`, theo đúng thứ tự byte của mục Ngố.
- **Bảng da mặc định** gồm `FFF2F2F2 FFFED3BA FF963903 FFFB650E FFFC9255`, đọc từ ngoại hình người chơi và trùng mục thân của s2c/8.
- **Dải tô ảnh** có 256 giá trị mỗi màu đích. Đối chiếu toàn bộ 14 dải tóc và 4 dải da trong Unity với bản trích 1.1.2 cho kết quả **4.608/4.608 giá trị RGB khớp**. Hai lựa chọn giữ màu gốc dùng trực tiếp màu vẽ trên ảnh. [Dữ liệu 18 dải](../../captures/cc1-2026-11-29/ramps2.json) · [Bảng Unity](../../games/Assets/Games/Core/Art/Recolor.GameRamps.cs) · [Bảng Rust](../../game-server/crates/core/src/characters/mod.rs)

Các tổ hợp tóc và số màu thực sự xuất hiện trong mẫu người chơi được liệt kê dưới đây. Việc một số màu vắng mặt trong mẫu của từng kiểu tóc chưa chứng minh game cấm tổ hợp ấy. Cả hai giới đều có người dùng đủ các số màu da 1–5 khi gộp theo giới.

| Tấm tóc | Số màu quan sát trong s2c/1167 |
|---:|---|
| 50000 | 1, 2, 3, 4, 7, 8, 9, 10, 13, 14, 15 |
| 50100 | 1, 2, 3, 4, 5, 9, 10, 12, 13, 14 |
| 50200 | 2, 3, 7, 10 |
| 50300 | 1, 2, 3, 4, 7, 8, 9, 10, 11, 13, 14, 15 |
| 50400 | 1, 2, 3, 4, 6, 7, 8, 9, 10, 12, 14, 15 |
| 50500 | 2, 3, 4, 5, 10, 12, 13, 15 |

## Khi bấm “Vào game”

Client 1.1.1 kiểm độ dài tên 5–15 qua `String.length()`. Hàm của màn chọn mục tóc, mặt và thân theo giới, đổi vị trí hệ sang mã 1/2/4 rồi chuyển sang hàm dựng gói. Hàm dựng tạo gói **c2s/8**. Trường theo thứ tự ghi trong native như sau.

```text
byte giới
byte mã hệ
string tên nhân vật
i32 mã tấm tóc,  i32 mã bảng màu đang chọn của tóc
i32 mã tấm mặt,  i32 mã bảng màu đang chọn của mặt
i32 mã tấm thân, i32 mã bảng màu đang chọn của thân
```

Mỗi cặp lấy từ `sqeq.a` và `sqeq.e.a`. Game vẫn ghi mã bảng của mặt dù UI không có hàng “Màu mắt”. Đây là thứ tự lệnh ghi của client, chưa có bản ghi thực tế của lần gửi tạo nhân vật để so toàn bộ byte. [Khai báo hàm gửi](../../captures/apk-1.1.1/jadx/sources/com/mh/sqng.java) · [Các hàm ghi gói](../../captures/apk-1.1.1/jadx/sources/com/mh/w/sqk.java)

## Những chỗ bản làm lại còn khác

| Điểm so | Unity và server Rust hiện tại | Hệ quả |
|---|---|---|
| Nguồn lựa chọn | Unity lấy `CharacterOptionSet.Default()`, chép đúng s2c/8 ngày 29/11. Rust trả 6 hàng phẳng với tên và bảng màu, thiếu mã tấm, mã biến thể và quan hệ theo giới/tấm | Không thể dùng phản hồi Rust để khôi phục đối tượng ngoại hình gốc |
| Tên và thứ tự | Unity đã dùng tên và thứ tự của s2c/8 (29/11). Rust vẫn “Kiểu N” và tên màu tự đặt | Rust cần chép lại bảng của s2c/8 |
| Khuôn mặt | Unity có 5 mặt mỗi giới. Rust chấp nhận 4 vị trí chung | Chọn mặt thứ 5 trong Unity sẽ bị Rust từ chối nếu nối hai bên |
| Kiểu tóc | Unity có 3 tóc mỗi giới. Rust chấp nhận 5 vị trí chung | Rust chấp nhận cả vị trí 4 và 5 dù Unity không cung cấp kiểu tương ứng |
| Màu tóc và da | Unity có 15 màu tóc và 5 màu da dùng chung. Rust có 7 và 5, giá trị khác bảng gốc | Rust từ chối màu tóc số 8–15. Các vị trí hợp lệ cũng có thể mang ý nghĩa màu khác |
| Ghi lựa chọn | Unity lưu chỉ số trong `Appearance` qua dịch vụ cục bộ. Rust dùng opcode 6 cho danh sách và 7 để tạo, đọc tên rồi 6 byte chỉ số | Giao thức của dự án cần chuyển chỉ số sang mã tấm và mã bảng màu nếu muốn tái tạo gói gốc |
| Tên và mặc định | Khi mở màn, Unity chọn vị trí 0 ở cả sáu hàng. Đổi giới đặt lại tóc và mặt về 0. Chế độ thử mặc định cho phép tên trống và thay bằng “Nhân Vật Thử”. Khi bật kiểm tra, Unity và Rust giới hạn chữ, số, dấu cách. Rust còn chuẩn hóa NFC | Tạo thành công trong chế độ thử cục bộ chưa xác minh tên hoặc lựa chọn được server chấp nhận |
| Hình xem trước | 20 ảnh tấm, 20 file khung và 17 mặt nạ Unity khớp byte với kho asset. Game dùng thân 99000, áo nam 79800 hoặc áo nữ 79900, kiếm 89900. Từ 29/11 Unity vẽ thân → mặt → tóc → áo → kiếm như mảng lớp `sqci.x` của game, và chạy động tác đứng 2 bước theo nhịp của game (10 tick + 8 tick, 40 ms mỗi tick). [Công thức](character-sprites.md#công-thức-dựng-khung) | Đã so với màn thật của một tài khoản thử trên điện thoại (29/11): tên, thứ tự hàng, vị trí nhân vật, kiếm đè tay khớp |

Còn khác sau lần so 29/11: các đám mây rời trên nền trời đặt ở chỗ hơi khác (núi, biển mây khớp; mây trong game đứng yên suốt 4,7 s video, chưa đọc game đặt chúng thế nào); game có dòng "FPS | Ping" ở góc dưới trái; ô tên của Unity hiện con trỏ nhấp nháy. [Đo bằng ảnh `captures/co1-2026-11-29/phone/05.png`]

[Luồng chọn và tạo trong Unity](../../games/Assets/Games/Runtime/UI/Screens/CharacterCreate/CharacterCreateScreen.cs) · [Dịch vụ Unity](../../games/Assets/Games/Runtime/App/Services.cs) · [Lưu nhân vật cục bộ](../../games/Assets/Games/Core/Auth/AuthService.cs) · [Kiểm tra của Rust](../../game-server/crates/core/src/characters/mod.rs) · [Đọc/ghi gói Rust](../../game-server/crates/server/src/packets/auth.rs) · [Lệnh vẽ gốc](../../captures/cc1-2026-11-29/cc-place6.out) · [Lớp vẽ Unity](../../games/Assets/Games/Runtime/UI/Common/CharacterRig.cs)

## Mốc kiểm chứng native

Thư viện ARM64 1.1.1 có SHA-256 `2c8e9ef524b840a527c1d7c42987fdb207cc4f62ee45f0a7b9f13ce82487ad0a`. REA `inspect-native-exports` trả Evidence ID `ev_97a7274cc0e7eb167a024158094d27bef7bb00435d023f96a2dfd0ff90dbd20e`. Các địa chỉ dưới đây là địa chỉ ảo trong ảnh ELF. Bảng export xác định hàm, thứ tự trường được đọc từ lệnh ARM64, tên/chữ ký JNI và chuỗi mà từng hàm tham chiếu. [Thư viện đã trích](../../captures/apk-1.1.1/arm64/lib/arm64-v8a/libgdx-flashds.so)

| Hàm | Địa chỉ | Mốc có thể kiểm tra lại |
|---|---|---|
| `sqpr.i16` | `0x1865d18` | Đọc số mục tại `0x1865f68`, số biến thể tại `0x1867e94`. Đọc bộ ba mã/tên/bytes tại `0x18688c8`, `0x1868a3c`, `0x1868bd8`. So với mã mặc định tại `0x1868f68`. Chuyển sáu mảng tại `0x186bc18` |
| `sqda.a6`, `q7`, `r8` | `0x9efdb0`, `0x9f5688`, `0x9f9f74` | Chia nhóm tóc/mặt/thân, điền nhãn hàng 2–5, áp bảng màu đang chọn |
| Khởi tạo tĩnh `sqda`, `sqbp` | `0xa02d40`, `0x3627548` | Gán các tên và mã hệ, giới tính, tên từng hàng vào đúng vị trí mảng |
| `sqda.b3`, `sqng.a44` | `0x9ebf68`, `0x15e7514` | Chọn ba đối tượng ngoại hình. Tạo gói có opcode 8 tại `0x15e78a4`, rồi ghi giới, hệ, tên và ba cặp mã |

**Phần chưa khôi phục** gồm các tên kiểu còn lại, tên màu ngoài “Đen”, thứ tự menu đầy đủ theo từng giới, mã và nội dung từng biến thể của 17 mục sau, cùng phần cuối của mục Ngố. Chúng nằm trong dữ liệu server cấp. Tên các file ảnh, bộ màu quan sát trên người chơi và ảnh chụp form có giá trị để kiểm tra chéo nhưng không chứa bảng ánh xạ đầy đủ.
