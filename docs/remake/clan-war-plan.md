# Tranh Bá Sứ Quân: kế hoạch (22/12/2026)

Trạng thái: **đang làm** (chủ game duyệt 22/12: giờ chủ game tự đặt ở admin; Đại Thú Vương vẽ con mới). Bản gốc là thông báo chủ game gửi 22/12. Những chỗ ghi **[đề xuất]** là
bản này tự đặt vì thông báo không nói; chủ game sửa được trước khi làm. Mọi con số sẽ sửa được ở trang quản trị, không
phải sửa code.

## 1. Tóm tắt

Mỗi Chủ nhật, các sứ quân vào một bản đồ riêng chia 10 khu. Nửa giờ đầu cả khu cùng đánh boss **Đại Thú Vương** để cộng
sát thương cho sứ quân mình. Nửa giờ sau boss biến mất, khu thành **PK Tàn Sát**: bấm vào người khác sứ quân là đánh
luôn, không cần đối phương đồng ý. Hết giờ có hai bảng xếp hạng sứ quân (sát thương boss, điểm PK); thành viên đủ điều
kiện nhận quà theo hạng của sứ quân trên từng bảng.

```
19:55 mở cửa (vào trước, đứng chờ)                                  [đề xuất]
20:00 ── Giai đoạn 1: Săn Boss ── mỗi khu 1 Đại Thú Vương, máu chung, cộng sát thương theo sứ quân
20:30 ── Giai đoạn 2: Tàn Sát ─── boss biến mất, bấm người khác sứ quân là vào trận, cộng điểm PK
21:00 ── Chốt ─────────────────── 2 bảng xếp hạng, gửi quà qua thư, mọi người về Làng Thanh Khê
```

## 2. Những chỗ cần chủ game chốt

| # | Câu hỏi | Bản này chọn [đề xuất] | Vì sao |
|---|---|---|---|
| 1 | **Trùng giờ Công thành.** Công thành đang chạy Chủ nhật 19:00–21:00, Tranh Bá 20:00–21:00 cùng ngày | **Chủ game chốt:** giờ của cả hai sửa ở admin, chủ game tự đổi. Admin hiện cảnh báo khi hai khung giờ chồng nhau (không chặn lưu). Người đang ở khu Công thành không vào được Tranh Bá | Một người không thể ở hai nơi |
| 2 | "Có cống hiến trong bang" là gì | Quân công **tuần đó** ≥ 1 (admin đổi được mức) | Quân công có sẵn, tính từ góp, Tiễu phỉ, trận thắng…; tham gia buổi (đánh boss hay một trận Tàn Sát) cũng được +1 quân công mỗi tuần (`join_merit`) |
| 3 | "Gia nhập trên 3 ngày" tính tới lúc nào | Tới **21:00** lúc chốt | Giống luật quyền lợi 12 châu (`stay_days` = 3) |
| 4 | Người không tham gia có được quà không | **Có**, như thông báo ghi "toàn thể thành viên", miễn đủ 2 điều kiện trên | Nếu muốn chỉ người có vào chiến trường mới được: thêm một công tắc |
| 5 | Thua trận Tàn Sát thì sao | Về chỗ xuất phát của khu, **miễn PK 15 giây**, máu đầy, không mất EXP | Không bị đánh hội đồng liên tục ngay chỗ thua |
| 6 | Boss chết trước 20:30 thì sao | Ra con mới đầy máu sau **60 giây**, sát thương vẫn cộng tiếp | Thông báo nói "tích lũy sát thương theo thời gian" |
| 7 | Chống nick phụ cho điểm | Cùng một đối thủ chỉ tính điểm **3 trận thắng** đầu; hai người **cùng máy** không tính điểm | Hai sứ quân thông đồng thả nick cho nhau "ăn" điểm và Liên Trảm |
| 8 | Bản đồ chiến trường | Bản đồ mới **M32 "Chiến Trường Tranh Bá"** dùng lại hình và khung của Đấu Trường (M29), không vẽ map mới | Nhanh. Muốn map riêng thì vẽ sau theo skill map-art |
| 9 | Hình Đại Thú Vương | **Chủ game chốt: vẽ con mới** theo skill mob-art, tông vàng kim, chủ game chọn bản vẽ trước khi đưa vào game | Thông báo gọi "Boss Hoàng Kim" |
| 10 | Quà từng hạng | Chủ game điền ở admin (mục 7). Mặc định trống: hạng không có quà thì không gửi thư | |

