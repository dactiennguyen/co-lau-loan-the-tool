# Ghép hình nhân vật: tấm ảnh, toạ độ, thứ tự lớp

Nhân vật không phải một ảnh liền. Game ghép nhiều lớp (thân, quần áo, mặt, tóc, mũ, vũ khí) chồng lên nhau. Mỗi tấm ảnh đi kèm một file `.meta` cho biết **khung nào của tấm vẽ ở toạ độ nào**, cho từng động tác. Mọi lớp dùng chung một khung 168 × 162, nên chỉ cần vẽ mỗi lớp đúng toạ độ ghi trong `.meta` của nó là các lớp tự khớp.

Nguồn: gói asset `base-137` đã giải ở `captures/game-assets-137/` (gitignore, xem [Artifact](artifact.md)). Kiểm chứng bằng cách ghép thử bằng ImageMagick theo đúng toạ độ trong `.meta`. Hình ghép ra liền mạch ở cả động tác đứng lẫn chạy, với nhiều bộ tóc, mặt, áo, mũ, vũ khí khác nhau. [Đo 29/11]

## Các tấm ảnh

Tên tấm là một số. Tấm `N.png` đi với file `(N + 99).meta`, ví dụ `60300.png` đi với `60399.meta`; `mN.png` là mặt nạ đổi màu của tấm đó ([Đổi màu](#đổi-màu)).

| Số | Lớp | Số tấm | Ghi chú |
|---|---|---:|---|
| `99000` | Thân trần, màu da | 1 | Mọi nhân vật dùng chung |
| `60000`…`60900` | Mặt: mắt, mày, mũi, miệng | 10 | Hàng "Khuôn Mặt" |
| `50000`…`50500` | Tóc | 6 | Hàng "Kiểu Tóc"; tóc vẽ màu xanh xám, đổi màu bằng shader |
| `70100`…`79900` | Quần áo, gồm cả bàn tay, chân, giày | 32 | |
| `90200`…`98300` | Mũ, nón, mão | 30 | Nhiều tấm có vẽ sẵn tóc lộ ra dưới vành |
| `80000`…`89900`, `400000`…`401100` | Vũ khí (đao, liềm, quạt, rìu…) | 23 + 12 | |
| `72500`, `75100`, `77500`, `91300`, `92500`, `95200`, `97500`, `99900` | Đồ sự kiện vẽ kiểu pixel: bộ đồ Noel, mũ đầu lâu, đầu bí ngô… | 8 | Định dạng `.meta` khác, xem [Phiên bản 1](#meta-phiên-bản-1-đồ-sự-kiện-vẽ-pixel) |

Đếm từ 126 file `.meta` của `base-137`. Có 114 tấm dùng phiên bản 3. Có 11 tấm dùng phiên bản 1: 8 tấm đồ sự kiện ở trên và 3 tấm hiệu ứng `1003000`, `2005000`, `4004000`, chưa ghép thử. Còn `901.meta` thuộc dạng khác, không phải nhân vật. [Đo]

## Khung chung và toạ độ

- Mọi động tác của mọi lớp đặt trên một khung **168 × 162** (rộng × cao). [Đo: 1.140/1.140 động tác của 114 tấm]
- Toạ độ `(dx, dy)` là vị trí **góc trên-trái** của khung hình, tính từ góc trên-trái của khung chung, `y` tăng **xuống dưới** như toạ độ ảnh. [Đo bằng ghép thử]
- `dx`, `dy` có thể âm hoặc vượt khung: tóc, mũ nhô lên trên (`dy` < 0), vũ khí vung ra ngoài. Vậy khi vẽ phải chừa lề quanh khung 168 × 162; ghép thử dùng lề 60 px mỗi phía là đủ. [Đo]
- Hình nhân vật trong ảnh gốc quay mặt sang **trái**. Muốn quay sang phải thì lật ngang cả khung chung. [Đo trên ảnh; game lật thế nào thì Chưa rõ]

## `.meta` phiên bản 3

Big-endian, đọc hết tới byte cuối ở cả 114 tấm. [Đo]

| Trường | Kiểu | Ví dụ `60399.meta` (mặt `60300`) |
|---|---|---|
| Phiên bản | `u8` | `3` |
| Mã tấm | `u32` | `60300` (luôn bằng tên file − 99) |
| Rộng, cao của tấm | `u16`, `u16` | `64`, `286` |
| Loại | `u8` | `1`. Thấy 0 = quần áo, vũ khí; 1 = thân, mặt; 2 = tóc, mũ [Suy luận từ nhóm số; game dùng vào việc gì thì Chưa rõ] |
| Số khung `n` | `u16` | `8` |
| `n` khung | `u16 x, y, rộng, cao` | khung 0: `0, 150, 64, 42` (chữ nhật cắt trên tấm). Khung `0, 0, 0, 0` là khung rỗng |
| Số động tác | `u8` | `10` (luôn 10) |
| Mỗi động tác | `u8 thứTự; u16 168; u16 162; u8 k; k × {u16 khung; i16 dx; i16 dy}` | động tác 0: `(khung 0, 60, 44)`, `(khung 0, 60, 40)` |

Một động tác là chuỗi `k` bước; mỗi bước nói vẽ khung nào ở `(dx, dy)`. Cùng một khung có thể dùng lại ở nhiều bước với toạ độ khác (ví dụ thở: khung 0 nhích lên 4 px).

### Mười động tác

Mọi lớp có đúng 10 động tác, và **động tác cùng thứ tự ở các lớp có cùng số bước**. Nhờ vậy bước `i` của động tác `a` ở mọi lớp ghép thành một hình. [Đo: 122 tấm nhân vật (114 phiên bản 3 và 8 đồ sự kiện) có số bước `2, 6, 4, 2, 3, 4, 3, 1, 1, 1` như thân `99000`; chỉ 3 tấm hiệu ứng `1003000`, `2005000`, `4004000` khác]

| Thứ tự | Số bước | Là gì |
|---:|---:|---|
| 0 | 2 | Đứng thở (khung nhích lên xuống 4 px) [Đo, xem bằng mắt] |
| 1 | 6 | Chạy [Đo, xem bằng mắt] |
| 2 | 4 | Chưa đặt tên |
| 3 | 2 | Chưa đặt tên |
| 4 | 3 | Chưa đặt tên |
| 5 | 4 | Chưa đặt tên |
| 6 | 3 | Chưa đặt tên |
| 7, 8, 9 | 1 | Chưa đặt tên |

Thời gian mỗi bước và động tác nào dùng lúc nào (nhảy, đánh, bị đánh…) nằm trong code native, chưa đọc. [Chưa rõ]

### Ví dụ: động tác 0, bước 0

| Lớp | Tấm | Khung (x, y, rộng, cao trên tấm) | Vẽ ở (dx, dy) |
|---|---|---|---|
| Thân | `99000` | khung 0 | (60, 6) |
| Áo | `71300` | khung 0 | (66, 84) |
| Mặt | `60300` | khung 0 = (0, 150, 64, 42) | (60, 44) |
| Tóc | `50100` | khung 0 | (42, −8) |
| Mũ | `91100` | khung 0 | (52, −16) |
| Vũ khí | `400300` | khung 0 | (32, 112) |

## Thứ tự vẽ

Ghép đúng theo thứ tự (dưới cùng trước):

1. Vũ khí
2. Thân `99000`
3. Quần áo
4. Mặt
5. Tóc
6. Mũ

Với thứ tự này, ở động tác đứng và chạy không có lớp nào che sai. [Đo bằng ghép thử] Game có đổi thứ tự theo động tác hay không (ví dụ vũ khí ra trước khi chém) thì chưa biết. Khi đội mũ có vẽ sẵn tóc (như nón rơm `90200`), ghép cả lớp tóc hay bỏ lớp tóc đều trông ổn, nên chưa biết game có ẩn lớp tóc không. [Chưa rõ]

## `.meta` phiên bản 1: đồ sự kiện vẽ pixel

Đồ sự kiện (mũ đầu lâu `91300`, bộ đồ Noel `72500`, đầu bí ngô `99900`…) không có tấm lớn. Mỗi động tác là một ảnh riêng **`N + thứTự.png`** (`91300.png` cho động tác 0, `91301.png` cho động tác 1…), gồm `count` khung cùng rộng xếp ngang. [Đo]

| Trường | Kiểu | Ví dụ `91399.meta` |
|---|---|---|
| Phiên bản | `u8` | `1` |
| Mã tấm | `u32` | `91300` |
| Số động tác | `u8` | `10` |
| Mỗi động tác | `u8 thứTự; u8 count; u8 k; k × {u8 khung; i16 dx; i16 dy}` | động tác 2: `count` 3 (ảnh `91302.png` rộng 111 = 3 × 37), bước `(0, 5, −19)`, `(1, −3, −14)`, `(1, −5, −13)`, `(2, 4, −15)` |

Ảnh và toạ độ ở đây nhỏ hơn **3 lần**: phóng ảnh lên ×3 (giữ điểm ảnh vuông, không làm mịn) và nhân `dx`, `dy` với 3 thì khớp khung 168 × 162. Ví dụ đầu bí ngô động tác 0 vẽ ở (45, −27), cỡ 111 × 117, trùm đúng đầu. Đã ghép thử ×2, ×3, ×4; chỉ ×3 khớp, ở cả động tác 0, 1, 2. [Đo bằng ghép thử] Đồ sự kiện che đầu có ẩn lớp tóc, lớp mặt hay không thì chưa biết. [Chưa rõ]

## Ghép một nhân vật

```text
khung chung 168 × 162 (chừa lề quanh)
với mỗi lớp theo thứ tự vẽ:
    đọc (N+99).meta
    phiên bản 3:
        (khung, dx, dy) = động_tác[a].bước[i]
        cắt chữ nhật khung[khung] trên N.png, vẽ ở (dx, dy)
    phiên bản 1:
        (khung, dx, dy) = động_tác[a].bước[i]
        ảnh = (N + a).png, rộng mỗi khung = rộng ảnh / count
        cắt khung thứ `khung`, phóng ×3, vẽ ở (3·dx, 3·dy)
    lớp có mặt nạ mN.png: đổi màu trước khi vẽ (mục dưới)
```

## Lấy tấm nào cho mỗi lớp

Khối ngoại hình trong bản ghi người chơi ([Người chơi và chat](events/09-players-chat.md#player-record), dòng offset 87) và trong đuôi `s2c/9` chứa số tấm. Đã giải trên 237 người chơi trong các bản ghi cũ: [Đo]

| Ở đâu | Là gì | Ví dụ |
|---|---|---|
| `trangBị[0]` | Mũ | `91100`, `95700`, `98100`, `91300`; 0 hoặc −1 khi không đội |
| `trangBị[1]` | Quần áo | `70300`, `71300`, `76200`, `78000` |
| `trangBị[2]` | Vũ khí | `400300`, `400700`, `81800`, `89000` |
| 3 `i32` đầu khối ngoại hình | `[3, tấmTóc, 0]` | `[3, 50100, 0]` |
| `i32` sau hai lớp bảng màu | Tấm mặt | `60300` |
| Hai nhóm 5 `i32` | `[thứTựMặt + 1, 12, 1, 2, 3]`, hai nhóm giống nhau | mặt `60300` → `4`; `60000` → `1` |
| `i32` mà code đang gọi là "marker 99000" | Tấm thân | luôn `99000` |

Người chưa mặc gì có `trangBị` toàn 0: chỉ còn thân trần, mặt, tóc. Ba số `12, 1, 2, 3` và số `3` đầu khối chưa rõ nghĩa. [Chưa rõ]

## Đổi màu

Tóc và da không có ảnh riêng cho từng màu. Game đổi màu lúc vẽ bằng shader `assets/shaders/recolor.frag` có sẵn trong APK (giống từng byte giữa 1.0.3 và 1.1.1). [Đo]

```glsl
float l = dot(src.rgb, vec3(0.299, 0.587, 0.114));   // độ sáng điểm ảnh
vec3 c = texture2D(u_ramps, vec2(l, u_row)).rgb;     // tra dải màu 256 × 64, hàng u_row
gl_FragColor = v_color * vec4(mix(src.rgb, c, w), src.a);  // w = mặt nạ mN.png
```

- `mN.png` là ảnh xám cùng cỡ tấm: trắng là đổi màu, đen là giữ nguyên.
  - Mặt nạ tóc phủ cả mái tóc.
  - Mặt nạ mũ phủ phần tóc lộ dưới mũ.
  - Mặt nạ mặt phủ vùng da (mí, má, mũi), chừa mắt và miệng.
  - `m99000` trắng toàn bộ. [Đo]
- Bảng màu đi trong khối ngoại hình:
  - **Màu tóc:** chỉ số màu, 9 màu gốc của tóc (`ff525252 ffbfbfbf ffffffff ffa8a8a8 ffbdc3ff ff3a3b59 ff262640 ff56566c ff77778d`), rồi màu đích. Màu số 1 có đích là chính 9 màu gốc (giữ nguyên). Các màu khác chỉ có một màu đích, ví dụ số 2 `ffd1f9ff`, số 4 `ffca1c19`, số 9 `ff335aa3`, số 10 `ff49d2ff`, số 13 `ff278821`. [Đo]
  - **Màu da:** chỉ số, 5 màu gốc của da (`fff2f2f2 fffed3ba ff963903 fffb650e fffc9255`), rồi màu đích. Số 1 giữ nguyên; số 2 `ffffe9d4`; số 4 `ffe2e1e6`. [Đo]
- Hàm dựng dải màu `u_ramps` từ các màu trên nằm trong code native (`RecolorRamps`), chưa đọc. [Chưa rõ]

## Chưa rõ

- **Vị trí và cỡ nhân vật trên màn tạo nhân vật.** Hàm `draw` và `layout` của lớp `com.g.r.sqbp` (bản 1.1.1) đã bị chuyển sang native (`native0`). Bên trong toàn lời gọi JNI, chỉ thấy vài hằng số (76, 24, 20, 10, 2, 0,5); Ghidra hết giờ trên `libgdx-flashds.so`. Cách nhanh hơn là chụp màn tạo nhân vật trên điện thoại rồi đo; hiện chưa có ảnh nào như vậy.
- Hệ số phóng khi vẽ nhân vật trên bản đồ và trong trận.
- Tên và thời gian của động tác 2–9.
- Đội mũ có vẽ tóc hay đồ sự kiện che đầu thì lớp tóc (và mặt) có bị ẩn không.
- Danh sách lựa chọn của màn tạo nhân vật và bảng màu thật: nằm trong `s2c/8` ([Đăng nhập](events/02-login.md#s2c8)), chưa lưu được bản byte nào.
