# Đi lại giữa các bản đồ: gói tin, khoá, hộp cổng

Ngày 03/12/2026, lần đo **MT1**, game 1.2.0 (vc10):
- Điện thoại: nick phamnguyen cấp 2, M1. Bắt gói bằng Frida (logger 1.2.0 `captures/v120-2026-12-01/agent.js`, writer `com.mh.sqfk.a`,
  reader `com.mh.sqpy.e`) và quay màn hình.
- Bot TS: nick Tiheo2 = akaito cấp 105. Thử mọi dòng của Bản đồ thế giới và mọi cổng của từng map vào được. Bot chỉ gửi
  `c2s/11`, `c2s/13`, `c2s/43`.

Dữ liệu (git-ignore) nằm ở `captures/mt1-2026-12-03/`:
- `pk.jsonl`: gói của điện thoại.
- `records.log`: Frida đọc bản ghi chỗ.
- `mt1-*.mp4`: video.
- `probe/`: sự kiện và trace của bot. Script bot là `probe.ts` cùng thư mục.

Tài liệu cũ hơn, bài này gom lại và cập nhật:
- [06-map-mobs](events/06-map-mobs.md#bản-đồ-đã-quét-s1-s2): các lần quét S1–S3, MP1–MP4, HB1.
- [08-server-map-zone](events/08-server-map-zone.md#world-map): gói Bản đồ thế giới.
- [Qua cổng](events/06-map-mobs.md#qua-cổng), [Chờ qua cổng](events/06-map-mobs.md#chờ-qua-cổng): REA tĩnh.
- [19-luyen-nguc](events/19-luyen-nguc.md), [17-bach-ho](events/17-bach-ho.md).
- [map-swap](map-swap.md): hình lúc đổi cảnh và đổi khu (REA tĩnh 05/12: không mờ, màn đen lúc dựng cảnh, hộp chờ đổi khu).

## Tóm tắt

- Mọi cách đổi map đều đi qua **một gói `c2s/13 (string mapId; i32 mã)`**. `mapId` là map đang đứng, hoặc `"M99"` khi chọn trên Bản đồ
  thế giới. `mã` là mã cổng, dòng của Bản đồ thế giới, hay mã NPC (nói chuyện với NPC dùng cùng opcode).
- Server trả một trong hai gói:
  - `s2c/13 (mapId, i32 thứ tự map, u8 0, u8 0xff)`: được đi. Client xin tiếp `c2s/11` (bản đồ) rồi `c2s/43` (quái).
  - `s2c/1256 (u8 1, string lời)`: bị từ chối.
- Cổng loại 0 dẫn tới `"M99"` (biển "Bản đồ", "Trở Về", "Sơn Vi") thì server trả `s2c/13 ("M99", …)` và client mở Bản đồ thế giới.
- **Bản đồ thế giới nhảy thẳng tới mọi map không khoá, từ bất cứ map nào.** Bot đi từ M1 tới M14, M18–M24 không cần qua cổng. Điều kiện
  vào giống hệt khi đi bằng cổng.
- Map khoá có bốn kiểu: theo **cấp**, theo **nhiệm vụ chính** (M3, M4, M6, M7, M8, M11–M14), **chưa mở** (M16, M17), và **cổng ra
  bị chặn** (M22, M23). Thiếu cả cấp lẫn nhiệm vụ thì server trả lời cấp. Luyện Ngục
  còn đòi nhẫn khi đánh quái, Hang Bạch Hổ có giờ boss; hai luật này không chặn việc vào map.
- Lúc đăng nhập, client nhận **`s2c/1274`**, gồm đồ thị cổng của cả game và cấp yêu cầu của **29** map (giải lần đầu ở MT1, xem dưới).

## Các cách đổi map và gói của từng cách

| Cách | Client gửi | Server trả | Đo |
|---|---|---|---|
| Đi bộ vào biển cổng (loại 0) | Đang giữ hướng về phía biển và hitbox chạm hộp bản ghi thì client **tự gửi** `c2s/13 (map, mã cổng)`. Không cần bấm nút. Trong lúc đi, client gửi `c2s/1169` (vị trí) khoảng 120 ms một gói | `s2c/13` hoặc `s2c/1256` | MT1: phamnguyen đi sang trái tới biển Cổ Phong. `c2s/13 000000024d31 000003f2` ("M1", 1010) được gửi đúng lúc chạm biển; 29 ms sau có `s2c/1256` "Bạn phải đạt cấp 130 mới vào được Cổ Phong" |
| Nút **Vào** (hiện ở đáy màn khi đứng ở cổng) | `c2s/13 (map, mã cổng)`, giống hệt gói ở trên | như trên | MT1: bấm Vào ở Cổ Phong |
| Vòng xoáy (loại 1: Luyện Ngục, Hang Bạch Hổ, cổng ra) | `c2s/13 (map, mã)` | `s2c/13` | Bot: M15 → M18…M21, M24 và ngược lại |
| Biển dẫn tới Bản đồ thế giới ("Bản đồ" mã = thứ tự map, "Trở Về" 14, "Sơn Vi" 1008) | `c2s/13 (map, mã)` | `s2c/13 ("M99", thứ tự map hiện tại, 0, 0xff)`, client mở Bản đồ thế giới | Bot: mọi biển "Bản đồ", M15 "Trở Về" và "Sơn Vi" |
| Mở Bản đồ thế giới (nút góc trên phải) | `c2s/11 ("M99", u8 0, i32 −1)` (12 byte) | `s2c/11` cờ 0, 1132 byte: 25 dòng, mỗi dòng có cờ khoá, rồi 25 cặp (dòng, cấp) | MT1 điện thoại |
| Chọn map trên Bản đồ thế giới, bấm **Vào thành** | `c2s/13 ("M99", dòng)`, dòng = thứ tự map (M1 0 … M25 24) | `s2c/13` của map đó, hoặc `s2c/1256` | Bot: 25 dòng |
| Chọn map **khoá** trên Bản đồ thế giới | **Không gửi gì.** Tên map đỏ, nút Vào thành mờ và bấm không có tác dụng | — | MT1 điện thoại: chọn Vân Sơn (Lv.10, cấp 2), bấm Vào thành: không có gói nào |
| Đổi khu | `c2s/1172` lúc mở hộp Khu vực; chọn khu: `c2s/1173 (u8 khu)` | `s2c/1172` (danh sách: `u8 100; …` dân số từng khu); `s2c/13 (map, i32 thứ tự, u8 0, u8 khu)`, rồi client gửi `c2s/11 (map, khu, thứ tự)` và `c2s/43` | MT1: khu 0 đầy 20/20 (chữ đỏ), khu 1 14/20 (vàng); chọn khu 2: `c2s/1173 02` → `s2c/13 "M1" 00000000 00 02` → `c2s/11 "M1" 02 00000000` |
| Nói chuyện với NPC | `c2s/13 (map, mã NPC)` | `s2c/34` (lời thoại nhiệm vụ) hay menu NPC | MT1: tự tìm đường tới Hương Lão Trần Bá → `c2s/13 ("M1", 102)` → `s2c/34`. Bấm **OK** trong hộp thoại nhiệm vụ không gửi gói nào |

Sau `s2c/13`, thứ tự gói của client là `c2s/11 (map, u8, i32)` → `s2c/11` → `c2s/43` → `s2c/43`, `s2c/1177` (boss),
`s2c/1263` (người chơi trong khu). Byte `u8` và `i32` của `c2s/11`: xem [c2s/11](events/06-map-mobs.md#c2s-11).

Bot chỉ gửi `c2s/13` thôi cũng được: server không kiểm khoảng cách tới cổng (cũng như [S1](events/08-server-map-zone.md#world-map)).

### Hộp chờ và nút Vào (video MT1)

- Từ lúc bấm Vào tới lúc có `s2c/1256`, hộp **"Vui lòng chờ..."** hiện đúng một khung hình (video 30 khung/giây). Trong khung đó nút Vào ẩn
  đi. Bị từ chối thì hộp tắt, nút Vào hiện lại, rồi toast lời từ chối hiện lên. Cả chuỗi khớp REA tĩnh ở
  [Chờ qua cổng](events/06-map-mobs.md#chờ-qua-cổng): `sqir.M` mở hộp `sqjk`; `s2c/1256` → `sqlf.q` → `z()` trả lệnh nút HUD.
- Trên ảnh 2400 × 1080, phần trắng của hộp rộng 619 và cao 234 điểm ảnh (x 844–1462, y 422–655). Chữ "Vui lòng chờ..." đen viền trắng, ở
  x 1030–1290 và y 594–632; chữ V cao 31 điểm ảnh tính cả viền. Các số này đo trên ảnh, chưa phải số của code (GD13 vẫn còn mở phần
  `getPrefHeight`).

### Vào map lúc đăng nhập (video MT1, BD2)

Đăng nhập lại ở M1 (server gửi x 295, y 5). Video 60 khung/giây, đếm từ lúc bấm Đăng nhập:
- Màn đen khoảng 0,28 s.
- HUD vẽ trên nền đen 9 khung (0,15 s).
- Bản đồ hiện, nhân vật ở mép trên rồi **rơi xuống**, camera đi theo, nhanh dần. Camera dừng sau khoảng 50 khung (0,83 s ≈ 21 tick
  40 ms), khi nhân vật chạm mái nhà.

Vậy nick không cánh vào map ở y = 5 thì có rơi thật. Số khung chỉ là ước lượng, vì camera theo chậm hơn nhân vật.

## Gói `s2c/1274`: đồ thị cổng và cấp của từng map

Client nhận gói này lúc đăng nhập, ngay sau `s2c/1259` (884 byte ở MT1). Đây là dữ liệu cho tự tìm đường qua cổng (NV15, `sqf` trong
[quest-pathfind](quest-pathfind.md)).

```text
u16 n = 54; n × {i32 thứ tự map đi; i32 mã cổng; i32 thứ tự map đến}
u16 m = 29; m × {i32 thứ tự map; i32 cấp yêu cầu}
```

- 54 cạnh, đúng 54 cổng mà bot đi qua được. Không có cạnh nào ra từ M22, M23: hai map này có cổng ra trong `s2c/11`, nhưng server trả
  "Không thể chuyển khu vực".
- Cấp theo thứ tự map:

  | M1 | M2 | M3 | M4 | M5 | M6 | M7 | M8 | M9 | M10 | M11 | M12 | M13 | M14 | M15 | M16 | M17 | M18–M24 | M25 | 25 | 26 | 27 | 28 |
  |---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
  | 0 | 10 | 130 | 20 | 40 | 110 | 100 | 50 | 120 | 30 | 70 | 80 | 60 | 90 | 30 | **10000** | **10000** | 30 | 20 | 0 | 20 | 20 | 30 |

- M16, M17 có cấp 10000, tức là không bao giờ vào được ("Khu vực này hiện tại chưa mở").
- Bốn thứ tự 25–28 không có trên Bản đồ thế giới (chỉ có 25 dòng). Thứ tự 28 là **M29 Đấu Trường** (DT1 04/12), vào qua Vệ Binh Lê Dũng ở
  Thanh Khê, không qua cổng ([20-dau-truong](events/20-dau-truong.md)); cấp 30 khớp luật báo danh. 25 là Doanh Trại `M26` ([21-doanh-trai](events/21-doanh-trai.md)); 26, 27 còn mở.
- Bản làm lại: `game-server/data/world.toml` có đúng 54 cổng này, cùng map đi, map đến và `min_level` (đã so ngày 03/12, không lệch cổng
  nào).

## Map nào khoá, khoá thế nào

Cột "Tiheo2 cấp 105" là kết quả MT1. Cột "Khoá" gom MT1 với các lần đo cũ: S1 (cấp 19), S2 (cấp 42), S3 (cấp 79), MP1/MP2 (manina3
cấp 98–100), MP3 (tiheo1 cấp 98), MP4 (cấp 120), HB1 (hoangbt cấp 146).

| Map | Tên | Cấp | Khoá | Lời từ chối | Vào từ (mã cổng) | Tiheo2 cấp 105 |
|---|---|---:|---|---|---|---|
| M1 | Làng Thanh Khê | 0 | — | — | M2, M3, M5 (1014) | vào |
| M2 | Trại Vân Sơn | 10 | cấp | "Bạn phải đạt cấp 10 mới vào được …" (theo mẫu; cấp 2 bị khoá trên Bản đồ thế giới) | M1, M5, M6, M25 (1015) | vào |
| M3 | Cổ Phong | 130 | cấp **và** nhiệm vụ: HB1 cấp 146 ở nhiệm vụ 59 (trưa 02/12) bị "Bạn cần hoàn thành nhiệm vụ trước khi tới đây"; tối cùng ngày, xong nhiệm vụ 59, sang nhiệm vụ 60 (bước 1 "Đến vùng đất Cổ Phong") thì vào được | "Bạn phải đạt cấp 130 mới vào được Cổ Phong" / lời nhiệm vụ | M1 (1010) | khoá (cấp) |
| M4 | Hồng Giang | 20 | nhiệm vụ: S1 (nhiệm vụ 9) bị từ chối, wangpt ở nhiệm vụ 14 bước "Trinh sát Thành Hồng Giang" thì vào được | "Bạn cần hoàn thành nhiệm vụ trước khi tới đây" | M6, M7, M10, M25 (1016) | vào |
| M5 | Lạc Cốc | 40 | cấp | "Bạn phải đạt cấp 40 mới vào được Lạc Cốc" | M1, M2, M6, M8 (1013) | vào |
| M6 | Tân Trạch | 110 | cấp **và** nhiệm vụ: wangot (wangpt) cấp 110 ở nhiệm vụ 49 bị lời nhiệm vụ ở cả bốn cổng 1017 (23/11, `captures/mp3-2026-11-23/`); tiheo1 nhiệm vụ 55, HB1 nhiệm vụ 59, MP4 cấp 120 vào được | "Bạn phải đạt cấp 110 mới vào được Tân Trạch" / lời nhiệm vụ | M2, M4, M5, M7 (1017) | khoá (cấp) |
| M7 | Nguyệt Đàm | 100 | cấp, rồi nhiệm vụ: MP2 manina3 vừa lên 100 vẫn bị lời nhiệm vụ | "Bạn phải đạt cấp 100 mới vào được Nguyệt Đàm" / lời nhiệm vụ | M4, M6, M11 (1018) | vào |
| M8 | Bạch Nham | 50 | nhiệm vụ: S3 (cấp 79, nhiệm vụ 25) bị lời nhiệm vụ; MP1 nhiệm vụ 35 vào được | lời nhiệm vụ | M5, M9, M10 (1011) | vào |
| M9 | Lam Lĩnh | 120 | cấp (HB1 cấp 146, nhiệm vụ 59 vào được). Chưa thấy lời nhiệm vụ: chưa nhân vật nào cấp ≥ 120 mà chưa tới nhiệm vụ 55 | "Bạn phải đạt cấp 120 mới vào được Lam Lĩnh" | M8, M13 (1019) | khoá (cấp) |
| M10 | Cửu Phong | 30 | cấp | — | M4, M8, M11, M12, M13 (1020) | vào |
| M11 | Tiên Cốc | 70 | nhiệm vụ: S2, S3 (nhiệm vụ 23, 25) bị từ chối; MP1 (nhiệm vụ 35 "Phá Cổng Thành Đông") vào được | lời nhiệm vụ | M7, M10 (1021) | vào |
| M12 | Tam Khê | 80 | cấp, rồi nhiệm vụ: MP1 (cấp 98, nhiệm vụ 35), MP2 (cấp 100) bị lời nhiệm vụ; MP3 tiheo1 cấp 98 (nhiệm vụ 42) vào được | "Cần cấp 80" (S2) / lời nhiệm vụ | M10, M13 (1022) | vào |
| M13 | Phong Nguyên | 60 | nhiệm vụ: S2, S3 (nhiệm vụ 23, 25) bị từ chối; MP1 nhiệm vụ 35 vào được | lời nhiệm vụ | M9, M10, M12, M14 (1012) | vào |
| M14 | Huyền Hồ | 90 | nhiệm vụ: MP1 (nhiệm vụ 35), MP2 bị từ chối; MP3 (nhiệm vụ 42) vào được | lời nhiệm vụ | M13 (1023) | vào |
| M15 | Cổng Luyện Ngục | 30 | cấp | — | M18–M21, M24 (cổng ra 17–20, 23) và Bản đồ thế giới dòng 14 | vào |
| M16 | Thiên Môn | 0 (10000 trong `s2c/1274`) | **chưa mở** | "Khu vực này hiện tại chưa mở" | không có cổng | khoá |
| M17 | Mẫu Sơn | 0 (10000) | **chưa mở** | như trên | không có cổng | khoá |
| M18–M21 | Luyện Ngục 1–4 | 30 | vào được, nhưng **đánh quái** cần Nhẫn Luyện Ngục N trở lên còn độ bền. Không có nhẫn thì trận mở rồi thua ngay ở nước 0, không mất EXP ([HB1](events/06-map-mobs.md#bản-đồ-đã-quét-s1-s2)) | (khi đánh) "Cần đeo Nhẫn Luyện Ngục N trở lên còn độ bền để đánh quái ở đây" | M15 (1000–1003) | vào |
| M22, M23 | Luyện Ngục 5, 6 | 30 | chỉ vào được qua Bản đồ thế giới (dòng 21, 22). **Cổng ra 21, 22 bị chặn**: muốn về phải dùng Bản đồ thế giới. Lúc 18:30 không có quái | (cổng ra) "Không thể chuyển khu vực" | không có cạnh trong `s2c/1274` | vào, 0 quái |
| M24 | Hang Bạch Hổ | 30 | vào được mọi lúc (MT1 vào lúc 18:30 qua dòng 23 và qua cổng 1006 ở M15). Boss chỉ có 21:00 ([17-bach-ho](events/17-bach-ho.md)) | — | M15 (1006) | vào, 0 quái |
| M25 | Rìa Hồng Giang | 20 | cấp (S1 cấp 19 vẫn vào được: chưa rõ cấp thật được trừ 1 hay không) | — | M2, M4 (1024) | vào |

**Cờ khoá trên Bản đồ thế giới** (`s2c/11 "M99"`, byte `khoá`) do server tính theo từng nhân vật. Cờ bật khi thiếu cấp, khi thiếu
nhiệm vụ, hoặc khi map chưa mở. Client dựa vào cờ này để tự chặn, không gửi gói (xem bảng trên). Đi bằng cổng thì không có cờ:
client luôn gửi `c2s/13`, server mới từ chối.

Mọi gói "M99" đã bắt (soát lại ngày 03/12 bằng script đọc `captures/**/*.jsonl`, lấy cấp từ `s2c/9`, nhiệm vụ từ `s2c/39`):

| Lần đo | Cấp | Nhiệm vụ chính | Map khoá trong gói | Theo luật cấp + nhiệm vụ ở dưới |
|---|---:|---:|---|---|
| B6 symap (01/11) | 79 | 25 | M3, M6, M7, M8, M9, M11–M14, M16, M17 | khớp |
| MP1 manina3 (22/11) | 98 | 35 | M3, M6, M7, M9, M12, M14, M16, M17 | khớp |
| MP3 tiheo1, v111 (22/11) | 98, 99 | 42 | M3, M6, M7, M9, M16, M17 | khớp |
| wangot (23/11) | 110 | 49 | M3, M6, M9, M16, M17 | khớp (M6 vì nhiệm vụ) |
| MT1 Tiheo2 (03/12) | 105 | 49 | M3, M6, M9, M16, M17 | khớp |
| HB1 hoangbt (02/12, 7 phiên) | 146 | 59 | M3, M16, M17 | khớp (M3 vì nhiệm vụ) |
| MT1 phamnguyen (điện thoại) | 2 | 2 | mọi map trừ M1 | khớp |

**Nhiệm vụ nào mở map nào.** Các bước "Đến …"/"Trinh sát …" của nhiệm vụ chính ([10-quests](events/10-quests.md), dữ liệu
`data/quests.json`) chỉ tới 12 map. So với mọi lần vào được và bị từ chối trong `captures/` (cổng và Bản đồ thế giới, kể cả các
phiên B6, MP1, MP3, wangot, MT1, HB1, tq) và bảng gói "M99" ở trên:

| Map | Nhiệm vụ có bước "Đến" đầu tiên | Bị từ chối vì nhiệm vụ ở | Vào được ở | Bản làm lại (`quest` của `[world_map]`) |
|---|---:|---|---|---|
| M4 | 14 | 9 (S1) | 14 (wangpt), 22, 25… | 14 |
| M10 | 19 | — | 25, 35… | không khoá (chưa thấy lời nhiệm vụ) |
| M5 | 23 | — | 23 (S2), 25… | không khoá (chưa thấy lời nhiệm vụ) |
| M8 | 26 | 25 (B6) | 35… | 26 |
| M13 | 29 | 23 (S2), 25 (B6) | 35… | 29 |
| M11 | 33 | 23, 25 | 35 (MP1)… | 33 |
| M12 | 38 | 35 (MP1) | 42 (MP3)… | 38 |
| M14 | 42 | 35 (MP1) | 42 (MP3)… | 42 |
| M7 | 46 | MP2 (cấp 100, nhiệm vụ chưa ghi, cùng ngày với MP1 ở nhiệm vụ 35) | 49, 55 | 46 |
| M6 | 51 | 49 (wangot cấp 110) | 55 (tq), 59 | 51 |
| M9 | 55 | — | 59 | không khoá (chưa thấy lời nhiệm vụ) |
| M3 | 60 | 59 (HB1) | 60 (HB1, cùng nhân vật) | 60 |

Luật "map mở ở nhiệm vụ có bước Đến đầu tiên tới nó (đang làm hay đã xong)" **khớp mọi lần đo**, nhưng **chưa chứng minh**: chỉ M3
có mốc chốt từng nhiệm vụ (59 bị từ chối, 60 vào được, cùng một nhân vật); các map khác chỉ biết khoảng (ví dụ M4 trong 10…14, M6
trong 50…51). Luật cũng không chặn cốt truyện: mọi NPC, quái, map mà bước của mỗi nhiệm vụ cần đều có ít nhất một map mở lúc nhận
nhiệm vụ đó (test `quest_locks_never_block_the_main_story`). M5, M9, M10 theo luật thì cũng khoá (nhiệm vụ 23, 55, 19), nhưng chưa
lần nào thấy lời nhiệm vụ ở đó (cấp chặn trước, hoặc nhân vật đã qua mốc), nên bản làm lại để trống, có số đo thì thêm `quest`.

## Hộp cổng và hộp NPC (BD1, Frida MT1)

Frida đọc `com.mh.sqjp` (1.1.2: `sqjn`) và `com.mh.sqfv` (1.1.2: `sqfu`) của M1 trên game 1.2.0, cùng phiên với `s2c/11` mà logger bắt
(gói này giống hệt từng byte gói bot nhận). Tỉ lệ `com.mh.sqjr.b()` = 48 (1.1.2: `sqjp.b()`, cỡ ô của client).

| Bản ghi | `s2c/11` (x, y, w, h) | `sqjp` (d, e, f, g) |
|---|---|---|
| Cổ Phong (1010) | 34, 336, 32, 32 | 27, 480, 48, 48 |
| Lạc Cốc (1013) | 4960, 336, 32, 32 | 7416, 480, 48, 48 |
| Vân Sơn (1015) | 4960, 656, 32, 32 | 7416, 960, 48, 48 |
| Bản đồ (0) | 0, 656, **64**, 32 | **−48**, 960, **96**, 48 |
| Vệ Binh Lê Dũng (111) | 1167, 672, 32, 32 | 1727, 984, 48, 48 |
| Hương Lão Trần Bá (102) | 336, 576, 32, 32 | 480, 840, 48, 48 |
| (5 NPC còn lại của M1) | | đều khớp |

Công thức cho **mọi** bản ghi, kể cả bản ghi rộng 64:

```text
d = ceil(1,5·x) − f/2        e = ceil(1,5·y) − g/2        f = 1,5·w        g = 1,5·h
```

Ghi chép cũ "bản ghi Bản đồ không khớp công thức" ([map-entities](map-entities.md)) là do lúc đó lấy f = 48: với f = 96 thì khớp.

Biển `sqfv`: Cổ Phong, Bản đồ ở A = 0, Lạc Cốc, Vân Sơn ở A = 7392 (= 154 cột × 48), C × D = 96 × 48, hướng d 0 ở mép trái và 1 ở mép
phải, B = e của bản ghi.

Bản làm lại: server gửi chỗ chân `(x + 16, y + 32)` (`cell_feet`), và `PortalPlacement.Record` tính lại góc từ chân. Với bản ghi 32 × 32
thì đúng với Frida (test `Fix789Tests`: Cổ Phong (27, 480), Vệ Binh (1727, 984)). Với bản ghi rộng 64, bản cũ trừ w/2 thay cho 16 nên
lệch 24. Sửa ngày 03/12: lấy ô chân trừ nửa ô (16) và trừ một ô (32), không trừ theo w, h. Test mới: biển "Bản đồ" ra (−48, 960, 96, 48).
Gói Map của bản làm lại chưa mang w, h, nên mọi chỗ vẫn là 32 × 32.

## Bản làm lại so với game gốc

Làm ngày 03/12 (server `crates/core/src/travel/`, `[world_map]` của `game-server/data/world.toml`, luật ở
[movement.md](../../game-server/docs/rules/movement.md#khoá-bản-đồ); client `RemoteWorld`, `RemoteWorldSource.EnterRegion`,
`WorldScreen.Gate.cs`).

| Phần | Game gốc (MT1) | Bản làm lại |
|---|---|---|
| Đồ thị cổng, cấp mỗi cổng | 54 cổng, cấp như bảng trên | Khớp đủ 54 cổng (`world.toml`); server bắt `min_level` của cổng bằng cấp của dòng Bản đồ thế giới |
| Khoá theo cấp | `s2c/1256` "Bạn phải đạt cấp N mới vào được X" | Cùng lời, đúng từng byte (trước 03/12 là "Cần đạt cấp N để đi qua <tên cổng>") |
| Khoá theo nhiệm vụ | M3, M4, M6, M7, M8, M11–M14: "Bạn cần hoàn thành nhiệm vụ trước khi tới đây" | Có, cùng lời, kiểm sau cấp; mốc theo bảng trên (khớp mọi lần đo, chưa chứng minh) |
| M16, M17 chưa mở (game gốc) | "Khu vực này hiện tại chưa mở" | Bản làm lại mở cả hai (05/12, người dùng chọn), art và lưới vẽ mới ([map-art](../remake/map-art.md)), vào bằng Bản đồ thế giới, biển "Bản đồ" ở mép trái; quái vẽ mới, NPC và chuỗi nhiệm vụ 63–80 của project (05/12, [quests](../../game-server/docs/rules/quests.md#chuỗi-thiên-môn--mẫu-sơn-6380)), cổng thật M3 ↔ M16 ↔ M17 (biển 102503 ở mép phải M3; vòng xoáy 101016, 102616 ở M16, 102517 ở M17), khoá như mọi cổng theo dòng Bản đồ thế giới của bản đồ đến. **M16 Thiên Môn** cấp 150, nhiệm vụ 67 (biển Bản đồ 1616), **M17 Mẫu Sơn** cấp 170, nhiệm vụ 74 (biển Bản đồ 1717). Không còn dòng `closed` nào |
| Cổng ra M22, M23 bị chặn | "Không thể chuyển khu vực" | Chặn như gốc tới 12/12; từ 12/12 (chủ game chọn, khi có quái Luyện Ngục 5, 6) cổng 2122, 2223 về M15, và hai tượng trống ở sàn dưới M15 thành cổng 100415, 100515 vào M22, M23 ([luyen-nguc](../../game-server/docs/rules/luyen-nguc.md#tầng-5-6)) |
| Bản đồ thế giới: cờ khoá | Server tính theo cấp, nhiệm vụ, chưa mở | Gói WorldMap (S2C 28) theo cùng luật; khớp 13 gói "M99" đã bắt (test Rust) |
| Bản đồ thế giới: chọn map khoá | Client tự chặn, không gửi | Giống (`WorldMapRules.EnterEnabled`) |
| Bản đồ thế giới: Vào thành | `c2s/13 ("M99", dòng)`, nhảy tới mọi map không khoá, tới `s2c/11` (100, 32) ở mọi map | EnterRegion (C2S 27); server kiểm như cổng, đưa tới chân (108, 64) (= (100, 32) góc khung) rồi thả xuống mặt đứng; hộp "Vui lòng chờ..." như qua cổng tới khi có Map hay Notice |
| Mở Bản đồ thế giới | Mở bảng rồi `c2s/11 "M99"`, vẽ khoá khi `s2c/11` về | Mở bảng rồi WorldMap (C2S 26), vẽ lại khi gói về |
| Biển "Bản đồ", "Trở Về", "Sơn Vi" | `s2c/13 ("M99", …)`, client mở Bản đồ thế giới | 13 cổng `kind = "world_map"`: UsePortal trả WorldMap mở = 1, client tắt hộp chờ và mở bảng, không đổi chỗ |
| Gói `s2c/1274` | Đồ thị và cấp lúc đăng nhập | Không cần: bản làm lại có giao thức riêng, tự tìm đường đọc `world.toml` |
| Hộp chờ "Vui lòng chờ..." | Hiện từ lúc gửi tới lúc có trả lời, nút Vào ẩn | Có (`GateWait`, [Chờ qua cổng](events/06-map-mobs.md#chờ-qua-cổng)); Vào thành dùng một `GateWait` riêng |
| Vòng xoáy (loại 1) | Năm cổng ở M15 và cổng ra M18–M24 là bản ghi loại 1: vẽ vòng xoáy 9206 đúng ô cổng, tên vàng; chỉ vào bằng nút Vào | Từ 04/12 (giao thức 4): 12 cổng `look = "vortex"` trong `world.toml`, gói Map mang `u8` hình mỗi cổng, client dựng `VortexView` (trước đó vẽ thành biển dồn ra mép bản đồ và không vào được). Phím mũi tên xét loại theo hình đang vẽ (`GateSpot.Type`), nên cổng gói ghi 0 mà nằm trong `vortices` của MapEntities.json cũng không vào bằng phím |
| Nút Vào | Đứng ở cổng (biển hay vòng xoáy) thì nút lệnh HUD là "Vào" (lệnh 101), ẩn khi hộp chờ mở | Từ 04/12: `WorldScreen.ShowGateCommand` (`HudActionButton`); hộp kết quả trận giữ nút "Đóng" thì nhường. Bấm Vào gửi lại cả khi đã bị từ chối mà chưa bước ra (lệnh 101 không xét `q`, [Chờ qua cổng](events/06-map-mobs.md#chờ-qua-cổng)) |
| Chỗ đến khi qua vòng xoáy | M15 → M18–M21 góc (144, 192), → M24 (144, 320); về M15 góc (262, 160), (460, 160), (640, 160), (802, 288), (172, 416) theo cổng ra M18, M19, M20, M21, M24 (pl1) | Từ 04/12 `to_x`, `to_y` = góc + (8, 32) [Suy luận theo (100, 32) → (108, 64)] |

**So ảnh (03/12):** mock `hud-worldmap-net` (cờ khoá của phamnguyen cấp 2: chỉ M1 mở, cấp và khoá đi qua `ApplyWorldMap` như gói
WorldMap thật) so với ảnh máy `captures/mt1-2026-12-03/w1.png` cùng nhân vật: 10 ổ khoá và Thanh Khê không khoá trùng từng điểm ảnh
(ô 60 × 60 quanh mỗi khoá, 0 điểm lệch quá 40), chữ cấp đỏ ở mọi vùng khoá như máy. Chữ tên vùng, chữ cấp và chữ nút "Vào thành"
của mock thấp hơn máy 2–4 điểm ảnh (có từ trước, không thuộc phần khoá). Mock `hud-worldmap-net-hb1` (cấp 146, nhiệm vụ 59: M3,
M16, M17 khoá) không có ảnh máy để so.

## Còn mở

- Mốc nhiệm vụ của từng map: mới khớp, chưa chứng minh (xem [bảng](#map-nào-khoá-khoá-thế-nào)). Cần nhân vật đứng đúng ở
  nhiệm vụ trước mốc (ví dụ nhiệm vụ 13 cho M4, 50 cho M6) thử cổng. M5, M9, M10 có khoá theo nhiệm vụ hay không: cần nhân vật đủ cấp
  mà chưa tới nhiệm vụ 23, 55, 19.
- MP2 (manina3 cấp 100) bị lời nhiệm vụ ở Nguyệt Đàm: log không có `s2c/39` nên không biết nhiệm vụ.
- Tên trong lời cấp của M2, M15, M18–M24 (game gốc dùng tên map hay tên trên Bản đồ thế giới): mới thấy lời cấp của M3, M5, M6,
  M7, M9, đều trùng tên map. Bản làm lại dùng tên map của `world.toml` ("Trại Vân Sơn", "Cổng Luyện Ngục"…).
- Vào bằng Bản đồ thế giới: game gốc đặt nhân vật ở (100, 32) rồi client cho rơi; bản làm lại thả xuống mặt đứng ngay ở server
  (chỗ đứng cuối như nhau, không có cảnh rơi).
- Biển "Bản đồ" rộng 64 trong `s2c/11` (hộp chạm 96 × 48); gói Map của bản làm lại chưa mang rộng, cao nên client coi là 32 × 32
  (hộp chạm 48 × 48, lệch tâm 24 ở các biển có x = 32).
- Thứ tự map 25–28 trong `s2c/1274` (cấp 0, 20, 20, 30).
- Cờ khoá Bản đồ thế giới của M25 ở cấp 19 (S1: cấp 19 vào được M25 qua cổng 1024 dù cấp 20; bản làm lại đòi cấp 20).
- Biển "Bản đồ" trên điện thoại: client tự mở Bản đồ thế giới hay cần bấm Vào. MT1 chưa đi tới biển này; bot thấy `s2c/13 ("M99", …)`.
  Bản làm lại gửi khi chạm biển như mọi cổng loại 0.
- Vùng được chọn lúc mở Bản đồ thế giới khi đứng ngoài 17 vùng (M18–M25): bản làm lại không vẽ dấu nhân vật, chọn Thanh Khê
  ([hud-windows](hud-windows.md#còn-mở-bản-đồ-thế-giới)).
- Chế độ Offline (nguồn giả `MockMapEvents`) chưa đổi: biển "Bản đồ" của `OfflineMap.bytes` vẫn đưa về M1.
- Cao chữ "Vui lòng chờ..." theo code (GD13).
- Chữ trên Bản đồ thế giới của mock thấp hơn ảnh máy 2–4 điểm ảnh (tên vùng, cấp, nút Vào thành; xem So ảnh ở trên).