## 3. Vào, ra, chia khu

| Việc | Luật |
|---|---|
| Vào | Vệ Binh Lê Dũng (NPC 111, Làng Thanh Khê) thêm dòng **"Vào Tranh Bá"** cạnh "Vào Đấu Trường". Cần: đang ở một sứ quân không đang giải tán, cấp ≥ **30** [đề xuất, như Đấu Trường], trong giờ mở cửa (19:55–20:55 [đề xuất]; sau 20:55 không vào mới) |
| Câu từ chối | "Chưa tới giờ Tranh Bá Sứ Quân", "Cần gia nhập sứ quân để tham gia", "Cần đạt cấp 30", "Chiến trường đã hết chỗ", "Sứ quân của bạn đã đủ người ở mọi khu" |
| Chia khu | 10 khu, tối đa **30 người** mỗi khu, mỗi sứ quân tối đa **10 người** mỗi khu. Lần vào đầu: bốc ngẫu nhiên một khu còn chỗ và sứ quân mình chưa đủ 10. Vào lại trong cùng buổi: về **khu cũ** nếu còn chỗ (giữ chỗ 2 phút sau khi rời [đề xuất]), không thì bốc lại |
| Trong chiến trường | Không đổi khu được, không có trong danh sách khu (như khu Công thành). Không có quái nhỏ. Boss bản đồ khác, boss thế giới không ra |
| Ra | NPC Người Dẫn Đường ở chiến trường, dòng "Rời Tranh Bá" → về M1 cạnh Vệ Binh. Mất kết nối, đăng nhập lại: về M1, muốn vào lại thì gặp Vệ Binh |
| Điểm khi ra vào | Điểm, sát thương, chuỗi Liên Trảm **giữ nguyên** khi ra rồi vào lại trong buổi |
| 21:00 | Mọi người còn trong chiến trường về M1, Notice "Tranh Bá Sứ Quân đã kết thúc" |
| Chỗ xuất phát | 4–6 chỗ trên bản đồ, vào hay thua thì bốc một chỗ, để không đứng chờ sẵn một điểm |

## 4. Giai đoạn 1: Săn Boss (20:00–20:30)

