# Đánh phỉ: Tiễu phỉ

Phiên **DP1** (07/12/2026, thứ Hai, 09:40–10:43 giờ VN, game 1.2.0, giao thức 0.0.8): bot TS (`src/cli/clan-raid-run.ts`) đăng nhập nick **tiheo1** (cấp 124, hệ Hỏa, **Chủ soái** sứ quân "Chiến", sứ quân cấp 5, 40/40 người), khởi binh **một lượt Tiễu phỉ** (người dùng duyệt), vào ải và đánh bằng `BattleRunner` (thuật toán v3, `STRATEGIES.win`, kỹ năng đã học, bình trong túi, nhịp người chơi `humanPace()`). Phỉ tướng chỉ đọc số lượt, **không khởi binh**.

File (thư mục `captures/` không có trong git), ở `captures/clan-raid-2026-12-07/`:

- `packets-20261207T024027.jsonl`: mọi gói c2s và s2c của phiên, đủ byte (`{t, dir, op, len, hex}`; `c2s/4` đã che).
- `run-1.log`: những gì script đọc được từ từng gói, kèm lệnh đã chạy.
- `M26.bin`, `M27.bin`: `s2c/11` nguyên gói của Doanh Trại và Sơn Trại.
- `battles/2026-12-07/*.jsonl.gz`: 12 trận (bộ ghi trận của bot, [07-auto-battle](07-auto-battle.md#ghi-trận)).
- `phone-check.txt`: lúc bắt đầu không có điện thoại nào nối adb (USB trống, `adb connect 192.168.2.1:5555` không được), nên không kiểm được game trên máy có chạy không. App desktop không chạy. Server không báo "đăng nhập ở nơi khác".

Nhãn: **[Đo gói]** = thấy trong gói của DP1; **[Suy luận]** = đoán từ số; **CÒN MỞ** = chưa biết.

Tên người chơi thật trong gói được thay bằng NguoiChoiA, NguoiChoiB…; tên sứ quân khác bằng SuQuanA, SuQuanB. Chỉ giữ tiheo1 và "Chiến".

## Tóm tắt

| Câu hỏi | Trả lời |
|---|---|
| Khởi binh thế nào? | Quân Sư Trại (npc 165, M26) dòng 0 "Tiễu phỉ": `c2s/57 (0, "M26", 165)`. **Không có hộp xác nhận**: server khởi binh ngay, trả ba gói `s2c/1265` (lệnh 103, 24, 105) và một dòng kênh sứ quân. [Đo gói] |
| Vào ải? | Tiên Phong Trại (npc 166) dòng 0 "Vào ải": `c2s/57 (0, "M26", 166)` → `s2c/13 ("M27", 26, 0, 0)` → map **M27 "Sơn Trại"**. [Đo gói] |
| Quái trong ải? | Một con trong `s2c/43` (`mob49003` "Sơn Tặc", ghi cấp 9), nhưng trận là **Sơn Tặc cấp bằng người đánh (124), 2.617 HP, hệ Hỏa**. Ải 1 có **20 con**, đánh từng trận một như quái thường (`c2s/15`). [Đo gói] |
| Mỗi người đánh được bao nhiêu? | **12 trận một lượt.** Trận thứ 13: `s2c/1256` "Bạn đã đánh đủ 12 trận trong lượt này", không mở trận. [Đo gói] |
| Thời gian? | Một lượt **1 giờ** kể từ lúc khởi binh (`sqz.j` = giờ hết, mili giây Unix). Hết giờ: "Lượt đánh phỉ đã kết thúc, sau 10 giây sẽ về doanh trại", rồi server tự đưa mọi người về M26. [Đo gói] |
| Các ải? | Ải 1: 20 con, ải 2: 30 con, cùng map M27, cùng một id quái. Cả sứ quân đánh chung; trong 1 giờ chỉ phá được ải 1 (23 phút), ải 2 còn 19/30 lúc hết giờ. [Đo gói] |
| Thưởng cuối lượt? | Nhật ký sứ quân "Tiễu phỉ: phá 1 ải, Thanh thế +200" (không quân lương); tiheo1 nhận **thư "Thưởng Tiễu phỉ"** của "Hệ Thống": "Sứ quân Chiến phá 1 ải. Phần thưởng của bạn kèm theo thư, quân công +5", quà là **1 Trứng Gà (khoá)**; quân công +5 đã cộng sẵn lúc kết thúc ([thư](#thư-thưởng-dp2)). [Đo gói] |
| Thưởng mỗi trận? | EXP 486–500 (cấp 124), Vàng 0–29, không Xu khóa, không rơi đồ. [Đo gói] |
| Số lượt mỗi tuần? | Tiễu phỉ **2**, Phỉ tướng **1** (sứ quân cấp 5, chưa có Tiếp tế 5 / Hiệu triệu 5, không giữ Cửu Phong, Tam Khê, Lam Lĩnh). Sau khi khởi binh: Tiễu phỉ còn 1/2. [Đo gói + suy luận] |

## Luồng gói

### Trước khi khởi binh

tiheo1 đăng nhập đã đứng sẵn ở Doanh Trại M26 (`s2c/29` "M26", chỉ số 25), nên không đi qua Vệ Binh Lê Dũng. Đăng nhập không có captcha `s2c/1283`. [Đo gói]

Đọc bảng sứ quân bằng `c2s/1265` (byte lệnh, [22-su-quan](22-su-quan.md#c2s1265-lệnh)):

| Gửi | Trả | Đọc được |
|---|---|---|
| `00` | `s2c/1265` lệnh 0, 121 byte | sqad: cấp 5, Thanh thế 23.818 / 29.500, Quân lương 93.011 / 350.000, 40/40 người, duy trì 25.000, chức 4, quân công tuần 30, tổng 425 |
| `17` | lệnh 23, 87 byte | sqg: `a,b,c,d = 2,2,1,1`, không có lượt; mục tiêu tuần (1) 14.822/1.200, (2) 187/2.400, (3) **0/1** "Phá hết một lượt Tiễu phỉ" |
| `19` | lệnh 25, **kết quả 1**, "Hãy vào ải qua doanh trại." | không thân. `c2s/1265 19` không có hàm dựng trong client ([22-su-quan](22-su-quan.md#c2s1265-lệnh)); server đọc nó như yêu cầu vào ải và từ chối |
| `1a` | lệnh 26, 2043 byte | Binh pháp như DT4: Luyện binh 1/5, Trận pháp 2/5, còn lại 0 |
| `1c` | lệnh 28, 127 byte | Quân nhu, quân công 425, mua 0 món |
| `1f` | lệnh 31, 400 byte | 12 châu: Chiến giữ **Huyền Hồ** (8); không châu nào đang khởi binh (đuôi = 0) |

Tuần mới bắt đầu lúc 00:05 thứ Hai giờ VN (kênh sứ quân lúc đăng nhập có "Đã trả duy trì tuần này 25.000 Xu", "Tinh binh tuần này: …", "Chốt mục tiêu tuần trước: đạt 3 / 3 mục, Thanh thế +900", cùng giây `2026-12-06T17:05:20Z`). [Đo gói]

### Khởi binh

```text
C→S c2s/13   000000034d3236 000000a5                 ("M26", 165)
S→C s2c/57   Quân Sư Trại "Thống lĩnh trở lên mới được khởi binh. Chọn loại lượt:" [0 Tiễu phỉ, 1 Phỉ tướng, 2 Đóng]
C→S c2s/57   00 000000034d3236 000000a5              (dòng 0, "M26", 165)     +6,0 s
S→C s2c/1266 a=0, 1 dòng: (id 0) "tiheo1 khởi binh Tiễu phỉ, bọn phỉ chiếm 3 ải và sào huyệt"   +70 ms
S→C s2c/1265 67 00 00000000 01 00 01 00000014 00000014 000001a24e978726 00 0c 00000006 746968656f31
S→C s2c/1265 18 00 "Khởi binh Tiễu phỉ thành công, vào doanh trại gặp Tiên Phong Trại để xuất trận"
             01 02 01 01 | 01 00 01 00000014 00000014 000001a24e978726 00 0c "tiheo1" | 03 × mục tiêu
S→C s2c/1265 69 00 "tiheo1 khởi binh Tiễu phỉ, vào doanh trại gặp Tiên Phong Trại để xuất trận" 00
```

- Không có hộp xác nhận nào giữa dòng "Tiễu phỉ" và lúc khởi binh. Vì vậy dòng "Phỉ tướng" **không bấm** (theo luật của phiên đo). [Đo gói]
- Lệnh 105 (`0x69`) có thông báo trong đầu gói và một `u8 0` sau. Trong [22-su-quan](22-su-quan.md#các-lệnh-khác) lệnh này là "nếu còn byte: u8 → `sqv.q`". Có lẽ là thông báo gửi cả sứ quân (hiện cho thành viên online) [Suy luận].
- Lệnh 24: **sqg có sqz ở giữa không có byte bool riêng**: `bool e` của sqg chính là cờ "có lượt", rồi đọc thẳng `u8 f …` của sqz. Lệnh 25/103 thì có `bool` đầu. Trong lúc chạy, bộ đọc `faction()` của script DP1 đọc thừa một bool ở chỗ này nên `run-1.log` in sai phần mục tiêu của lệnh 23/24 có lượt; đã sửa sau phiên (`roundBody`). Số trong trang này đọc lại từ `packets-*.jsonl`. [Đo gói]

### sqz: lượt đang diễn ra (lệnh 103, và trong sqg)

`s2c/1265` lệnh 103 (`0x67`) đến mỗi khi lượt đổi: lúc khởi binh, mỗi lần **ai đó** trong sứ quân thách đấu một con trong ải, và mỗi lần một con bị hạ. [Đo gói]

```
bool e  1 = có lượt
u8   f  loại: 0 = Tiễu phỉ (sqac.c: 1 = Phỉ tướng)
u8   g  ải đang đánh (1 = ải 1)
i32  h  quái còn lại trong ải (20 → 1)
i32  i  quái của ải (20)
i64  j  giờ hết lượt, mili giây Unix: 1796614883110 = 03:41:23 UTC = khởi binh 02:41:23 + 1 giờ
u8   k  số trận mình đã đánh trong lượt (0 → 12; tăng ngay khi thách đấu)
u8   l  số trận tối đa mỗi người (12)
str  m  người khởi binh
```

`g, h, i, k, l` trước đây CÒN MỞ ([22-su-quan](22-su-quan.md#sqz-lượt-đang-diễn-ra-lệnh-25-103-hoặc-trong-sqg)); nghĩa trên lấy từ chuỗi số của DP1: `k` tăng 0 → 12 đúng theo trận của tiheo1, và tới 12 thì trận thứ 13 bị từ chối "đánh đủ 12 trận"; `h` giảm theo cả trận của người khác. [Đo gói + suy luận]

### Vào ải

```text
C→S c2s/13   ("M26", 166)
S→C s2c/57   Tiên Phong Trại "Sứ quân đang có lượt đánh phỉ thì vào ải ở đây." [0 Vào ải, 1 Đóng]
C→S c2s/57   (0, "M26", 166)
S→C s2c/13   000000034d3237 0000001a 00 00          ("M27", chỉ số 26, 0, 0)    +35 ms
C→S c2s/11   000000034d3237 00 ffffffff             ("M27", khu 0, chưa tải)
S→C s2c/11   6.324 byte "Sơn Trại"
C→S c2s/43   "M27"
S→C s2c/43   000000034d3237 03 | 00000008 6d6f623439303033 | 0000000a 53c6a16e2054e1bab763 | 00000009 | 00 0000000b 00000008 0003 00000003 ffffffff
```

Byte cuối của `s2c/13` là `00`, không phải `0xff` như khi qua cổng: server đặt khu 0. [Đo gói]

## Map M27 "Sơn Trại"

- `s2c/11`: `M27`, khu 0, chỗ đứng (96, 640), **26 hàng × 80 cột**, tileset 15, nền xa 10019, nền gần 10049 (ba số `head` của `mapData`). Không có NPC, không có cổng (`places` rỗng). Gói lưu ở `captures/clan-raid-2026-12-07/M27.bin`. [Đo gói]
- Chỉ số map 26, nên đây là map thứ 27 của bảng map (sau M26 Doanh Trại 25). [Đo gói]
- Hình ô (lớp 1): núi đá nhiều bậc, đất kín từ hàng 21–22 trở xuống, nhiều bục lơ lửng. Bản làm lại dùng đúng gói này (`game-server/data/maps/M27.bin`, [Bản làm lại](#bản-làm-lại)).
- Không có cổng ra. Hết lượt thì server đưa về M26 ([Kết thúc](#kết-thúc-lượt)). Rời giữa lượt (đầu hàng, đổi map, đăng xuất rồi vào lại): CÒN MỞ.

## Quái

`s2c/43` của M27 chỉ có **một bản ghi** quái, dù ải có 20 con:

| Trường | Giá trị | Nghĩa |
|---|---|---|
| id | `mob49003` | id để thách đấu (`c2s/15`), không đổi sau mỗi trận |
| tên | Sơn Tặc | |
| cấp | 9 | cấp của mẫu quái Sơn Tặc M1, **không phải** cấp trong trận |
| a, b | 0, 11 | như quái thường |
| c | 8 lúc vào; 7, 4, 3, 2 về sau | số con hiện trên map: có lẽ `min(h + 1, 8)` hay số con còn lại tối đa 8 [Suy luận] |
| d, e, f | 0, 3, 3 | |
| ô | (-1, -1) | |

- Server tự gửi lại `s2c/43` (field **1**, không phải 3) mỗi lần một con bị người khác hạ, cùng lúc với `s2c/1265` lệnh 103. [Đo gói]
- Trận (`s2c/22`) gọi con quái là `mob40` "Sơn Tặc": **cấp 124** (bằng cấp tiheo1), **HP 2.617**, hệ 1 (Hỏa), hình 100030. 12 trận đều cùng số. Cấp quái theo cấp người đánh: [Suy luận] (mới thấy một người; cần đo người cấp khác). [Đo gói]
- Đánh theo lượt như quái thường (`s2c/18` timed 1 rồi `s2c/24`), không tính giờ. [Đo gói]
- `s2c/22` đến **2,1–5,8 giây** sau `c2s/15` (quái thường chỉ vài chục ms). [Đo gói]
- Sơn Tặc 124 đánh khoảng 20 máu một kiếm (ước lượng của bot). tiheo1 (Tấn công 1.283) hạ mỗi con trong 1–2 lượt của mình, phần lớn bằng **Hỏa Cầu Thuật** sau một bình Kim Đan Dược. Trận dài 6,7–30 s. [Đo gói]
- HP **không hồi** giữa các trận: 4.856 → 4.095 sau 12 trận (tim trong trận hồi một ít). [Đo gói]

## Thưởng

### Mỗi trận

12 trận thắng, 0 thua:

| | Mỗi trận | Cộng 12 trận |
|---|---|---|
| EXP | 486–500 | 5.918 |
| Vàng (`coin` của `s2c/10` loại 4) | 0–29 | 118 |
| Xu khóa, Xu, Lượng | 0 | 0 (`s2c/46` không đến) |
| Vật phẩm rơi (`s2c/1182`) | không | không |
| `s2c/1201` (bước nhiệm vụ) | không | |

EXP mỗi trận chưa tới 0,1% của cấp 124 (480.056 EXP một cấp). [Đo gói]

### Sứ quân và cá nhân

So `s2c/1265` lệnh 0 và 23 trước (09:40) và sau 12 trận (10:00):

| Số | Trước | Sau | Ghi chú |
|---|---:|---:|---|
| Thanh thế sứ quân | 23.818 | 23.820 | +2 |
| Quân lương | 93.011 | 93.011 | |
| Quân công tuần của tiheo1 | 30 | 32 | +2 |
| Quân công tổng | 425 | 427 | +2 |
| Mục tiêu 1 "Thắng trận đánh quái": cả sứ quân / tiheo1 góp | 14.822 / 0 | 15.391 / **12** | 12 trận ải tính là 12 trận thắng |
| Mục tiêu 2 "Điểm năng động" | 187 / 0 | 189 / 2 | |
| Mục tiêu 3 "Phá hết một lượt Tiễu phỉ" | 0 / 0 | 0 / 0 | lượt chưa xong |

Sau khi lượt kết thúc (10:42), so tiếp với lúc 10:00:

| Số | 10:00 | 10:42 | Ghi chú |
|---|---:|---:|---|
| Thanh thế sứ quân | 23.820 | 24.041 | +221: +200 của "phá 1 ải" (nhật ký), +21 trong lúc người khác đánh |
| Quân lương | 93.011 | 93.011 | phá 1 ải không có quân lương |
| Quân công tuần / tổng của tiheo1 | 32 / 427 | 37 / 432 | **+5** lúc kết thúc (tiheo1 không đánh thêm trận nào) |
| Mục tiêu 1 (cả sứ quân) | 15.391 | 16.586 | |
| Mục tiêu 3 | 0 / 1 | 0 / 1 | "phá hết một lượt" = phá cả 3 ải và sào huyệt; phá 1 ải không tính |

+2 quân công và +2 Thanh thế trong lúc tiheo1 đánh đến từ đâu (trận ải hay điểm năng động) thì CÒN MỞ. +5 quân công lúc kết thúc là thưởng cuối lượt: thư thưởng ghi đúng "quân công +5" ([thư](#thư-thưởng-dp2)). [Đo gói]

## Luật đo được

| Luật | Giá trị | Nguồn |
|---|---|---|
| Ai khởi binh | Thống lĩnh trở lên (chữ của NPC); tiheo1 là Chủ soái | `s2c/57` |
| Xác nhận | không có: chọn dòng là khởi binh | `c2s/57` → `s2c/1265` 103/24/105 |
| Lượt mỗi tuần | Tiễu phỉ 2, Phỉ tướng 1 (sứ quân cấp 5) | sqg `a,b,c,d` = 2,2,1,1 → 1,2,1,1 |
| Thời gian một lượt | 1 giờ | sqz.j |
| Cấu trúc | "3 ải và sào huyệt" | kênh sứ quân |
| Quái ải 1 | 20 Sơn Tặc, cấp = cấp người đánh, 2.617 HP ở cấp 124 | sqz.i, `s2c/22` |
| Trận mỗi người | 12 **một lượt** (tính chung mọi ải: sang ải 2 vẫn bị từ chối) | sqz.k/l, `s2c/1256` |
| Quái ải 2 | 30 con, cùng `mob49003` | sqz.g = 2, i = 30 |
| Hết giờ | thông báo `s2c/1256` (field 0), 10 s sau `s2c/13` về M26 | |
| Thưởng cuối | Thanh thế sứ quân theo số ải phá (1 ải: +200; mẫu cũ 3 ải + Thủ lĩnh: +1.100 và 10.000 quân lương); thư "Thưởng Tiễu phỉ" (tiheo1 nhận; người không đánh có nhận không thì CÒN MỞ) | nhật ký, `s2c/1222` |
| Ải chung | mọi thành viên cùng hạ chung 20 con (h giảm cả khi tiheo1 không đánh) | sqz.h |
| Mỗi trận | EXP thường, Vàng, không Xu khóa, không đồ | `s2c/10` |

## Kết thúc lượt

Ải 1 bị phá lúc 10:04:52 (23,5 phút sau khi khởi binh; tiheo1 hạ 12 con, các thành viên khác 8). Cùng ms: [Đo gói]

```text
S→C s2c/1266 "Đã phá ải 1"
S→C s2c/43   "M27" 01 + mob49003 (c = 1)
S→C s2c/43   "M27" 03 + mob49003 (c = 8)
S→C s2c/1265 67 00 00000000 01 00 02 0000001e 0000001e 000001a24e978726 0c 0c "tiheo1"   (ải 2: 30/30)
```

Người chơi vẫn đứng ở M27, không đổi map, không gói vào ải mới. Thách đấu lại ở ải 2 (10:05:00) bị từ chối "Bạn đã đánh đủ 12 trận trong lượt này". [Đo gói]

Hết giờ (j = 10:41:23; gói đến lúc **10:41:50**, trễ 27 s, có lẽ server kiểm theo chu kỳ [Suy luận]), ải 2 còn 19/30: [Đo gói]

```text
S→C s2c/43   "M27" 01 + 8 bản ghi mob49003 giống nhau (c = 8)
S→C s2c/1256 00 "Lượt đánh phỉ đã kết thúc, sau 10 giây sẽ về doanh trại"
S→C s2c/1265 67 00 00000000 00                               (lệnh 103, không còn lượt)
S→C s2c/1266 "Tiễu phỉ kết thúc: phá 1 ải"                       (+37 ms)
S→C s2c/1222 0000000000004d7b 01 "Thưởng Tiễu phỉ" "Hệ Thống" 00 01 00 000001a24e97f1d9 0000000000000000
S→C s2c/1220 01                                              (có thư mới)
… 10 s …
S→C s2c/13   "M26" 00000019 00 00                            (10:42:00, về Doanh Trại, khu 0)
```

- Thư (`s2c/1222`, [mail](../../../src/protocol/mail.ts) `mailHeader`): mã thư 19.835, loại 1, chưa đọc, **có quà** (`gift = 1`), chưa nhận. Nội dung và quà: [Thư thưởng (DP2)](#thư-thưởng-dp2).
- Nhật ký sứ quân (`c2s/1265 16`, 10:42): dòng mới nhất "Tiễu phỉ: phá 1 ải, Thanh thế +200". [Đo gói]
- Lượt hết giờ thì kết thúc luôn, không có "Tiễu phỉ toàn thắng". Thủ lĩnh phỉ ở sào huyệt chưa thấy. [Đo gói]

## Thư thưởng (DP2)

Phiên **DP2** (07/12, 10:49–10:50 giờ VN, người dùng duyệt mở và nhận quà của đúng thư này): bot TS (`src/cli/clan-raid-run.ts`, lệnh `mail`, `open`, `take`; `take` chỉ chạy cho thư "Thưởng Tiễu phỉ" của "Hệ Thống" đã mở trong phiên, không có lệnh Xóa hay Xóa hết). Gói: `captures/clan-raid-2026-12-07/packets-20261207T034859.jsonl`, `run-2-mail.log`. Điện thoại vẫn không nối adb (`phone-check.txt`). [Đo gói]

```text
C→S c2s/1215 (rỗng)
S→C s2c/1215 355 byte, 5 thư: 19835 "Thưởng Tiễu phỉ" (chưa đọc, có quà), 19640 "Thưởng mục tiêu tuần", 19214 và 19213 "Tranh hùng 12 châu", 18187 "Quà Đấu trường" (đều chưa nhận; không đụng)
C→S c2s/1216 0000000000004d7b                                   (mở thư 19835)
S→C s2c/1216 219 byte: "Thưởng Tiễu phỉ", "Sứ quân Chiến phá 1 ải. Phần thưởng của bạn kèm theo thư, quân công +5", "Hệ Thống", chưa nhận,
             1 món: vật phẩm 3 Trứng Gà ×1, ô 0xff, field1 = 0, độ bền -1, hệ 255, không chỉ số
C→S c2s/1217 0000000000004d7b                                   (Nhận)
S→C s2c/1187 2.010 byte, loại 1 (cả túi): 42 ô, 29 món                 (+190 ms)
S→C s2c/1217 0000000000004d7b 01                                (nhận được)
S→C s2c/1220 01
```

- Quà là **1 Trứng Gà, khoá giao dịch** (`field1 = 0`). Nó vào ô trống mới (ô 1), không gộp với chồng 44 Trứng Gà ở ô 24 (`field1 = 1`, không khoá): khác khoá thì không gộp. Túi 28 → 29 món / 42 ô. [Đo gói]
- Quân công +5 không có trong quà: server cộng thẳng lúc lượt kết thúc (quân công tuần 32 → 37), thư chỉ ghi lại. [Đo gói]
- Không có Xu khóa, Xu, EXP. `s2c/46` không đến. [Đo gói]
- Thư thưởng khi phá nhiều ải hơn (3 ải + Thủ lĩnh), hay khi có Binh pháp Hậu cần, có khác không: CÒN MỞ.

## Phỉ tướng (chỉ đọc)

- Quân Sư Trại có dòng 1 "Phỉ tướng". Vì dòng "Tiễu phỉ" khởi binh ngay không hỏi lại, dòng "Phỉ tướng" nhiều khả năng cũng vậy, nên **không bấm**. Không có bước xem trước nào trong hộp thoại. [Đo gói + suy luận]
- Số lượt: sqg `c, d` = 1, 1 trước và sau khi khởi binh Tiễu phỉ → **Phỉ tướng còn 1 / 1 lượt tuần này**. [Đo gói; nghĩa của c, d là suy luận theo a, b]
- Cách đánh, thưởng: CÒN MỞ. Nhật ký sứ quân DT/SQ1 đã có "Phỉ tướng: đã hạ, Thanh thế +800, quân lương +8.000 Xu" và "X khởi binh đánh Phỉ tướng, cả sứ quân cùng xuất trận" ([22-su-quan](22-su-quan.md#sqr-nhật-ký-lệnh-22)).

## Mẫu hex

`s2c/1265` lệnh 103 lúc khởi binh và sau trận 1:

```text
67 00 00000000 01 00 01 00000014 00000014 000001a24e978726 00 0c 00000006 746968656f31   (h=20, k=0)
67 00 00000000 01 00 01 00000013 00000014 000001a24e978726 01 0c 00000006 746968656f31   (h=19, k=1)
```

Trận thứ 13:

```text
C→S c2s/15   000000086d6f623439303033 01         ("mob49003", 1)
S→C s2c/1256 01 "Bạn đã đánh đủ 12 trận trong lượt này"
```

## Bản làm lại

Server: `game-server` (luật `game_core::clan::raid`, số `[clan_raid]` của `data/world.toml`, việc nền `handlers::clan::raid`); luật đủ
và bảng số project đặt ở [game-server/docs/rules/clan.md#tiễu-phỉ](../../../game-server/docs/rules/clan.md#tiễu-phỉ). Client Unity:
`Games.Core.Clan` (`ClanKind.Raid`, `ClanRaid`, `ClanRaidTurns`, `ClanText.Raid*`) và tab Hoạt động của `ClanWindow`.

| Phần | Bản làm lại | So với gốc |
|---|---|---|
| Khởi binh | Quân Sư Trại (165) dòng "Tiễu phỉ", khởi binh ngay; Notice, Activity cho người làm, Raid (103) và dòng kênh cho cả sứ quân, Notice "X khởi binh…" cho người khác | như DP1; lệnh 24 và 105 của gốc thay bằng Activity (23) và Notice |
| Vào ải | Tiên Phong Trại (166) "Vào ải" → M27 khu của sứ quân mình, chỗ (104, 672); lệnh 25 trả "Hãy vào ải qua doanh trại." | như DP1 |
| Ải | 20, 30, 40 Sơn Tặc rồi sào huyệt 1 Thủ Lĩnh Phỉ; cả sứ quân trừ chung; 12 trận mỗi người mỗi lượt | ải 3, sào huyệt [project đặt] |
| Trận | Sơn Tặc cấp bằng người đánh, chỉ số theo cấp; EXP 27,8 % trận quái thường; không rơi đồ, không Xu khóa; Trận pháp cộng % sinh lực, tấn công | EXP và chỉ số khớp DP1; cách tính theo cấp [project đặt] |
| Kết thúc | hết 1 giờ hay hạ Thủ lĩnh; Notice "Lượt đánh phỉ đã kết thúc, sau 10 giây sẽ về doanh trại", 10 giây sau về M26 | như DP1 |
| Thưởng | Thanh thế +200 mỗi ải (+500, +10.000 quân lương khi hạ Thủ lĩnh); người đã đánh +5 quân công (Hậu cần thêm %) và thư "Thưởng Tiễu phỉ" kèm 1 Trứng Gà khoá; mục tiêu tuần 3 | như DP1, DP2; phần Thủ lĩnh [project đặt] |
| Tab Hoạt động | dòng phụ Tiễu phỉ / Phỉ tướng "Còn a / b lượt tuần này" (tổng 0: "Sứ quân cấp 3 mới đánh được Phỉ tướng"); thẻ lượt "Tiễu phỉ đang diễn ra", "Khởi binh: X", "Còn …" (đếm mỗi giây), dòng ải "Ải g / n: còn h / i quân phỉ" (sào huyệt: "Sào huyệt: còn h / i Thủ lĩnh"), "Bạn đã đánh k / l trận", "Vào ải qua NPC trong doanh trại"; thẻ cao 128, mục tiêu tuần dời xuống | chữ dòng 1–3 và lời vào ải [Đo code `sqar.a6`, `sqac.a`]; dòng ải, dòng trận, vị trí, cỡ thẻ [project đặt]: bảng `sqar.b(sqz)` / `sqar.a(sqz, I)` của gốc chưa đọc |
| Gói | Activity (23) = mục tiêu, `u8 × 4` lượt, khối lượt; Raid (103) = khối lượt; khối lượt thêm `u8 số ải` trước tên người khởi binh | khối lượt của gốc không có `số ải`; Activity của gốc là lệnh 24 không có byte "có lượt" riêng |
| Phỉ tướng | server (giao thức 12): dòng NPC "Phỉ tướng" khởi binh, đánh Phỉ Tướng 49005 ở M27, khí lực chung, thưởng khi hạ ([clan.md#phỉ-tướng](../../../game-server/docs/rules/clan.md#phỉ-tướng)); khối lượt loại 1, quái còn / quái của ải = khí lực, số ải 0 | mọi số [project đặt], gốc ở M28 chưa đo |

Mock: `hud-clan-activity-raid` (Chủ soái, ải 1 còn 19 / 20), `hud-clan-activity-lair` (Tinh binh, sào huyệt), `hud-clan-activity-warlord`
(Tinh binh, lượt Phỉ tướng).

Thẻ lượt Phỉ tướng (khối Raid loại 1, ải 1, số ải 0; quái còn / của ải là khí lực còn / tổng của Phỉ tướng, cả sứ quân đánh chung, mỗi trận
thắng trừ 1; game-server/docs/rules/clan.md): dòng ải thành "Phỉ tướng: còn h / i khí lực" (khoá `clan.activity.warlord_spirit`, `ClanText.RaidStage`),
các dòng khác như Tiễu phỉ. [project đặt]

### CÒN MỞ của bản làm lại

- Bảng `sqar.b(sqz)` và `sqar.a(sqz, I)` trong thẻ lượt của gốc (chữ gì, cột gì) và vị trí từng dòng của thẻ: chưa đọc bằng giả lập.
- Chưa chạy trên máy thật hay so ảnh với gốc (không có ảnh tab Hoạt động lúc đang có lượt).
- Mọi CÒN MỞ của DP1 bên dưới (ải 3, sào huyệt, rời ải giữa lượt…) vẫn mở; bản làm lại đặt số tạm ở clan.md.

## CÒN MỞ

- Ải 3 và sào huyệt (Thủ lĩnh phỉ): số quái, quái gì, boss đánh bằng `c2s/15` hay `c2s/1178`, có tính giờ không. Lượt DP1 hết giờ ở ải 2.
- Quái ải 2 trong trận (`s2c/22`) có khác Sơn Tặc không: tiheo1 đã hết 12 trận nên không đánh được.
- Cấp quái theo cấp người đánh hay theo gì khác: cần một người cấp khác đánh cùng lượt.
- Thư thưởng có khác nhau theo số trận đã đánh hay số ải phá không (DP2: phá 1 ải → 1 Trứng Gà khoá + 5 quân công). Binh pháp Hậu cần cộng vào đâu.
- `+2` quân công và Thanh thế giữa lượt đến từ đâu.
- Ý nghĩa đủ của `a, b, c, d` trong sqg (đang hiểu là Tiễu phỉ còn / tổng, Phỉ tướng còn / tổng) và luật cộng lượt (Tiếp tế 5, châu Cửu Phong, Tam Khê, Lam Lĩnh).
- Trường `c` của bản ghi quái `s2c/43` ở M27 (8, 7, 4…1): số con hiện ra?
- `s2c/22` đến chậm 2–6 s sau `c2s/15`: luật của ải hay do server bận.
- Rời ải giữa lượt; vào lại ải sau khi rời; người không có chức vào ải; người vào sứ quân dưới 3 ngày.
- Phỉ tướng: gói khởi binh, trận, thưởng. Không bấm ở DP1.
- `c2s/1265 19` (lệnh 25): server trả "Hãy vào ải qua doanh trại." khi chưa có lượt; khi đang có lượt thì trả gì chưa thử.
- Bản làm lại: xem [CÒN MỞ của bản làm lại](#còn-mở-của-bản-làm-lại).
