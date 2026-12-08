# Bạch Hổ Thống Lĩnh (boss thế giới)

Mốc: APK 1.0.3 (`libgdx-flashds.so` arm64, SHA-256 trong [artifact](../artifact.md)), bảng vật phẩm 29. Nguồn:

- **Cẩm nang** của game: `cam-nang.json` chép từ điện thoại ngày 16/11, trang "Bạch Hổ". Chữ trích nguyên văn có nhãn [Cẩm nang].
- **Đọc tĩnh** (01/11 và 16/11):
  - jadx của `classes.dex` cho tên lớp, field, chữ ký và hằng số; thân hàm là `native`.
  - r2 trên `libgdx-flashds.so` cho thân hàm: các lần gọi lại Java qua JNI theo thứ tự, và tham số khi dựng đối tượng.
- **Đo thật BH1** (bot TS, tiheo2, 20/11 15:08, ngoài giờ, khai `0.0.7`): một `s2c/1252` ([dưới](#bh1)). Chưa vào Hang Bạch Hổ lần nào.
- **Game 1.1.0** (20/11): chuỗi mới trong `libgdx-flashds.so` ([dưới](#game-110)).
- **Đo thật BH2** (21/11 21:00–21:11, game 1.1.0 trên điện thoại, mimosa cấp 68, Frida ghi mọi gói, `captures/bh2-2026-11-21/bh2.jsonl`): một phiên từ lúc boss ra tới lúc boss chết, 6 trận, thư quà, `s2c/1275` ([dưới](#bh2)).

Nhãn: **[Đo]** (đọc từ code hoặc file), **[Suy luận]**, **[Chưa rõ]**, **[Cẩm nang]**.

## Tóm tắt

| Câu hỏi | Trả lời |
|---|---|
| Là gì, ở đâu, khi nào? | Boss thế giới ở **Hang Bạch Hổ (Luyện Ngục)**, **9 giờ tối mỗi ngày (21:00–21:59)**, từ cấp 30. Người dùng xác nhận 21/11 là 9 giờ tối; bản trước ghi 9:00 sáng là đọc nhầm. Giờ kết thúc 21:59 là [Suy luận]. [Cẩm nang; người dùng] |
| Đánh thế nào? | Mọi người cùng đánh vào **một thanh máu**. Trong trận không có kinh nghiệm, vàng, đồ rơi; thua không bị trừ kinh nghiệm. [Cẩm nang] Mỗi trận là **một mình mình đấu boss** trên bàn cờ như đánh quái (`c2s/15`, `s2c/22`), mỗi lượt 30 s. Thua thì **hồi đầy máu**, vào lại ngay được; mỗi trận trừ khoảng 1 độ bền mỗi món. [Đo BH2] |
| Thưởng? | Boss bị tiêu diệt thì **top 5 sát thương** và **người kết liễu** nhận quà qua Hòm thư. Người kết liễu phải gây đủ sát thương tối thiểu mới có thưởng. Hết giờ mà boss chưa chết thì không ai nhận. [Cẩm nang] Ai **đủ ngưỡng của bậc mình** cũng nhận thư "Quà tham gia Bạch Hổ" ngay lúc boss chết: mimosa (bậc 2, hạng 50, 15.261 sát thương) nhận 5.000 Xu khóa và 1 Đá cấp 5. [Đo BH2] |
| Còn gì nữa? | +3 Điểm năng động mỗi ngày khi tham gia, từ cấp 30 ([14-npc](14-npc.md)). Bình Huyết Linh: mặc Băng Kiếm, đánh đủ sát thương thì bình rỗng trong túi thành bình đầy, tối đa 3 bình mỗi lần boss xuất hiện ([15-shops](15-shops.md), [16-upgrade](16-upgrade.md)). [Cẩm nang] |
| Xem bảng xếp hạng? | Nút bảng xếp hạng cạnh nút chat trong trận. Client gửi `c2s/1252` (rỗng), server trả `s2c/1252` (máu boss, số người, top sát thương, hạng của mình). Xem [Gói](#gói). [Cẩm nang; Đo] |
| Vào hang bằng cách nào? | Cổng Luyện Ngục (M15), tầng dưới cùng, cổng 1006 → **Hang Bạch Hổ (M24)**: `c2s/13 ("M15", 1006)`. Vào được ngoài giờ boss, không cần nhẫn ([19-luyen-nguc](19-luyen-nguc.md#hang-bạch-hổ-m24)). [Đo LN1] |
| Mất phí không? | **Không**: 6 trận, Xu vẫn 2.874. Câu "Bạn không đủ Xu để tham gia trận đánh này!" của file chạy không thuộc Bạch Hổ. [Đo BH2] |

## Gói

```text
Bấm bảng công trạng / Làm mới:  sqid.c()  →  sqlq.Y()      →  C→S 1252 (rỗng)
Server trả:                     sqnw.d9 (bảng nhảy theo opcode)  →  sqnw.B(sqi)
                                →  sqrj.a(sqi) dựng sqrk  →  sqoo.run  →  sqid.a(sqrk) vẽ hộp thoại
```

Opcode trên dây: 1252 ↔ 33571111 ([opcode map](../opcode-map.md)).

### `c2s/1252`: hỏi bảng

- Hàm dựng `com.mh.sqlq.Y()`, mã native `__ngen_com_mh_sqlq_282 … native_Y173` ở `0x13980d0`. [Đo]
- Hàm chỉ dựng gói số `0x4e4` (1252) bằng constructor của `sqi`, rồi gửi. Không có lời gọi ghi trường nào, nên **thân gói rỗng** ([c2s-builders](../c2s-builders.md)). [Đo]

### `s2c/1252`: bảng Bạch Hổ

Hàm đọc là `com.mh.sqrj.a(sqi)`, mã native ở `0x16e451c`. Thứ tự đọc lấy từ các lần gọi `CallByteMethod`, `CallIntMethod`, `CallObjectMethod` của nó; tham số lấy từ lần gọi constructor `sqrk(int, int, int, int, long, Array, int, int)` ở `0x16e6414`. [Đo]

| # | Kiểu | Đích | Ý nghĩa |
|---:|---|---|---|
| 1 | u8 | `sqrk.a` | Trạng thái. `sqrj` có ba hằng số 0, 1, 2. Thứ tự "chưa mở / đang đánh / đã kết thúc" là [Suy luận] theo chữ của hộp thoại. |
| 2 | i32 | `sqrk.b` | Máu hiện tại của boss. |
| 3 | i32 | `sqrk.c` | Máu tối đa. `sqrk.b()` = b × 100 / c, là % máu trên hộp thoại. |
| 4 | i32 | `sqrk.d` | Số người tham gia (hộp thoại ghi "… người tham gia"). [Suy luận] |
| 5 | i32 | không lưu | Số dòng xếp hạng n. Code so với 65 (`cmp 0x41`); `sqrj` có hằng 64, nên đọc tối đa 64 dòng. |
| 6 | n × { i32, i32, string, i32 } | `sqrk.f` (Array của `sqrl`) | Mỗi dòng là `new sqrl(int a, int b, String c, int d)` rồi thêm vào Array. `c` là tên. Đoán `a` là hạng, `b` là mã nhân vật, `d` là sát thương. [Suy luận] |
| 7 | i32 | `sqrk.g` | Hạng của mình. `sqrk.c()` = g > 0: hiện "Bạn (hạng …)", không thì "Bạn - chưa gây sát thương". |
| 8 | i32 | `sqrk.h` | Đoán là sát thương của mình. [Suy luận] |
| — | long | `sqrk.e` | Không đọc từ gói: client luôn truyền 0. [Đo] |

Chữ của hộp thoại `com.g.c.sqid`: "Bạch Hổ Thống Lĩnh", "Đang tải...", "Chưa có ai gây sát thương". Trong `libgdx-flashds.so` còn có " người tham gia", "Hang chưa mở", "BẢNG CÔNG TRẠNG", "HP 0% - Đã kết thúc", "Bạn (hạng ", "Bạn - chưa gây sát thương". [Đo]

Hộp thoại được mở từ `com.g.sqa` và `com.g.m.sqai` (chưa đọc). Bấm nút làm mới (`sqig`) thì gửi lại `c2s/1252`; `sqif` và `sqie` đóng hộp thoại. [Đo]

<a id="bh1"></a>

## Đo BH1: `s2c/1252` ngoài giờ

Bot TS đăng nhập tiheo2 (akaito cấp 13, M1) lúc 15:08 ngày 20/11, gửi `c2s/1252` rỗng. Server trả ngay, dù nhân vật không ở trong hang và chưa đủ cấp 30:

```text
02 000003e8 000003e8 00000000 00000000 00000000 00000000      (25 byte)
trạng thái 2; máu 1000; máu tối đa 1000; 0 người; 0 dòng; hạng 0; 0
```

Bố cục khớp đúng hàm đọc tĩnh ở trên, đọc hết byte. Ngoài giờ trạng thái là **2** và máu đầy. Vì máu đầy, 2 nhiều khả năng là "Hang chưa mở", không phải "HP 0% - Đã kết thúc" như đoán trước đây [Suy luận]. Lúc đo là 15:08, ngoài khung 21:00–21:59. `bachHoBoard` của bot TS đọc gói này; app Rust chưa đọc. [Đo]

Cũng trong BH1: Làng Thanh Khê vẫn đúng 7 NPC như trước (Hương Lão, Vệ Binh, Thành Chủ, Bà Tư Hạnh, Lái Buôn, Pháp sư, Ngọc Nga), không có NPC mới nào dẫn vào hang. [Đo]

<a id="game-110"></a>

## Game 1.1.0: chuỗi liên quan

Chuỗi UTF-8 trong `libgdx-flashds.so` của APK 1.1.0 [Đo], cách hiểu là [Suy luận]:

| Chuỗi | Gợi ý |
|---|---|
| "Tham gia ngay" | Nút của một lời mời hay thông báo: nhiều khả năng đến 9:00 game hiện hộp mời vào Bạch Hổ, bấm thì gửi gói vào hang |
| "Kết quả Bạch Hổ" | Hộp kết quả khi boss chết hay hết giờ (mới so với 1.0.3) |
| "Bạn không đủ Xu để tham gia trận đánh này!" | Có thể vào trận Bạch Hổ tốn Xu |
| "Hang chưa mở", "BẢNG CÔNG TRẠNG", " người tham gia", "Bạch Hổ Thống Lĩnh" | Hộp bảng công trạng (`s2c/1252`) |
| "Luyện Ngục" | Tên map trên bản đồ thế giới (atlas chưa có map nào tên này) |
| "Ai đi Bạch Hổ không?" | Câu chat mẫu |

Chưa tìm được hàm native nào dùng "Tham gia ngay": bản 1.1.0 nạp chuỗi qua `string_pool` riêng của từng lớp, cách tìm xref của 1.0.3 không áp dụng được. [Chưa rõ]

**Vào hang:** đã biết (M15, cổng 1006, [19-luyen-nguc](19-luyen-nguc.md#hang-bạch-hổ-m24)). **Đánh boss thế nào: chưa đo.** Các nick nay đã trên cấp 30 (21/11: 80–91). Cách đo chắc nhất: lúc 21:00–21:59, trên điện thoại, nick cấp 30 trở lên, gắn Frida bắt gói như VG1 ([02-login](02-login.md#vg1)), rồi bấm "Tham gia ngay" (hay tìm nút Bạch Hổ ở Sự kiện). Gói gửi đi lúc đó là gói vào hang.

## Đọc tĩnh 1.1.0

Ngày 21/11: bậc, kết quả, gói thách đấu.

Nguồn: `libgdx-flashds.so` và jadx của bản 1.1.0 trên điện thoại. Cách tìm: mọi lớp native dùng chung một kho chuỗi (`native_jvm::string_pool::get_pool()` = `0x3899400`), mỗi chuỗi được nạp bằng `kho + độ lệch` (`add`, hoặc `mov`/`movk` rồi `add`). Quét các độ lệch đó trong `.text` thì ra hàm và lớp dùng chuỗi; thứ tự đọc gói lấy từ dãy `GetMethodID` của lớp đọc gói (`a ()B` = u8, `b ()S` = i16, `c ()I` = i32, `d ()J` = i64, `f ()String`). [Đo]

**Bạch Hổ có nhiều bậc.** Hộp "Kết quả Bạch Hổ" (`com.g.e.sqjx`) có chữ "Chưa có ai trong bậc này"; bảng công trạng (`com.g.e.sqjs`) có nút "Xem tất cả bậc". Các chữ hộp kết quả dùng nằm trong mảng `cstrings` của `com.mh.sqtq` (tạo lúc nạp lớp bằng `NewStringUTF`, rồi mỗi hàm đọc `cstrings[i]`): "Phiên ", "Bậc ", "Cấp ", "+", " - ", "   Ngưỡng ", " người", "Kết liễu: ", " (", ")", "Bạn: ", ", hạng ", " (chưa đạt ngưỡng)", "Bạn chưa đánh phiên này", "Đang diễn ra - HP ", "%", "Boss đã bị tiêu diệt", "Boss đã tẩu thoát - HP ", "Chưa có phiên nào". Ghép từng hàm của `sqtq` với trường nó đọc (`GetIntField` + tên trường) và chữ nó nối thì ra nghĩa của các trường [Đo]:

| Hàm `sqtq` | Đọc | Chữ hiện ra |
|---|---|---|
| `a(int)` | số bậc | "Bậc " + n |
| `a(sqtn)` | `c`, rồi `b`, `c` | "Cấp " + b + " - " + c, hay "Cấp " + b + "+" ở bậc cuối: **bậc là một khung cấp nhân vật** |
| `b(sqtn)` | `a(sqtn)`, `d`, `e` | "Cấp …   Ngưỡng " + d (số có dấu chấm) + "   " + e + " người" |
| `a(sqto)` | `a`, `c()` | theo `a`: 0 "Đang diễn ra - HP " + % máu; 1 "Boss đã bị tiêu diệt"; 2 "Boss đã tẩu thoát - HP " + %; khác "Chưa có phiên nào" (nhánh `cmp w8, 2` / `cmp w8, 1` / `cbnz`) |
| `b(sqto)` | `b` (i64) | "Phiên " + ngày giờ (`sqtg.a(long)`) |
| `c(sqto)` | `a()`, `f`, `g`, `h` | "Kết liễu: " + f + " (Bậc " + g + ")" + h (sát thương) khi `a()` (`e` > 0) |
| `d(sqto)` | `b()`, `j`, `k`, `m` | "Bạn chưa đánh phiên này" khi chưa đánh; không thì "Bạn: Bậc " + j + ", hạng " + k, thêm " (chưa đạt ngưỡng)" khi `m` sai |
| `e(sqto)` | `i`, `j` | bậc của mình trong danh sách bậc |
| `sqto.c()` | `a`, `d`, `c` | % máu = c × 100 / d |

Vậy: mỗi tối là một **phiên**, chung **một thanh máu boss**. Người chơi được chia **bậc theo cấp nhân vật**; mỗi bậc có **ngưỡng** sát thương (dưới ngưỡng thì "chưa đạt ngưỡng"), **số người** và bảng xếp hạng riêng. Bậc của mình do server gửi. [Đo]

**`1275` = Kết quả Bạch Hổ.** `com.mh.sqtm` có hằng 1275; `sqtm.a(sqi)` đọc `s2c/1275` thành `sqto`. `c2s/1275` là `sqnf.Z()` (rỗng), do hộp `sqjx` gửi khi mở từ nút "Xem tất cả bậc" (`sqjw.clicked` → `sqjx`). Bố cục [Đo thứ tự đọc; nghĩa theo bảng trên]:

```text
u8 trạng thái (sqto.a); i64 phiên (b); i32 máu (c); i32 máu tối đa (d); i32 id người kết liễu (e, > 0 khi có)
string người kết liễu (f); u8 bậc của họ (g); i32 sát thương của họ (h)
u8 n bậc (i), mỗi bậc sqtn:  u8 bậc (a); i16 cấp từ (b); i16 cấp tới (c); i32 ngưỡng (d); i32 số người (e); u8 m dòng
    mỗi dòng sqtp:  u8 hạng; i32 id; string tên; i16 cấp; i32 sát thương   (+ boolean client tự tính)
u8 bậc của mình (j); i32 hạng (k); i32 sát thương (l); u8 đạt ngưỡng (m)
```

**Bảng công trạng và nút Bạch Hổ.** Nút Bạch Hổ trên màn chơi (`com.g.r.sqae.touchDown`, lớp nghe chạm của thanh trên) chỉ mở hộp bảng công trạng `sqjs`; hộp gửi `sqnf.Y()` khi mở và khi Làm mới (`c2s/1252`). Không có gói "vào Bạch Hổ" riêng: vào hang rồi thách đấu boss như thường. [Đo]

**Gói thách đấu chọn theo loại quái.** `com.mh.sqeo.a(int loại, boolean z)` (`0xba2be4`): `loại == 2` hoặc `z` → **1181**; `loại == 1` → **1178**; còn lại → **15**. `sqip.a(sqkd, boolean, int, boolean)` (màn bản đồ, `0xf1ecf8`) đọc `loại` từ byte `sqkf.h` của thực thể rồi gọi `sqnf.b(String, Z)` (15), `sqnf.a(String, Z)` (1178) hay `sqnf.a(String, int, Z)` (1181). `s2c/43` không mang byte loại (byte `a` là hệ, [06](06-map-mobs.md#hệ-của-quái)), nên loại do nguồn của thực thể: quái của `s2c/43` là 0, boss của `s2c/1177` là 1, quái tỷ thí của `s2c/1180` là 2 (`c2s/1181`, [10](10-quests.md#s2c-1180)). App làm đúng quy tắc này: boss của `s2c/1177` → `c2s/1178`, còn lại `c2s/15`. Bạch Hổ đến qua `s2c/43` nên là loại 0: game gửi **`c2s/15`** cho nó, cờ `Z` = 1 ([BH2](#bh2)). [Đo]

**Khác:** "Bạn không đủ Xu để tham gia trận đánh này!" thuộc `com.mh.sqna` (lớp xử lý gói của server), nên là lời server trả cho một lần thách đấu, chưa biết của trận nào. "Không thấy boss trên bản đồ" thuộc `com.mh.b.sqa`, bộ "Tự động" có sẵn trong game: nó biết đi đánh boss trên bản đồ. [Đo]

<a id="bh2"></a>

## Đo BH2: một phiên thật

21/11, game 1.1.0 trên điện thoại, mimosa cấp 68 đứng trong Hang Bạch Hổ khu 0 từ 20:47; người dùng đánh tay, Frida ghi mọi gói (`captures/bh2-2026-11-21/bh2.jsonl`, 2.496 gói, không đưa lên git). [Đo BH2]

| Giờ | Gói | Gì xảy ra |
|---|---|---|
| 21:00:00 | `s2c/45` | "Bạch Hổ Thống Lĩnh đã phá vỡ Phong Ấn, đang ẩn náu tại Hang Bạch Hổ của Luyện Ngục" (gửi mọi người chơi). |
| 21:00:00 | `s2c/43` | Mob của hang: `mob800` "Bạch Hổ Thống Lĩnh" cấp 155, trường thứ hai 3 (bố cục 1.1.0). **Không có `s2c/1177`.** Trước 21:00 danh sách trống. |
| 21:00:37 | `c2s/15 ("mob800", 1)` | Game thách đấu boss bằng gói của quái thường, **cờ 1**, như mọi lần thách đấu bằng nút tấn công ở game 1.1.1 (cờ 0 là quái chạm vào ở game 1.0.3, B1). Không có `c2s/1178`. |
| 21:00:39 | `s2c/22`, `c2s/18`, `s2c/18` | Bàn cờ như đánh quái, `turnSeconds` 30. Máu boss trong `s2c/21` là -1 (giấu). |
| 21:01:12 | `s2c/21` (kết thúc), `s2c/10`, `s2c/36`, `s2c/1256` | Boss đánh 239 > 181 máu: thua sau một lượt. `reward` thua, 0 EXP, 0 xu; `s2c/10` **hồi đầy máu** (510/510); `s2c/36` trừ 1 độ bền mỗi món ("Nhẫn Long Cơ đã hỏng"). |
| 21:01–21:09 | `c2s/15` × 5 | Vào lại ngay mỗi lần (6–30 s sau khi thua, là thời gian người dùng bấm). Boss đánh 219–290 mỗi lượt; trận dài 30 s tới 2 phút. `s2c/1256` "Cần mặc Băng Kiếm để làm đầy Bình Huyết Linh". |
| 21:09:32 | `s2c/45` | "Bạch Hổ Thống Lĩnh vừa bị tiêu diệt bởi @XiaoMeiMei, công lớn thuộc về @LoveLove (51-100) và @thuthuy (30-50). Xem kết quả ở mục Bạch Hổ", rồi "Sứ quân Chiến dẫn đầu Bạch Hổ hôm nay". |
| 21:09:32 | `s2c/43`, `s2c/21` | `s2c/43` còn boss với trường thứ hai **1**; trận đang đánh kết thúc ngay (`won` true, 0 EXP). 3 s sau `s2c/43` của hang trống. |
| 21:09:32 | `s2c/1222`, `s2c/1256` | Thư mới "Quà tham gia Bạch Hổ" của Hệ Thống, "Quà tham gia Bạch Hổ đã gửi vào hộp thư". Thư: "Bạn đã đánh Bạch Hổ Thống Lĩnh ngày 21/11/2026 đủ ngưỡng tham gia của bậc 51-100", 5.000 Xu khóa (41) + 1 Đá cấp 5 (415). |
| 21:10:55 | `c2s/1275`, `s2c/1275` | Nút Bạch Hổ của thanh trên. 551 byte, **đọc hết đúng bố cục của [đọc tĩnh](#đọc-tĩnh-110)**, khớp từng số trên hộp: kết liễu XiaoMeiMei (bậc 2) 393.717; bậc 1 cấp 30–50 ngưỡng 3.000, 24 người; bậc 2 cấp 51–100 ngưỡng 12.000, 53 người; bậc 3 101–150 và bậc 4 151+ ngưỡng 30.000, 0 người; mimosa bậc 2 hạng 50, 15.261. Máu là **phần nghìn** (0 / 1000); `b` (i64) là giờ bắt đầu phiên (21:00:00.805). |

Đọc lại 04/12 (`captures/evidence-bh-timebar/bh21.ts`): 15 gói `s2c/21`, mỗi ~30,9–31,0 s; boss đánh 198–290, ba lần **453** đều có
cờ thứ ba = 1 (chí mạng) và kết liễu. Mọi gói `s2c/19`, `s2c/21` gửi nội lực, nộ của `mob800` là −1 (không đổi; `s2c/22`: 0/100), nên
boss **không có thanh nộ tăng dần**: hàng nộ của bảng boss là thanh thời gian tới đòn kế, client tự đếm 30 s
([battle-screen](../battle-screen.md#thanh-thời-gian-bạch-hổ)).

Cũng thấy: bảng **Tự động** của game gửi `c2s/1276` (u8 0), server trả `s2c/1276`; mimosa có 0:00:00 giờ tự động. Phiên này kéo dài 9 phút 32 giây.

## App: cửa sổ Bạch Hổ (21/11, viết lại theo BH2)

Nút **Bạch Hổ** ở cuối thanh bên mở cửa sổ chung cho mọi nick ([BachHoModal.tsx](../../../app/desktop/src/views/BachHoModal.tsx), [bachho.rs](../../../app/core/src/bot/bachho.rs)):

- Chọn **giờ bắt đầu** và **giờ kết thúc** (mặc định 21:00–22:00, giờ Việt Nam), tích các nick đang trong game từ cấp 30, bấm **Bắt đầu**.
- **Tab nhóm cấp** (24/11) trên danh sách nick: **Cấp 1–50**, **Cấp 51–100**, **Cấp 101–150** (nick trên 150 cũng ở tab cuối); mỗi tab ghi số nick trong game và số nick đã tích, nháy khi có nick đang chạy. Nick đang vào game (chưa biết cấp) hiện ở mọi tab. **Chọn tất cả** chỉ chọn hay bỏ các nick ở tab đang mở; **Bắt đầu** gửi mọi nick đã tích, ở tab nào cũng vậy; tiêu đề danh sách ghi "N đã chọn ở tab khác" khi có. Tab đang mở được nhớ; lần đầu mở tab có nhiều nick nhất.
- Mỗi nick dừng việc đang làm (Tự đánh, Nhiệm vụ), nhớ map và khu đang đứng, rồi **vào Hang Bạch Hổ ngay** (Bản đồ thế giới → Cổng Luyện Ngục → cổng 1006) và đứng trong hang đợi tới giờ bắt đầu ("Đã vào hang, đợi tới 21:00, còn …"). Trước 23/11 nick đứng yên chỗ cũ tới giờ bắt đầu mới đi.
- Tới giờ: đi qua **Bản đồ thế giới** `c2s/11 ("M99", 0, -1)` → `s2c/11` (cờ 0) → `c2s/13 ("M99", 14)` → Cổng Luyện Ngục (M15) → cổng 1006 → Hang Bạch Hổ (M24). Đường này đo ở LN1 (`captures/pl1-2026-11-20/3-frida-tiheo1.jsonl`, dòng 2289–2353) và chạy thật 21/11 (mimosa từ M5). [Đo LN1, BH2]
- Trong hang: boss là con của `s2c/43` có tên chứa "Bạch Hổ" (không có thì con đầu tiên của hang). Chưa có thì cứ 5 giây hỏi lại `c2s/43`. Boss vào hang (`s2c/43`, hay `s2c/45` "phá vỡ Phong Ấn") thì thách đấu ngay bằng **`c2s/15 (mobId, 1)`** như game. Vào được trận thì đánh (thuật toán v3), hết trận thì thử lại sau **Chờ vào trận lại**. [Đo BH2]
- **Thời gian chờ riêng** (dưới giờ bắt đầu/kết thúc, nhớ trong máy, mặc định **0** cả hai, tối đa 10 giây, bước 0,1): **Chờ giữa các nước** (giữa hai nước của mình trong trận; mỗi nước vẫn đợi server trả lời nước trước, `runner_v3` TimedMove) và **Chờ vào trận lại** (từ hết trận tới lần thách đấu sau). Thời gian chờ của Cài đặt đánh (Chờ trước mỗi lượt đi, ngẫu nhiên) không dùng trong Bạch Hổ: trận boss tính giờ, boss đánh mỗi 30 s dù mình làm gì, nên đi càng nhanh càng nhiều sát thương (`BachHoPace`, gửi theo `Command::BachHo`). Server có chặn nước đi quá nhanh không thì chưa đo.
- **Thời gian chờ riêng từng nick** (24/11): nút đồng hồ ở dòng mỗi nick mở hai ô Chờ giữa các nước và Chờ vào trận lại cho riêng nick đó (cùng giới hạn); chỉnh là nick đó có số riêng, hiện cạnh cấp ("0,5 s · 1 s"), **Dùng số chung** bỏ số riêng. Số riêng nhớ trong máy theo nick. Bắt đầu gửi mỗi cặp số một lần (`bach_ho_start` cho nhóm nick cùng số), nên phần lõi không đổi; nick đang chạy dùng số mới từ lần Bắt đầu sau.
- **Thuật toán trong trận** ([07-auto-battle](07-auto-battle.md#trận-tính-giờ-nhìn-2-nước-một-kỹ-năng-theo-kế-hoạch-2111)): nhìn 2 nước, chỉ dùng Hỏa Kiếm Thuật (hoặc kỹ năng gốc khi chưa học) ngay khi đủ nội lực, máu boss phần nghìn không được tính là máu thật. `s2c/21` lúc boss chết (và lúc hết giờ) có kèm quân rơi bù; trước 21/11 app đọc lỗi ở byte 17 nên trận cuối bị coi là "Server đã huỷ trận" và không được lưu (mokali: bảng trận 56 737, `s2c/1275` 60 530).
- Đêm 21/11 app 2.1.0 đã đánh thật với 9 nick (21:00–21:09): mokali 463 nước, 131,5 sát thương mỗi nước, 1,08 s một nước, gấp khoảng 4 lần mimosa chơi tay (2,56 s một nước, 129 mỗi nước). [Đo, cllt.db]
- Trong trận, mỗi lần boss đánh (`s2c/21`, khoảng 30 s) app hỏi lại Kết quả Bạch Hổ, tối đa 15 s một lần, để thanh máu boss trong cửa sổ luôn mới.
- **Tự sửa đồ**: trước mỗi lần thử, món đang mặc nào hỏng (độ bền 0) thì sửa bằng Búa Sửa Chữa trong túi (`c2s/48`), **kể cả khi Tự sửa đồ của nick tắt**, vì đánh liên tục làm hỏng đồ. Hết búa thì báo một lần rồi đánh tiếp.
- **Dừng**: `s2c/45` "… vừa bị tiêu diệt …" (hay "… tẩu thoát …", câu này chưa đo), `s2c/1275` báo trạng thái 1 hay 2, hoặc hang trống sau khi đã thấy boss; tới giờ kết thúc; hay bấm Dừng. Thư quà **không tự nhận** (người dùng muốn để trong Hòm thư).
- **Ra khỏi hang:** atlas (`data/maps.json`) không có cổng của M24 và M15, nên Nhiệm vụ và Đổi map đứng trong hang nhảy qua Bản đồ thế giới tới map gần đích nhất rồi đi tiếp bằng cổng ([features](../../integration/rust/features.md)). Trước đó (21/11) nick trong hang báo "chưa biết đường qua cổng tới đó" và không làm nhiệm vụ được.
- App không đọc bảng công trạng (`c2s/1252`): người dùng không cần bảng xếp hạng (21/11).
- Sau mỗi trận và lúc xong, app hỏi **Kết quả Bạch Hổ** (`c2s/1275`). Dòng của nick hiện chỗ đứng ("Bậc 2 (cấp 51–100), hạng 50, 15.261 sát thương", thêm "(chưa đạt ngưỡng …)" khi dưới ngưỡng), nhật ký ghi máu boss hay ai kết liễu. Gói trả lời không do app hỏi chỉ cập nhật chỗ đứng.
- Mỗi trận vào được lưu vào lịch sử trận (`cllt.db`) như mọi trận, nguồn **Khác**; xem ở Thống kê của nick → Trận. Lúc xong nhật ký có dòng tổng "Xong Bạch Hổ: … lần thử, … trận (… thắng), … sát thương".
- Mỗi nick một dòng: đang làm gì, số lần thử, số trận, sát thương; nút **Dừng**, và **Quay về** khi xong: nhảy qua Bản đồ thế giới về đúng map cũ rồi sang khu cũ.
- Test: `app/core/tests/bachho.rs`: đường đi và quay về theo đúng byte của LN1; theo đúng byte của BH2: boss trong `s2c/43` → `c2s/15 ("mob800", 1)` ngay, `s2c/45` báo boss chết thì dừng, hang trống thì dừng, `s2c/1275` 551 byte đọc như hộp của game ([fixtures/bh2-s2c1275.hex](../../../app/core/tests/fixtures/bh2-s2c1275.hex)), tự sửa đồ trước khi thách đấu; và `test/world.test.ts` (`bachHoResult`).

Thư "Quà tham gia Bạch Hổ" của Hệ Thống có trong hòm thư tiheo1 (`s2c/1215`, LN1 dòng 1508): tham gia có quà qua thư. [Đo LN1]

<a id="bang-cong-trang-120"></a>

## Bảng công trạng và nút trong trận (REA 1.2.0, 06/12)

Đọc tĩnh, không dùng điện thoại hay tài khoản. Nguồn: `captures/apk-1.2.0-vc10/` (jadx + `libgdx-flashds.so` arm64). Thân hàm đọc bằng trace JNI (`trace.sh`, `jtrace.py`; pool chuỗi 1.2.0 ở vaddr `0x3c66ab0`, file `0x3c5eab0`) và **chạy giả lập Unicorn** (bộ `emu` của skill mock-ui), ghi lại mọi lời gọi dựng UI cùng tham số số thực. Script trong scratchpad `rea-bachho/emu/` (đã xoá khi khởi động lại thì chạy lại theo tên hàm và địa chỉ dưới đây).

Nhãn trong mục này: **[Đo]** = đọc thẳng từ binary (hằng số, chuỗi, thứ tự lời gọi, kết quả giả lập). **[Tính]** = suy ra từ các hằng số [Đo] cộng luật bố cục của libGDX (REA.md), chưa so với ảnh chụp.

### Một hộp, mỗi bản một tên

| Bản | Hộp bảng công trạng | Ghi chú |
|---|---|---|
| 1.0.3 | `com.g.c.sqid` | Chưa có "Xem tất cả bậc". |
| 1.1.0 | `com.g.e.sqjs` | |
| 1.1.1 | `sqjt` / `sqjq` | |
| 1.1.2 | `com.g.e.sqjq` | `register_methods` `0x2dd8f80`, có "Xem tất cả bậc". |
| 1.2.0 | `com.g.e.sqjv` | Dưới đây. |

`sqid` và `sqjs` **là cùng một hộp** đổi tên theo bản obfuscate (cùng chuỗi, cùng gói 1252, cùng nút Làm mới). Hộp "Kết quả Bạch Hổ" (gói 1275) là hộp khác: 1.1.0 `sqjx`, 1.2.0 `com.g.e.sqka`. [Đo]

Lớp khác ở 1.2.0: dữ liệu `com.mh.squb`, dòng `com.mh.squc`, hàm đọc `com.mh.squa.a(sqn)` `0x19ef6b8`, runnable `com.mh.sqrb.run` `0x1839860`, HUD trận `com.g.v.sqad` + bộ nghe chạm `com.g.v.sqae`, cảnh trận `com.mh.sqmd`, vẽ dòng `com.g.a.sqr`, danh sách `sqbn`. [Đo]

### Nút trong trận (cạnh nút Chat)

Nút thuộc **HUD trận** `sqad`, không phải HUD bản đồ. Nút Bạch Hổ của HUD bản đồ (`com.g.v.sqfv.touchDown`, chủ là `sqfu`) mở **hộp Kết quả `sqka`** (1275), khớp BH2 (bấm nút thanh trên → `c2s/1275`). Câu ở mục 1.1.0 "nút thanh trên chỉ mở bảng công trạng" là nhầm: `sqae` là bộ nghe chạm của HUD trận. [Đo]

| Mục | Giá trị | Nguồn |
|---|---|---|
| Ảnh | `com.mh.r.sqh.ar` = (`i-rank`, 44, 44); nút Chat `sqh.aI` = (`iconchat`, 44, 44). Ảnh dự phòng khi chưa tải: `sqk.q` (rank), `sqk.m` (chat). Ảnh `i-rank.png` của remake là 88×88 (vẽ ở 44×44). | giả lập `sqh.<clinit>` [Đo] |
| Vẽ | `sqad.a(Batch, Tex, x, y)` (`0x38bac44`) → `sql.b(batch, tex, x, y, 44, 44, 0)`: 44×44, không nền, không chữ. | [Đo] |
| Ô ngang | Hàm bố cục `0x38af734` (sqo.g = 0): chat `j` = (W−149, H−44, 44, 44); rank `k` = (j.x − 48, j.y, 44, 44); cài đặt `l` = (j.x + 48, j.y, 44, 44). Toạ độ y hướng lên (libGDX). Ở 1068×500: k = (871, 456), j = (919, 456), l = (967, 456), tức **sát mép trên** (y-down 0), rank bên trái chat cách 4 px. | giả lập [Đo] |
| Ô dọc | k = (W−149, H−44−`squ.e()`, 44, 44); l = (W−52, cùng y); chat `j` dời sang cột nút (x lấy từ `sqdo`, y −18, 52×70). | giả lập [Đo]; x của cột `sqdo` chưa đọc |
| Khi nào hiện | Hàm vẽ `0x38b3810` chỉ vẽ `k` khi `sqmd.b()` (`0x134b77c`) đúng; `sqmd.b()` trả về **static `sqmd.q`** (không phải `g`). Theo [battle-screen](../battle-screen.md) (1.1.2), `q` là byte ngay sau byte lượt của `s2c/22`: 1 ở cả 6 trận Bạch Hổ BH2, 0 ở quái thường và boss bản đồ. | [Đo] (1.2.0 chưa kiểm lại parser `s2c/22`) |
| Chạm | `sqae.touchDown` (`0x38a87dc`), bắt ngay lúc **chạm xuống**, xét theo thứ tự: (1) `l` → bật/tắt `sqex.a(Z)`; (2) **chỉ khi `sqmd.b()`**: `k` → `com.g.sqa.Y().show(sqlc.b().d())`; (3) `j` → `sqa.i().a(stage, "Chat", new sqaf, null)`; (4) cột nút `sqdo`. Trúng thì trả `true`. Khi `q` = 0 thì chạm vào chỗ `k` không làm gì. | [Đo] |
| Hộp | `sqa.Y()` (`0x27518b8`): singleton lười trong static `sqa.N`, tạo `sqjv` lần đầu rồi dùng lại. `sqa.f()` (`0x2733fc4`) gọi `hide` cho cả `sqa.N` (`sqjv`) và `sqa.O` (`sqka`) nếu đã tạo; gọi lúc nào chưa đọc. | [Đo] |

### Hộp `sqjv`: dựng

Constructor `0x2efc16c` [Đo]:

- `super("", skin, "dlg-no-bg")`, modal, không kéo được.
- Lớp nền là một Widget phủ màn (fillParent, touchable), bộ nghe `sqjw`, đẩy xuống dưới cùng. Chạm **ngoài** khung `e` thì `hide`; chạm trong khung không làm gì (hit-test dùng `e.localToStageCoordinates` và w/h của `e`).
- Khung `e`: Table, nền `draw-bg-dlg-white` = NinePatch(`panel_dialog_white`, 20, 20, 44, 20).
- Góc: `sqat(S, T, U, V, 36, false)`. `false` là **không có góc trên phải** (chỗ đó dành cho nút X). Giả lập: TL ở (0, h−36), BL ở (0, 0), BR ở (w−36, 0), cỡ 36. Tên S/T/U/V = `frame_corner_tl/tr/bl/br` lấy theo tài liệu 1.1.2 ([hud-windows](../hud-windows.md)).
- Bề rộng nội dung W = `sqau.a(480, drawable)`: ngang **480**; dọc min(480, `sqo.h` − 20 − 20).
- Tiêu đề: `sqiz(draw-title-bg, 240, 24)`, chữ **"BẢNG CÔNG TRẠNG"**, font `sqez.x` = `chelthmbd18` (có viền). Chữ rộng 152,6 nên tấm tiêu đề 240×40.
- Nhãn `h`: `lb-regular-18`, màu `sqb.p` = **#0b1b59**, căn giữa.
- Nhãn `i`: `lb-regular-14`, `Color.DARK_GRAY` (#3f3f3f), căn giữa.
- Danh sách `sqbn(W, new sqr())`, `a(34, 0)`: **dòng cao 34, khoảng cách 0**. Bọc trong `ScrollPane(skin, "inventory")`: chỉ cuộn dọc, không mờ thanh cuộn, không kéo quá (overscroll tắt). Nền `inventory` là `panel_list`, lề 14 mỗi phía ([ui-colors](../ui-colors.md)).
- Nhãn `j`: `lb-regular-18`, #0b1b59. Nhãn `k`: `lb-regular-18`, #0b1b59, căn phải.
- Nút **"Làm mới"**: TextButton `blue-bd-2-16` (bộ nghe `sqjy`). Nút **"Xem tất cả bậc"**: TextButton `blue-bd-2-16` (`sqjz`).
- Hàng của mình (Table): `add(j).left().padLeft(12).expandX().fillX()`; `add(k).right().padRight(12)`.
- Hàng nút (Table): `add(Làm mới).width(110).height(34).padTop(4).padBottom(6).padRight(8)`; `add(Xem tất cả bậc).width(150).height(34).padTop(4).padBottom(6)`.
- Các hàng của `e`:

| Hàng | Nội dung | Ô |
|---:|---|---|
| 0 | tiêu đề | growX, padTop(−44−14 = **−58**) → hàng cao 0 |
| 1 | `h` | growX, padTop 4 |
| 2 | `i` | growX |
| 3 | ScrollPane | growX, **height 260**, padTop 6 |
| 4 | hàng của mình | growX, width(W), padTop 6 |
| 5 | hàng nút | growX |

- Gốc: Table (fillParent, center), `add(e).size(e.prefW, e.prefH)`; cỡ cố định lúc dựng. contentTable `add(gốc).expand().fill()`.
- Nút X: `Button(skin, "btn-close")`, `setSize(36, 36)`, thêm vào Table gốc. `b()` (`0x2f0e238`, gọi trong constructor và khi layout) đặt X ở (e.x + e.w − 36, e.y + e.h − 36): **góc trong trên phải của khung** (giả lập e = (100, 50, 520, 400) → (584, 414)).
- Cuối constructor: `pack()`, `d()`, `b()`.

### Hộp `sqjv`: mở, nút, vẽ

- `show` (`0x2f0f7b4`) [Đo]:
  1. `d()`: `h` = "Bạch Hổ Thống Lĩnh"; `i`, `j`, `k` = ""; chữ danh sách rỗng "Đang tải..."; mảng dòng = null.
  2. `c()`: `sqnj.b().Z()` = `new sqn(1252)`, `m()`, `c(true)`: gửi **`c2s/1252` rỗng**.
  3. `super.show(stage, null)`: không hiệu ứng mờ dần.
  4. `sqau.a(this, stage, e)` (a8, `0x2a1df0c`): hộp `setBounds(0, 0, W, H)` của màn; tỉ lệ = min(1, W/w, (H−16)/h) (`sqau.a5`); màn dọc bật transform + scale và padTop(`squ.e()`). Đổi cỡ màn thì căn lại (a12).
- Vẽ (draw5): nếu `com.d.sqk.aA` (`ui/dim_overlay`, viền 4, tâm đen alpha 102/255) có thì vẽ phủ (0, 0, w, h) của hộp trước `super.draw`: **làm tối cả màn**. [Đo]
- Nút [Đo]:
  - X (`sqjx`): `hide(null)`.
  - Làm mới (`sqjy`): `sqjv.a(sqjv)` → `c()`: **chỉ gửi lại 1252**, không về "Đang tải...", chữ cũ giữ đến khi gói mới tới.
  - Xem tất cả bậc (`sqjz`): `hide(null)` rồi `sqa.Z().show(getStage())` = hộp Kết quả `sqka` (gửi `c2s/1275`).
  - Chạm vào một dòng: callback `a(int, int)` rỗng; `sqr.a(squc)` = false. Dòng không bấm được.
- Gói về: `sqrb.run` gọi `sqa.Y().a(squb)` **dù hộp đang mở hay không** (hộp được tạo nếu chưa có). [Đo]

### Điền dữ liệu `a(squb)` (`0x2f10dc8`, giả lập) [Đo]

| Nhãn | Chữ |
|---|---|
| `h` | "Bạch Hổ Thống Lĩnh" + **3 dấu cách** + `b(squb)`. `b`: trạng thái 1 → "HP 0% - Đã kết thúc"; 2 → "Hang chưa mở"; khác (0, 3, …) → "HP " + `squb.b()` + "%". `squb.b()` = c > 0 ? b × 100 / c (chia nguyên, cắt: 1/1000 → 0, 999/1000 → 99) : 0. |
| `i` | d + " người tham gia" |
| danh sách | chữ rỗng đổi thành "Chưa có ai gây sát thương"; nạp mảng dòng; `invalidateHierarchy`. |
| `j`, `k` | `squb.c()` (f > 0): `j` = "Bạn (hạng " + f + ")", `k` = `sqtm.a(g)` (phân nghìn bằng "."). Không thì `j` = "Bạn - chưa gây sát thương", `k` = "". |

Vậy trạng thái 2 = "Hang chưa mở" (khớp BH1: ngoài giờ, máu đầy, trạng thái 2), 1 = đã kết thúc, 0 = đang đánh. [Đo, theo chữ client hiện]

### Gói `s2c/1252` ở 1.2.0 (`squa.a1`, giả lập) [Đo]

```text
u8  trạng thái (squb.a)
i32 máu (b)    i32 máu tối đa (c)    i32 số người (d)    i32 n
n × { i32 hạng (a), i32 mã nhân vật (b), string tên (c), i32 sát thương (d) }  → squc
i32 hạng của mình (f)    i32 sát thương của mình (g)
```

Không còn trường long. n ≤ 64 đọc bình thường; n ≥ 65 thì hàm dừng sau 17 byte đầu và **không dựng `squb`** (hộp giữ "Đang tải..."). Gói không có trường bậc.

### Vẽ một dòng (`sqr.a1` `0x28a4efc`, giả lập) [Đo]

Dòng (x, y đáy theo y-up, w, h = 34). Chữ đặt ở textY = y + (h + `sqez.J.b()`)/2, `b()` = 22 với regular18 → y + 28 (`sqd.a` vẽ tại y − 4, xem REA.md). Không nền dòng, không vạch ngăn (`sqbn.a(sqcg)` trả null cho `sqr` nên field `d` null).

| Cột | Chữ | Font | Màu | x, căn |
|---|---|---|---|---|
| Hạng | `String.valueOf(hạng)` | `sqez.s` = chelthm 18 | `sqr.a(hạng)`: 1 **RED**, 2 **BLUE**, 3 **ORANGE**, khác **BLACK** (màu `Color` của libGDX) | x + 26, giữa |
| Tên | tên; rỗng/null → "—" | regular 18 (`sqez.J`) | BLACK; dòng của mình #0b1b59 | x + 48, trái |
| Sát thương | `sqtm.a(long, ".")` | regular 18 | DARK_GRAY; dòng của mình #0b1b59 | x + w − 12, phải |

- Vẽ xong trả màu font về WHITE.
- "Dòng của mình" (`sqr.b(squc)`): nếu id của mình `sqio.f.e` > 0 thì so `row.b == id`, không thì so tên (khác rỗng và bằng `sqio.d`).
- `sqbn`: prefW = 480; prefH = 0 khi rỗng; vẽ dòng từ trên xuống (y-up: chiều cao − 34·(i+1)). Danh sách rỗng: chữ regular16 (`sqez.I`) BLACK, căn giữa, y = (h + 20)/2.

### Vị trí ở màn 1068×500, ngang (y-down) [Tính]

Cao nhãn theo `gdx_layout.py` + `game-assets/fonts/msdf/chelthm_regular.fnt`: 18 → 20, 14 → 15, 16 → 17. Chữ "Xem tất cả bậc" chelthm 16 rộng 109,3; "Làm mới" 64,7.

- Rộng: ScrollPane prefW = 480 + 28 = 508 → cột 508, khung 508 + 20 + 20 = **548**.
- Cao: 44 + 0 + 24 (4 + 20) + 15 + 266 (6 + 260) + 26 (6 + 20) + 44 (34 + 4 + 6) + 20 = **439**.
- Hàng của mình bị ô width(480) giới hạn 480, căn giữa cột (lệch 14). Hàng nút căn giữa: tổng 268, lệch 120.

| Phần | (x, y, w, h) |
|---|---|
| Khung | (260, 28, 548, 439) |
| Tấm tiêu đề | (414, 23, 240, 40) |
| `h` | x 280..788, y 76, cao 20 |
| `i` | y 96, cao 15 |
| ScrollPane | (280, 117, 508, 260); vùng trong (294, 131, 480, 232): **6 dòng đủ** (6,8 dòng thấy) |
| Hàng của mình | (294, 383, 480, 20); `j` từ x 306, mép phải `k` ở 762 |
| Làm mới | (400, 407, 110, 34) |
| Xem tất cả bậc | (518, 407, 150, 34) |
| X | (772, 28, 36, 36) |
| Góc | TL (260, 28), BL (260, 431), BR (772, 431), cỡ 36 |

### Còn mở

- **Danh sách là của bậc nào.** `s2c/1252` không có trường bậc; client chỉ vẽ mảng server gửi. Chưa từng bắt được `s2c/1252` trong giờ (`bh2.jsonl` không có). Cần đo: mở bảng trong trận Bạch Hổ khi đã có người đánh.
- Parser `s2c/22` của 1.2.0 có còn ghi `sqmd.q` không (chỉ tài liệu 1.1.2 nói vậy); chưa trace lại.
- Bề rộng thanh cuộn dọc của style `inventory` khi quá 6 dòng (dòng bị hẹp lại bao nhiêu).
- Lệch pixel chính xác của chữ trong dòng và nhãn: phụ thuộc quy ước y − 4 của `sqd.a` và số đo font; chưa so ảnh.
- x của cột nút `sqdo` khi màn dọc (vị trí Chat dọc).
- Tên S/T/U/V của `sqk` ở 1.2.0 (lấy theo 1.1.2).
- Trạng thái 0 và 3+: client hiện "HP x%" như nhau; server gửi 3 bao giờ chưa biết.
- `sqa.f()` được gọi lúc nào (đóng cả hai hộp: rời trận? đổi map?).
- Kích thước khung [Tính] chưa so với ảnh chụp thật.

## Bản làm lại: Lịch sử phiên (khác game gốc, chủ game chọn 08/12)

Game gốc chỉ có phiên gần nhất: hộp "Kết quả Bạch Hổ" (`s2c/1275`) và bảng công trạng mất khi phiên sau mở. Bản làm lại
giữ **mọi phiên** đã hết (bị tiêu diệt hay tẩu thoát), **cả bảng** (mọi bậc, mọi dòng), **mãi mãi**, xem được trong game và
trên trang quản trị, ví dụ để biết phiên nào ai đứng đầu mỗi bậc, ai kết liễu. Đây là tính năng chủ game chọn ngày 08/12,
game gốc không có.

- **Server** ([boss.md](../../../game-server/docs/rules/boss.md#lịch-sử-phiên)): lúc phiên hết, `Pool` dựng cả bảng
  (`boss::Record`) và gửi kèm `Event::Ended`; việc chạy nền boss ghi vào database **ngoài khoá boss** (migration 0056:
  `boss_sessions`, `boss_session_tiers`, `boss_session_rows`), lỗi database thì thử lại mỗi 5 giây (tối đa 120 lần), ghi lại
  không thành hai dòng (khoá spawn + lúc mở). Phiên đang mở lúc server dừng thì mất (như trước).
- **Gói** (giao thức 11): c2s/s2c 73 BossHistory (danh sách, mới trước, 20 phiên một trang: lúc mở, lúc hết, kết quả, người
  kết liễu, số người tham gia, người đứng đầu mỗi bậc), c2s/s2c 74 BossSession (một phiên: mã, lúc hết, rồi đúng bố cục
  BossBoard, mỗi bậc tối đa 255 dòng, dòng "của mình" tính trên cả bảng). Bố cục: README của game-server, bảng Giao thức.
- **Unity**: cửa sổ Kết quả Bạch Hổ (`BachHoWindow`) có nút **Lịch sử** ở góc phải hàng nút → danh sách phiên (ngày giờ
  mở theo giờ Việt Nam, Bị tiêu diệt / Tẩu thoát, người kết liễu, số người; "<" "Trang x/y" ">") → chạm một phiên mở đúng
  bảng như cửa sổ đang mở, chỉ đọc, đầu bảng ghi giờ phiên; **Quay lại** về danh sách rồi về bảng đang mở. Ngang và dọc.
  Server từ chối bằng Notice thay vì gói trả lời (mã phiên không còn, spawn không phải boss): `RemoteBoss` đang chờ trang
  hay bảng thì báo `HistoryRefused` / `SessionRefused`, dòng trạng thái thành lời của Notice (rỗng thì "Không tải được, thử
  lại sau") thay cho "Đang tải..." mãi; bảng phiên tới sau vẫn đổ đè như thường. Mất kết nối thì quên các lần đang chờ.
- **Trang quản trị**: Boss → tab **Lịch sử** (`/bosses/history`): bảng phiên (giờ, boss, kết quả, kết liễu, hạng 1 từng bậc,
  số người), bấm một dòng mở ngăn kéo có cả bảng từng bậc (hạng, tên, cấp, sát thương, đủ ngưỡng).

## Chưa rõ, cần đo thật

- Ý nghĩa thật của trạng thái 0 và 1 (2 đã thấy ngoài giờ, BH1), của hai số trước tên trong mỗi dòng, và của số cuối. Cần một `s2c/1252` trong giờ, khi đã có người đánh.
- Câu `s2c/45` khi boss tẩu thoát (hết giờ mà chưa chết); app đoán có chữ "tẩu thoát".
- Nghĩa của trường thứ hai `s2c/43` (3 thường, 1 lúc boss chết). Cờ `c2s/15` đã rõ: game 1.1.1 gửi 1 cho mọi lần thách đấu bằng nút tấn công, quái thường cũng vậy (đo hai lần ngày 22/11, một lần ngay sau khi mở game chưa mở Tự động); 0 là quái chạm vào ở game 1.0.3 (B1). Bot TS và app gửi 1 từ 22/11 ([05-battle](05-battle.md#c2s-15)).
- Sát thương mỗi trận nằm ở đâu trong `s2c/21` (1.480 byte chưa đọc); mức sát thương của Bình Huyết Linh; quà của top 5 và người kết liễu.