| Việc | Luật |
|---|---|
| Boss | Mỗi khu một **Đại Thú Vương**, máu chung cả khu (cách "boss bản đồ" đang chạy, [boss.md](../../game-server/docs/rules/boss.md#boss-bản-đồ)), tên vàng |
| Đánh | Ai trong khu cũng đánh được cùng lúc, mỗi người một trận riêng với boss; mỗi nước trừ vào máu chung. Thua không mất EXP. Không rơi đồ, không Xu, không EXP [đề xuất: quà nằm ở bảng xếp hạng] |
| Sức đánh | Tấn công, phòng thủ của boss theo bậc cấp người đánh, như Bạch Hổ (4 bậc), để người cấp thấp vẫn góp được |
| Sát thương | Mỗi điểm sát thương cộng vào **sứ quân của người đánh**. Bảng boss xếp theo tổng sát thương của sứ quân ở cả 10 khu |
| Boss chết | Ra con mới đầy máu sau 60 giây ở cùng khu [đề xuất]. Người kết liễu không có gì thêm [đề xuất] |
| 20:30 | Boss biến mất. Trận đang đánh dừng ở lượt kế tiếp, sát thương đã gây vẫn tính. Thông báo kênh "Đại Thú Vương đã rời đi, chiến trường chuyển sang Tàn Sát" |
| PK | Trong giai đoạn 1 chưa PK được: "Chưa tới giờ Tàn Sát" |

## 5. Giai đoạn 2: Tàn Sát (20:30–21:00)

| Việc | Luật |
|---|---|
| Khiêu chiến | Bấm một người khác sứ quân → nút **Khiêu chiến** → vào trận **ngay**, không hộp mời, không chờ đồng ý |
| Ai đi trước | **Người bấm khiêu chiến đi trước**, luôn luôn (thêm cách "challenger" vào bảng Ai đi trước, chỉ dùng ở Tranh Bá) |
| Không đánh được | Cùng sứ quân: "Không thể khiêu chiến người cùng sứ quân". Người kia đang trong trận: "X đang trong trận đấu". Người kia đang miễn PK: "X đang được bảo vệ, còn N giây". Mình đang miễn PK mà đi đánh người khác: mất miễn PK ngay |
| Trận | Như khiêu chiến ở Đấu Trường: hai bên vào trận máu đầy, dùng kỹ năng, không dùng bình, lượt 30 giây, không hao độ bền, không mất EXP. Không cho người khác xem [đề xuất] |
| Thoát giữa trận | Đầu hàng hay rời game = **thua**; bên kia thắng, có điểm |
| Thua | Về chỗ xuất phát, máu đầy, miễn PK 15 giây, chuỗi thắng về 0 |
| Thắng | Đứng tại chỗ, không miễn PK |
| 21:00 | Trận đã mở trước 21:00 đánh tiếp tới xong và vẫn tính điểm. Không mở trận mới sau 21:00 |

## 6. Điểm PK và Liên Trảm

Chuỗi thắng tính theo từng người, chỉ trong buổi đó; thua thì về 0. Điểm của người cộng vào sứ quân.

| Trận thắng thứ (liên tiếp) | Điểm thắng | Liên Trảm | Tổng |
|---:|---:|---:|---:|
| 1–4 | 10 | 0 | 10 |
| 5–6 | 10 | 2 | 12 |
| 7 | 10 | 4 | 14 |
| 8 | 10 | 6 | 16 |
| 9 | 10 | 8 | 18 |
| 10 trở lên | 10 | 10 | 20 |

**Chấm Dứt Liên Trảm:** hạ người đang có chuỗi **từ 5 trở lên** thì cộng thêm **+5**.

Ví dụ: A đang thắng liên tiếp 6 trận, hạ B đang có chuỗi 7. Đây là trận thắng thứ 7 của A: 10 + 4 + 5 = **19 điểm**. B về 0.

Không tính điểm (trận vẫn đánh, chuỗi không đổi) [đề xuất]:
- thắng cùng một đối thủ từ lần thứ 4 trở đi trong buổi;
- hai người đăng nhập cùng một máy (mã máy đã có từ tính năng Cùng máy).

Sau mỗi trận, người thắng nhận Notice "+N điểm Tranh Bá (chuỗi K)". Chuỗi 5, 10, 15… báo lên kênh chiến trường:
"X đang Liên Trảm K trận!".

## 7. Xếp hạng và quà

| Việc | Luật |
|---|---|
| Hai bảng | **Sát Thương Boss** (tổng sát thương của sứ quân) và **Chiến PK** (tổng điểm PK của sứ quân). Bằng nhau thì sứ quân đạt số đó trước xếp trên |
| Có hạng | Sứ quân có ít nhất 1 sát thương (bảng boss) hay 1 điểm (bảng PK) |
| Xem | Trong lúc diễn ra: nút "Xếp hạng" ở khung Tranh Bá (mục 9). Sau đó: tab **Tranh Bá** trong BXH, giữ kết quả tuần gần nhất |
| Báo | 21:00 kênh hệ thống: top 3 của mỗi bảng |
| Gửi quà | Thư "Thưởng Tranh Bá Sứ Quân" cho **mọi thành viên** của sứ quân có hạng, nếu: vào sứ quân trước 21:00 ít nhất 3 ngày, và quân công tuần đó ≥ 1. Hai bảng là hai thư riêng. Quà khoá giao dịch (admin đặt món không khoá được). Gửi lại sau lỗi không thành hai thư |
| Không đủ điều kiện | Không có thư. Không báo riêng [đề xuất] |

Quà từng hạng (chủ game điền; mỗi bảng một bảng riêng, admin sửa được):

| Hạng | Bảng Sát Thương Boss | Bảng Chiến PK |
|---|---|---|
| 1 | | |
| 2 | | |
| 3 | | |
| 4–5 | | |
| 6–10 | | |

## 8. Thông báo kênh hệ thống

| Giờ | Câu |
|---|---|
| 19:55 | "Tranh Bá Sứ Quân mở cửa, gặp Vệ Binh Lê Dũng ở Làng Thanh Khê để vào" |
| 20:00 | "Đại Thú Vương đã xuất hiện ở chiến trường Tranh Bá" |
| 20:30 | "Đại Thú Vương đã rời đi, chiến trường chuyển sang Tàn Sát" |
| 20:55 | "Tranh Bá Sứ Quân còn 5 phút" |
| 21:00 | Kết quả top 3 hai bảng |

## 9. Phía game (Unity)

| Việc | Ghi chú |
|---|---|
| Bản đồ M32 | Dùng hình và khung của M29, thêm NPC Người Dẫn Đường, chỗ đứng của boss |
| Khung Tranh Bá | Góc trên: giai đoạn, đồng hồ đếm ngược, điểm sứ quân mình, điểm và chuỗi của mình, nút Xếp hạng |
| Nút Khiêu chiến | Sáng ở M32 trong giai đoạn 2; bấm là vào trận luôn |
| Người bị đánh | Bị kéo vào trận khi đang đi trên map: hiện trận ngay, không hộp hỏi |
| Tự động | Đang bật Tự động mà bị kéo vào trận thì máy đánh trận đó, kể cả khi trận tới ngay sau trận trước (đang nhặt, sửa đồ). Tạm dừng hay tắt thì tự đánh tay |
| Hộp khu | Ở M32 ghi "Tranh Bá · Khu N" (N là số khu của gói ClanWarState, cùng số với hộp khu thường); không đổi khu được |
| Đồng hồ | Đếm ngược và đổi giai đoạn theo giờ server của gói ClanWarClock (đi ngay trước ClanWarState), không theo giờ máy |
| Tên trên đầu | Người khác sứ quân tên đỏ, cùng sứ quân tên xanh [đề xuất], để biết ai đánh được |
| Cửa sổ xếp hạng | Hai tab Boss / PK, hàng của sứ quân mình tô sáng |
| Tab Tranh Bá trong BXH | Kết quả tuần gần nhất |
| Boss | Đại Thú Vương tên vàng, thanh máu chung |
| Chữ | Mọi chữ qua i18n (`clan_war.*`) |

Mock và chụp lại màn khung, cửa sổ xếp hạng, nút Khiêu chiến bằng skill mock-ui trước khi đưa chủ game xem.

## 10. Phía server

| Việc | Ghi chú |
|---|---|
| Luật thuần | `game_core::clan::war` (mới): lịch, giai đoạn, chia khu, điểm, Liên Trảm, chống nick phụ, xếp hạng, ai được quà. Có test đầy đủ |
| Đồng hồ | `tasks/clan_war.rs`: mở cửa, ra boss, đổi giai đoạn, nhắc 5 phút, chốt, đưa người về M1, gửi thư |
| Khu | Khu riêng của M32 như khu Công thành (không có trong danh sách khu, không đổi khu) |
| Boss | Dùng lại boss bản đồ máu chung, thêm "chỉ ra trong giai đoạn 1" và cộng sát thương theo sứ quân |
| Tàn Sát | Ở M32 trong giai đoạn 2, gói Khiêu chiến (`c2s/16`) mở trận luôn thay cho gửi lời mời; thêm cách đi trước "challenger" |
| Lưu | Bảng mới (migration): điểm và sát thương từng người, từng sứ quân theo tuần; ghi sau mỗi trận. Server khởi động lại giữa buổi không mất điểm. Chuỗi thắng lưu cùng |
| Gói mới | Trạng thái Tranh Bá (giai đoạn, giờ hết, điểm mình, chuỗi, điểm sứ quân), Bảng xếp hạng. Tăng số giao thức |
| Chữ | `crates/i18n/locales/clan_war/vi.toml` |
| Luật | `game-server/docs/rules/clan.md` thêm mục Tranh Bá Sứ Quân |

## 11. Trang quản trị

| Màn | Nội dung |
|---|---|
| Sứ quân › Tranh Bá (khoá `clan_war`) | Bật/tắt; ngày, giờ mở cửa, giờ bắt đầu, giờ đổi giai đoạn, giờ hết; số khu, người mỗi khu, người mỗi sứ quân mỗi khu; cấp vào; máu boss, thời gian ra lại; điểm thắng, bảng Liên Trảm, điểm Chấm Dứt; giây miễn PK; số trận tính điểm với cùng đối thủ; điều kiện nhận quà (ngày, quân công); quà từng hạng hai bảng |
| Đang diễn ra | Từng khu: số người, sứ quân nào, máu boss; bảng điểm trực tiếp |
| Lịch sử | Kết quả các tuần, danh sách thư quà đã gửi |
| Lịch sử người chơi | Dòng "Tranh Bá" cho mỗi trận PK, mỗi lần nhận quà |

## 12. Thứ tự làm và kiểm

1. **Luật thuần + test** (server core): điểm, Liên Trảm, chống nick phụ, chia khu, ai được quà.
2. **Server:** đồng hồ, khu M32, boss giai đoạn 1, Tàn Sát, lưu, gói mới, chữ.
3. **Admin:** màn cấu hình, màn đang diễn ra.
4. **Game:** bản đồ M32, khung, nút, cửa sổ xếp hạng, tab BXH, boss. Mock và chụp lại.
5. **Chạy thử trên dev:** đặt giờ gần, mở 2–4 bot của hai sứ quân, đánh boss, đánh nhau, ra vào, khởi động lại server giữa buổi, xem thư quà.
6. **Deploy:** server + admin trước (công tắc **tắt**), rồi bản game mới, rồi bật công tắc và dời giờ Công thành nếu chủ game chọn vậy.

Kiểm theo `CLAUDE.md` của từng phần: `cargo fmt`, `clippy`, `cargo test`; test EditMode Unity trên bản sao; lint admin.

## 13. Rủi ro

- **Tàn Sát kéo người vào trận không hỏi** là điều mới với game. Cần thử kỹ lúc người bị đánh đang mở cửa sổ khác, đang chuyển map, đang mất mạng.
- **Bản game cũ** không có khung Tranh Bá và không biết bị kéo vào trận. Nên chặn bản cũ vào chiến trường ("Cập nhật game để tham gia Tranh Bá").
- Đông người: 10 khu × 30 người, nửa giờ PK liên tục. Cần đo tải trên dev với bot trước khi mở.
- Hai sứ quân thông đồng: luật mục 6 chặn phần lớn; admin xem được lịch sử trận để xử tay.

## 14. Gói tin cho client

Server đã làm (nhánh `clan-war`). Luật đầy đủ: [game-server/docs/rules/clan.md › Tranh Bá Sứ Quân](../../game-server/docs/rules/clan.md#tranh-bá-sứ-quân).
Số nguyên big-endian, `str` = `u16 số byte` + UTF-8, giờ là `u64` ms Unix, cờ `u8` 0/1 (như mọi gói).

### Giao thức 18

- Client gửi `Hello u16 = 18`. Server nhận 17–18, Welcome nhắc lại số client gửi (`u16 18, str tên server`).
- Không gói cũ nào đổi byte. Client 17 vẫn chơi được, chỉ không vào Tranh Bá ("Cập nhật game để tham gia Tranh Bá") và không
  có tab BXH 12, 13.

### Số cố định

| | Số |
|---|---|
| Bản đồ chiến trường | **M32** "Chiến Trường Tranh Bá", 2048 × 704; `data/maps/M32.bin` hiện là bản chép của Đấu Trường M29 (cần vẽ riêng) |
| NPC vào | **111** Vệ Binh Lê Dũng, M1 Làng Thanh Khê (1167, 672). Dòng: 0 "Vào doanh trại", 1 "Vào Đấu Trường", **2 "Vào Tranh Bá"**, 3 "Đóng" |
| NPC rời | **189** Người Dẫn Đường, M32 (96, 512). Dòng: **0 "Rời Tranh Bá"**, 1 "Đóng" |
| Chỗ về | M1 (1183, 704) |
| Chỗ xuất phát | (200, 544), (600, 544), (1450, 544), (1850, 544), bốc ngẫu nhiên |
| Đại Thú Vương | quái **49020** cấp 150, spawn 49020 ở (1120, 544), boss (MobBosses có cờ). hình **Kim Ngưu** sprite 102430 (tấm đi 102438), vẽ mới ở `design/mob-art/ai/dai_thu_vuong/kim_nguu` |
| Khu | 0–9 (10 khu), số khu là số thật trong gói Zone; chiến trường không đổi khu được (Config: M32 nằm trong danh sách bản đồ không đổi khu) |
| Lịch mặc định | Chủ nhật 19:55 mở cửa, 20:00 boss, 20:30 Tàn Sát, 20:55 hết vào, 21:00 kết thúc; **admin đổi được**, client đọc giờ trong ClanWarState, không tự tính |

### Gói mới

**c2s 310 ClanWar** `u8 việc`: 0 hỏi trạng thái → ClanWarState; 1 bảng xếp hạng → ClanWarBoard; số khác là sai bố cục (server
đóng kết nối). Gửi được trong trận, ở đâu cũng được.

**s2c 310 ClanWarState**

```
u8  giai đoạn       0 chưa mở (hay tắt), 1 mở cửa, 2 săn boss, 3 Tàn Sát, 4 đã hết
u64 giai đoạn hết   lúc giai đoạn này hết (0/4: lúc mở cửa buổi kế tiếp)
u64 mở cửa
u64 boss ra         (= giờ bắt đầu giai đoạn 1)
u64 Tàn Sát         (= giờ bắt đầu giai đoạn 2)
u64 kết thúc
u8  đang ở chiến trường
u8  khu             255: không ở chiến trường
u32 điểm PK của mình
u16 chuỗi thắng liên tiếp
u64 sát thương boss của mình
u32 thắng
u32 thua
u64 được bảo vệ tới  0: không
u32 mã sứ quân       0: chưa có sứ quân
u32 điểm PK của sứ quân
u64 sát thương của sứ quân
u16 hạng bảng boss của sứ quân   0: chưa có
u16 hạng bảng PK của sứ quân     0: chưa có
```

Tổng 93 byte, không thêm ô (bản game giao thức 18 đầu tiên coi thừa byte là lỗi). Giờ server lúc gửi đi trong gói riêng
ClanWarClock (S2C 312, `u64` ms) ngay trước mỗi ClanWarState: client đếm ngược và đổi giai đoạn theo giờ này, không theo
giờ máy; bản chưa biết gói này bỏ qua. Server gửi: lúc vào game (client 18, Tranh Bá đang bật), sau khi vào / rời chiến trường, sau mỗi trận Tàn Sát
(cả hai người), khi về chỗ xuất phát sau trận thua, và mỗi 5 giây (`check_secs`) cho người đang ở chiến trường. Không bật thì
không gửi lúc vào game; ClanWar việc 0 vẫn trả (giai đoạn 0).

**s2c 311 ClanWarBoard**

```
u8  đang diễn ra    1: buổi đang chạy (số trực tiếp); 0: kết quả đã chốt gần nhất
u64 lúc chốt        0: chưa chốt
bảng Sát Thương Boss, rồi bảng Chiến PK, mỗi bảng:
  u16 n             tối đa 50
  n × { u16 hạng, u32 mã sứ quân, str tên, u8 cờ, u64 số }   số = sát thương / điểm
  u16 hạng sứ quân mình   0: không có
  u64 số sứ quân mình
```

Chưa có buổi nào: `0, 0`, hai bảng `n = 0, 0, 0`.

### Gói dùng lại

| Việc | Gói |
|---|---|
| Vào | TalkNpc 111 → NpcSay (4 dòng) → NpcChoose 111 dòng 2 → NpcClose, rồi như qua cổng: Map (M32), Zone, MobBosses, Mobs, Players…, rồi Notice "Đã vào chiến trường Tranh Bá, khu N", ClanWarState. Không được: NpcClose + Notice (câu ở clan.md) |
| Rời | TalkNpc 189 → NpcChoose 189 dòng 0 → NpcClose, Map (M1), Notice "Đã rời chiến trường Tranh Bá", ClanWarState |
| Đánh boss | Challenge vào Đại Thú Vương như boss bản đồ (máu chung của khu; BattleStart …). Chỉ trong giờ săn boss (giai đoạn 2 của gói); ngoài giờ: Notice. Không EXP, không rơi đồ |
| Khiêu chiến (Tàn Sát) | DuelInvite `str tên` như Khiêu chiến (cờ gửi gì cũng được, server dùng không cho xem). Ở M32 giai đoạn 3: **không có DuelInvited, trận mở ngay**: cả hai nhận **DuelStart** (người bấm đi trước). Người bị khiêu chiến nhận DuelStart **bất cứ lúc nào** không trong trận: client phải vào màn trận từ bất kỳ màn nào (đang mở cửa sổ, đang đi). Không được: Notice |
| Hết trận | BattleEnd như Khiêu chiến (đầu hàng = Flee). Rồi Notice "+N điểm Tranh Bá (chuỗi S)" (thắng) hay "Bạn đã thua, được bảo vệ 15 giây" (thua; bỏ trận trước 3 lượt thì "Bạn bỏ trận trước 3 lượt nên không được bảo vệ" và không có bảo vệ), ClanWarState; người thua nhận Map (M32, một chỗ xuất phát, máu đầy) |
| Liên Trảm | Chat kênh 2 (Server), người gửi 0, tên "chat": "X đang Liên Trảm S trận!" cho người ở chiến trường |
| Câu theo giờ | Chat kênh 2 như thông báo cả server (mở cửa, boss ra, Tàn Sát, còn 5 phút, kết quả) |
| Hết giờ | Người còn ở chiến trường nhận Map (M1) + Notice "Tranh Bá Sứ Quân đã kết thúc" (đang trong trận thì sau trận) |
| BXH | RankingOpen (client 18) → RankingTabs n = 10: 0–6, 11, **12 "TB: Boss" (cột "Sát thương")**, **13 "TB: PK" (cột "Điểm")**. RankingTab 12/13 → RankingList: mỗi dòng một **sứ quân** (`mã` là mã sứ quân, `giá trị` u32, chặn ở 4.294.967.295), dòng của mình là sứ quân mình. Luôn là **kết quả đã chốt gần nhất** (kể cả lúc buổi đang chạy); số trực tiếp chỉ ở ClanWarBoard |
| Đăng nhập ở M32 | server đưa về chỗ rời (M1), phải vào lại qua NPC |

### Client cần làm

- Khung Tranh Bá khi đang ở M32 (giai đoạn, đồng hồ đếm tới `giai đoạn hết`, điểm, chuỗi, hạng sứ quân), nút mở bảng (ClanWar 1).
- Ở M32 giai đoạn 3: bấm "Khiêu chiến" trên người khác sứ quân gửi DuelInvite và chờ DuelStart, không mở hộp chờ đồng ý.
- Nhận DuelStart mà chưa từng có DuelInvited: vào trận ngay.
- Tab BXH 12, 13 hiện tên sứ quân (cờ không có trong RankingList; cờ ở ClanWarBoard).
