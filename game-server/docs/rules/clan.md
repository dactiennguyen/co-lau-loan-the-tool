# Sứ quân

Luật thuần ở `crates/core/src/clan/` (chi tiết `detail.rs`, lịch sử kênh `chat.rs`, việc của quản trị `admin.rs`; Doanh
Trại, Binh pháp, Quân nhu ở `camp.rs`; Tiễu phỉ ở `raid.rs`; 12 châu ở `siege.rs`; từ cấm và thưởng Bạch Hổ ở `rules.rs`, `boss.rs`, bộ lọc
`crates/core/src/chat/filter.rs`; bảng Binh pháp không khoá và ghi mơ hồ ở `sync.rs`); lưu ở `crates/storage` (`ClanStore`, migration 0051, sequence mã 0053); sổ sứ quân
lúc chạy, lệnh, việc nền ở `crates/server/src/handlers/clan.rs` (+ `clan/ops.rs`, `clan/admin.rs`), gói ở
`crates/server/src/packets/clan.rs` và `clan_info.rs`; Tiễu phỉ ở `handlers/clan/raid.rs`, 12 châu ở `handlers/clan/siege.rs`;
test TCP `tests/clan_tcp.rs`, `tests/clan_camp_tcp.rs`, `tests/clan_raid_tcp.rs`, `tests/clan_rules_tcp.rs`,
`tests/clan_siege_tcp.rs`; mọi lần ghi đi qua `handlers/clan/write.rs`; thưởng Bạch Hổ ở `handlers/clan/boss.rs`; màn quản trị
ở [admin.md](admin.md#sứ-quân).

Mẫu là game gốc 1.2.0: gói `c2s/1265` / `s2c/1265` (lệnh và trả lời), `c2s/1266` / `s2c/1266` (kênh sứ quân), `s2c/1267`
(thẻ trên đầu), đọc từ binary và gói bắt được ở [22-su-quan](../../../docs/app/events/22-su-quan.md). Giao thức dưới đây là
của project: giữ **số lệnh** của game gốc, đổi kiểu số cho hợp giao thức chung (mã nhân vật `u64`, chuỗi `u16`).

Nhãn nguồn: **[Đo code]** đọc trong binary 1.2.0, **[Đo gói]** từ gói bắt được, **[Đo ảnh]** đo trên ảnh, **[project đặt]**
số tự đặt vì client gốc không có (luật nằm ở server gốc): cần người dùng duyệt.

**Sửa lúc chạy (`clan_core`).** Các số ghi `clan_core.<ô>` trong hai bảng dưới nằm ở `[clan_core]` của `data/world.toml`
(`crates/core/src/clan/base.rs`, khoá cấu hình `clan_core`, trang quản trị › Luật Sứ quân › Luật chung, [admin.md](admin.md#cấu-hình));
mặc định là đúng các số trong bảng. Lưu xong có tác dụng ngay: sổ sứ quân giữ một bản (`Book::set_core`, đặt lại khi lưu, lúc nạp
sổ, mỗi lần quét nền), người online nhận lại Config (loại 100: phí, cấp lập, số góp) và tự xin lại Mine (quân số, duy trì, cấp kế
đều server gửi; client không giữ bản riêng). Hạ một giới hạn không đuổi, không hạ chức ai: quân số dưới số người đang có chỉ chặn
người mới vào (xin, duyệt, mời), bớt chỗ Quân sư / Thống lĩnh chỉ chặn phong thêm. Giữ cố định trong code: cấp tối đa 10 (Uy danh
mở ở cấp 10, nên bảng lên cấp đúng 9 ô, bảng theo cấp đúng 10 ô), hạn đơn 48 giờ, chờ 24 giờ sau khi rời, giải tán sau 24 giờ,
nhường cần 3 ngày (client ghi sẵn các số này trong câu hộp thoại của game gốc), độ dài tên, cáo thị, số cờ, khoảng cấp tối thiểu,
số dòng mỗi trang, nhật ký.

## Chức

| Số | Chức | Nguồn |
|---:|---|---|
| 0 | Quân sĩ | [Đo code] `sqy.a(I)` |
| 1 | Tinh binh | [Đo code] |
| 2 | Thống lĩnh | [Đo code] |
| 3 | Quân sư | [Đo code] |
| 4 | Chủ soái | [Đo code] |

| Việc | Ai được | Nguồn |
|---|---|---|
| Góp quân lương | mọi chức | [Đo code] `sqi.a21` |
| Rời | mọi chức trừ Chủ soái (Chủ soái nhường trước hay giải tán) | [Đo code] `sqy.f` |
| Nâng cấp, sửa Cáo thị | Quân sư, Chủ soái | [Đo code] `sqy.e` |
| Giải tán, huỷ giải tán | Chủ soái | [Đo code] `sqy.g` |
| Mời, xem và duyệt / từ chối đơn, đổi Cách nhận người | Thống lĩnh trở lên | [Đo code] `sqy.b`, chữ `sqbv` "Xét duyệt: Thống lĩnh trở lên duyệt đơn." |
| Đổi chức, nhường Chủ soái | Chủ soái | [Đo code] `sqy.c`, `sqy.d` |
| Trục xuất | Quân sư: người chức dưới 3; Chủ soái: mọi người trừ mình | [Đo code] `sqy.a(r, đích)` |
| Chức chọn được khi đổi chức | đích 0, 1 → 2, 3; đích 2 → 0, 3; đích 3 → 0, 2 | [Đo code] `sqy.h` |
| Số Quân sư, Thống lĩnh tối đa | 2 Quân sư, 4 Thống lĩnh (`clan_core.strategists_max`, `commanders_max`) | [project đặt] |
| Phong Tinh binh | Server tự làm lúc sang tuần: Quân sĩ có quân công tuần vừa qua ≥ 30 lên Tinh binh, Tinh binh dưới 30 về Quân sĩ (`clan_core.elite_merit`). Nhật ký "X được phong Tinh binh", "X trở lại làm Quân sĩ" | câu [Đo gói 321]; mốc 30: [project đặt] |

## Số và luật

| Luật | Giá trị | Nguồn |
|---|---|---|
| Lập sứ quân | 500 Ken, nhân vật cấp ≥ 30 (`clan_core.create_fee`, `create_level`), chưa ở sứ quân nào, hết thời gian chờ | [Đo code + gói] `sqm.e/f` |
| Cờ | 8 cờ (0–7) | [Đo gói] `sqm.d` |
| Tên | 4–14 ký tự; chữ (kể cả có dấu), số, một dấu cách giữa hai từ; không trùng (không phân biệt hoa thường) | độ dài và câu [Đo code] `sqm.k/l`, `sqt`; bộ lọc ký tự [project đặt] (`sqt.a` chưa chạy được) |
| Quân số tối đa | 20 + 5 × (cấp − 1): cấp 1 20, cấp 3 30, cấp 5 40, cấp 10 65 (`clan_core.capacity`, 10 ô, không giảm dần) | cấp 5 = 40 [Đo gói 307]; cấp 3 = 30 [Đo ảnh p13]; công thức [project đặt] |
| Cấp tối đa | 10 | Uy danh mở ở cấp 10 [Đo gói doanh 168]; [project đặt] |
| Lên cấp | Cần đủ Thanh thế (không tiêu), tiêu Quân lương | câu hộp y39 [Đo code] |
| Thanh thế cần lên cấp kế | 1→2 1.000; 2→3 4.000; 3→4 9.500; 4→5 18.000; 5→6 29.500; 6→7 45.000; 7→8 65.000; 8→9 90.000; 9→10 120.000 (`clan_core.prestige_need`, 9 ô, không giảm dần) | 5→6 [Đo gói 307]; 3→4 [Đo ảnh p13]; còn lại [project đặt] |
| Quân lương tiêu khi lên | lên 2: 50.000; lên 3: 100.000; lên 4: 150.000; lên 5: 250.000; lên 6: 350.000; lên 7: 500.000; lên 8: 700.000; lên 9: 1.000.000; lên 10: 1.500.000 (`clan_core.upgrade_cost`, 9 ô) | lên 3–5 [Đo gói 321]; lên 6 [Đo gói 307]; còn lại [project đặt] |
| Duy trì mỗi tuần | cấp 1 miễn phí; từ cấp 2: 5.000 × cấp Xu quân lương (`clan_core.upkeep`, 10 ô) | cấp 5 = 25.000 [Đo gói 307]; 15.000 [Đo gói 321, Đo ảnh p13 cấp 3]; công thức [project đặt] |
| Thiếu lương | Lúc sang tuần quân lương < phí duy trì: không trừ, "tuần thiếu lương" + 1; trả được thì về 0 | chữ "Thiếu lương s tuần" [Đo code]; cách trừ [project đặt] |
| Góp | tối thiểu 1.000 Xu mỗi lần; mỗi 200 Xu = 1 quân công, tối đa 50 quân công mỗi tuần từ góp (góp thêm vẫn vào quân lương); không hoàn (`clan_core.donate_min`, `xu_per_merit` ≥ 1, `donate_merit_week`) | [Đo code + gói] `sqm.h/i/j`, hộp x37 |
| Cáo thị | tối đa 150 ký tự; thành viên online nhận chat hệ thống "Sứ quân có cáo thị mới" | [Đo code] `sqm.m`; câu chat [Đo gói 295] |
| Cách nhận người | 0 Tự duyệt (đủ cấp là vào), 1 Xét duyệt, 2 Đóng (chỉ vào bằng lời mời); cấp tối thiểu 10–300 | [Đo code] `sqbv` |
| Đơn xin | hết hạn sau 48 giờ (cố định); mỗi người tối đa 5 đơn đang chờ; mỗi sứ quân tối đa 50 đơn (`clan_core.applications_per_player`, `applications_per_clan`) | 48 giờ [Đo code]; 5 và 50 [project đặt] |
| Lời mời | người được mời phải online, chưa ở sứ quân; tự huỷ sau 60 giây (`clan_core.invite_seconds`, gửi trong Invite) | "Người được mời phải đang online." [Đo code]; 60 giây [project đặt] |
| Rời | chờ 24 giờ mới vào được sứ quân khác; quân lương đã góp không hoàn | [Đo code] hộp Rời |
| Bị trục xuất | không phải chờ | [project đặt] |
| Nhường Chủ soái | người nhận đã ở sứ quân ≥ 3 ngày; Chủ soái cũ thành Quân sĩ | 3 ngày [Đo code]; chức cũ [project đặt] |
| Giải tán | 24 giờ sau lệnh; Chủ soái huỷ được trong lúc chờ; xong thì mọi thành viên không phải chờ | 24 giờ [Đo code]; không chờ [project đặt] |
| Tuần | bắt đầu thứ Hai 00:00 giờ Việt Nam | [project đặt] |
| Thanh thế từ đánh quái | mỗi trận thắng quái của một thành viên (cả trận ở ải Tiễu phỉ, Phỉ tướng) +1 Thanh thế, tối đa 100 mỗi người mỗi tuần (`clan_core.win_prestige_week`) | [project đặt]: nguồn 12 châu của game gốc chưa có; Bạch Hổ thưởng riêng ([Thưởng Bạch Hổ](#thưởng-bạch-hổ)); Tiễu phỉ thưởng thêm theo ải ([Tiễu phỉ](#tiễu-phỉ)), Phỉ tướng khi hạ được ([Phỉ tướng](#phỉ-tướng)) |
| Mục tiêu tuần 1 | "Thắng trận đánh quái": cả sứ quân thắng 500 trận trong tuần thì +300 Thanh thế (một lần mỗi tuần; `clan_core.goal_wins`, `goal_prestige`, thưởng chung cho cả ba mục tiêu) | tên mục [Đo code] `sqac.b`; số [project đặt] |
| Mục tiêu tuần 2 | "Điểm năng động": cộng mọi điểm năng động thành viên nhận trong tuần ([activity.md](activity.md): thắng trận, trả nhiệm vụ, vào trận Bạch Hổ); đủ 1.000 (`clan_core.goal_activity`) thì +300 Thanh thế (một lần mỗi tuần), nhật ký "Đạt mục tiêu tuần, Thanh thế +300", kênh sứ quân "Đạt mục tiêu tuần: Điểm năng động". Tiến độ không chặn ở mục tiêu, "Bạn góp" là điểm của người xem | tên [Đo code] `sqac.b`; câu kênh [Đo gói 295]; tiến độ không chặn [Đo gói 313 `(2, 1830, 1680, 26)`]; mốc 1.000 (gốc 1.680, luật chưa rõ) và thưởng [project đặt] |
| Mục tiêu tuần 3 | "Phá hết một lượt Tiễu phỉ": tiến độ = số lượt phá hết (mọi ải và Thủ lĩnh) tuần này, mục tiêu 1; "Bạn góp" = số lượt phá hết có người xem đánh; đạt thì +300 Thanh thế (một lần mỗi tuần), nhật ký "Đạt mục tiêu tuần, Thanh thế +300", kênh "Đạt mục tiêu tuần: Phá hết một lượt Tiễu phỉ" ([Tiễu phỉ](#tiễu-phỉ)) | tên [Đo code]; mục tiêu 1 [Đo gói DP1 `(3, 0, 1, 0)`]; "phá hết" = 3 ải và sào huyệt [Đo gói DP1: phá 1 ải không tính]; thưởng, câu kênh, "Bạn góp" [project đặt] |
| Nhật ký | giữ 100 dòng mới nhất | 100 dòng [Đo gói 321] |
| Chat sứ quân | như kênh Thế giới: làm sạch, 120 ký tự, cùng giới hạn tần suất | [project đặt] |
| Lịch sử kênh sứ quân | giữ 30 dòng mới nhất mỗi sứ quân (lời người chơi và dòng hệ thống), gửi lại lúc vào game và khi vào / rời sứ quân (ClanChat, thay cả kênh) | 30 dòng lúc vào game [Đo gói 295]; thay kênh [Đo code] `sqf.a` 0x1c3fbf0; lúc gửi lại khi vào / rời [project đặt] |
| Lọc từ cấm | tên sứ quân, cáo thị có từ cấm bị từ chối; chat sứ quân thay mỗi ký tự của đoạn có từ cấm bằng `*` ([Lọc từ cấm](#lọc-từ-cấm)) | [project đặt]; danh sách của server gốc chưa đo |
| Mã sứ quân | không dùng lại: lấy từ sequence `clan_id_seq` (migration 0053), lệnh lập bị từ chối không tốn mã | [project đặt] |
| Trong trận | mọi lệnh dùng được | [project đặt] |

## Giao thức

Opcode `c2s` 250 `Clan`, `s2c` 250 `Clan`, 251 `ClanTags` (giao thức 9) và 252 `ClanChat` (giao thức 10; giao thức 10 cũng thêm lệnh 26–29, loại 26–29, 104 và phần thêm của Config; giao thức 12 thêm `u8 danh` vào mỗi dòng ClanTags và lượt Phỉ tướng loại 1 trong khối lượt; giao thức 13 thêm lệnh 30, 31 và loại 31 của [12 châu](#12-châu)). Chat sứ quân dùng `Chat` (`c2s` 50 /
`s2c` 55) với kênh **3**. Mọi lời từ chối và báo thành công là `Notice` (13).

### c2s 250 Clan: `u8 lệnh` + trường

| Lệnh | Trường | Việc | Server trả |
|---|---|---|---|
| 0 | — | Sứ quân của mình (mở bảng, tab Tổng quan) | Mine |
| 1 | `str tìm, u16 trang (từ 1)` | Danh sách sứ quân (tìm theo tên chứa chữ, không phân biệt hoa thường) | List |
| 2 | `u32 mã sứ quân` | Chi tiết một sứ quân (hộp `sqbg`; giao thức 10) | Detail; không có hay đang giải tán: Notice "Không tìm thấy sứ quân này" |
| 3 | `str tên, u8 cờ` | Lập sứ quân | Notice, Mine, ClanTags |
| 4 | `u32 mã sứ quân` | Xin vào (Tự duyệt: vào ngay) | Notice, Mine (và List khi đang xem) |
| 5 | `u32 mã sứ quân` | Huỷ đơn | Notice, Mine |
| 6 | — | Đơn xin (Thống lĩnh trở lên) | Applications |
| 7 | `u64 mã nhân vật` | Duyệt đơn | Notice, Applications, Members, Mine |
| 8 | `u64 mã nhân vật` | Từ chối đơn | Notice, Applications |
| 9 | `str tên nhân vật` | Mời (người kia nhận Invite) | Notice |
| 10 | `u32 mã sứ quân, u8 đồng ý` | Trả lời lời mời | Notice, Mine |
| 11 | — | Thành viên | Members |
| 12 | `u64 mã nhân vật` | Trục xuất | Notice, Members, Mine |
| 13 | `u64 mã nhân vật, u8 chức` | Đổi chức | Notice, Members |
| 14 | `u64 mã nhân vật` | Nhường Chủ soái | Notice, Members, Mine |
| 15 | — | Rời | Notice, Mine |
| 16 | `str tên sứ quân gõ lại` | Giải tán (sau 24 giờ) | Notice, Mine |
| 17 | — | Huỷ giải tán | Notice, Mine |
| 18 | `str cáo thị` | Sửa cáo thị | Notice, Mine |
| 19 | `u8 cách nhận, u16 cấp tối thiểu` | Cách nhận người | Notice, Mine |
| 20 | `u32 Xu` | Góp quân lương | Notice, Mine (và CharacterInfo) |
| 21 | — | Nâng cấp | Notice, Mine |
| 22 | — | Nhật ký | Logs |
| 23 | — | Hoạt động (lượt Tiễu phỉ, mục tiêu tuần) | Activity |
| 26 | — | Thẻ Binh pháp của bảng Hậu cần | Tactics |
| 27 | `u8 mã binh pháp` | Nghiên cứu (Quân sư, Chủ soái) | Notice, Mine, Research |
| 28 | — | Thẻ Quân nhu | Supplies |
| 29 | `u32 mã mục, u8 số lượng` | Mua (client gốc luôn gửi 1) | Buy, Notice, túi (BagItems), CharacterInfo |
| 25 | — | Vào ải của game gốc (client gốc không dựng) | Notice "Hãy vào ải qua doanh trại." [Đo gói DP1, khi chưa có lượt; khi đang có lượt CÒN MỞ, bản làm lại trả cùng câu] |
| 30 | `u8 châu` | Khởi binh châu này, hay đổi sang châu này khi đã khởi binh châu khác; 0 = huỷ khởi binh (như `sqc.a(i,x)` [Đo code]; giao thức 13) | Notice, Mine, Board (31); lỗi: Notice |
| 31 | — | Bảng Tranh hùng 12 châu (như lệnh `0x1f` [Đo code]; giao thức 13) | Board (31) |
| 24 | — | Lệnh của game gốc chưa làm | Notice "chưa mở" |

### s2c 250 Clan: `u8 loại` + thân

| Loại | Tên | Thân |
|---|---|---|
| 0 | Mine | `u8 có`. 0: `u64 vào lại được lúc (ms, 0 = ngay), u8 n, n × u32 mã sứ quân đang xin`. 1: `u32 mã, str tên, u8 cờ, u8 cấp, u64 Thanh thế, u64 Thanh thế cần lên cấp (0 = cấp tối đa), u64 Quân lương, u64 Quân lương tiêu khi lên cấp (0 = cấp tối đa), u8 quân số, u8 tối đa, u32 duy trì mỗi tuần (0 = miễn phí), u8 tuần thiếu lương, u64 giải tán lúc (ms, 0 = không), str cáo thị, u8 cách nhận, u16 cấp tối thiểu, u64 mã Chủ soái, str tên Chủ soái, u8 chức của mình, u64 vào lúc, u32 quân công tuần, u64 quân công tổng, u8 quân công từ góp tuần này, u8 quân công từ góp tối đa, u16 số đơn đang chờ` (như `sqad`) |
| 1 | List | `u16 trang, u16 tổng trang (≥ 1), u8 n, n × {u32 mã, str tên, u8 cờ, u8 cấp, u8 quân số, u8 tối đa, u8 cách nhận, u16 cấp tối thiểu, str Chủ soái, u8 đã xin}` (như `sqp`); 10 dòng mỗi trang, xếp cấp giảm, Thanh thế giảm, mã tăng |
| 2 | Detail | `u32 mã, str tên, u8 cờ, u8 cấp, u64 Thanh thế, u8 quân số, u8 tối đa, u8 cách nhận, u16 cấp tối thiểu, str Chủ soái, str cáo thị, u8 đã xin (đơn còn hạn của người hỏi), u16 hạng ở tab Sứ quân của BXH (0 = ngoài top 100)` (như `sqn`) |
| 6 | Applications | `u8 n, n × {u64 mã, str tên, u16 cấp, u64 lúc xin}` (như `sqw`), mới nhất trước |
| 11 | Members | `u8 n, n × {u64 mã, str tên, u16 cấp, u8 chức, u32 quân công tuần, u64 quân công tổng, u8 online, u64 vào lúc}` (như `sqs`); xếp chức giảm, quân công tuần giảm, tên |
| 22 | Logs | `u8 n, n × {u64 lúc, str nội dung}` (như `sqr`), mới nhất trước; câu server dịch sẵn |
| 23 | Activity | `u8 n, n × {u8 mã mục tiêu, u64 tiến độ, u64 mục tiêu, u64 bạn góp}` (như `sqh`), rồi `u8 Tiễu phỉ còn, u8 Tiễu phỉ mỗi tuần, u8 Phỉ tướng còn, u8 Phỉ tướng mỗi tuần` (như `sqg.a–d`) và khối lượt đang diễn ra như loại 103; ba mục 1, 2, 3, tiến độ không chặn (giao thức 10) |
| 103 | Raid | khối lượt: `u8 có lượt`; có thì `u8 loại (0 Tiễu phỉ, 1 Phỉ tướng), u8 ải đang đánh (từ 1; số ải + 1 = sào huyệt), u32 quái còn, u32 quái của ải, u64 hết lúc (ms Unix), u8 trận mình đã đánh, u8 trận tối đa, u8 số ải, str người khởi binh` (như `sqz`, thêm `số ải`); gửi lúc khởi binh, mỗi lần ai đó trong sứ quân thách đấu hay hạ một con, lúc vào ải, lúc kết thúc (không còn lượt) [Đo gói DP1] (giao thức 10) |
| 26, 27 | Tactics, Research | `u8 n, n × {u8 mã, u8 cấp, u8 cấp tối đa, u8 cấp sứ quân cần, u64 Quân lương lên cấp kế (0 = tối đa), u8 đang có tác dụng}`, rồi chữ `u8 m, m × {u8 mã, str tên, str mô tả, u8 k, k × str hiệu ứng cấp 1…k}` (như `sqah`); 27 là trả lời của lệnh 27 |
| 28, 29 | Supplies, Buy | `u64 quân công còn dùng được, u8 n, n × {u32 mã mục, u32 mã vật phẩm, u32 giá quân công, u8 đã mua tuần này, u8 giới hạn tuần, u8 cấp sứ quân cần, u8 đã mở}, u8 số ngày phải ở sứ quân` (như `sqaa`, `sqab`); 29 là trả lời của lệnh 29 |
| 31 | Board | Bảng 12 châu (giao thức 13): `u8 giai đoạn (0 Khởi binh, 1 Chờ, 2 Đang Công thành, 3 Đã kết thúc), u64 bắt đầu, u64 kết thúc (ms Unix, tuần này), u8 n, n × {u8 mã, str tên, u16 cấp map, u16 bản đồ, u32 sứ quân giữ (0 = chưa có chủ), str tên sứ quân giữ, u8 cờ, u8 số sứ quân khởi binh tuần này, u32 điểm cao nhất tuần này, u8 % Xu khóa, u8 % đá rơi, u8 + lượt Tiễu phỉ, u8 + lượt Phỉ tướng}, u8 châu mình khởi binh (0 = chưa), u32 điểm sứ quân, u32 điểm của mình, u8 có sứ quân, u8 là Chủ soái, u32 thuế Xu, u32 thuế Xu mỗi cấp map, u32 thuế Thanh thế, u8 m, m × {u32 vật phẩm, u16 số, str tên} (quà Chủ soái), u8 số ngày phải ở sứ quân, u16 điểm Lính, u16 điểm Tướng`. Game gốc (`sqa`/`sqb` [Đo gói 327]) chỉ có `{u8 mã, str tên, i32 c, i32 chủ, str tên chủ, u8 số khởi binh, u8 g}, u8 châu mình`; bản làm lại gửi thêm số để client không giữ bảng châu riêng |
| 100 | Config | `u8 số cờ, u32 phí Ken, u16 cấp cần để lập, u32 Xu góp tối thiểu, u32 Xu mỗi quân công, u8 quân công góp tối đa mỗi tuần, u8 tên ngắn nhất, u8 tên dài nhất, u16 cáo thị dài nhất, u16 cấp tối thiểu nhỏ nhất, u16 cấp tối thiểu lớn nhất, u16 bản đồ doanh trại (0 = tắt), u8 n, n × u16 bản đồ không đổi khu` (như `sqm`, `sqm.p`), gửi lúc vào game ngay sau Durability và DeviceCheck và gửi lại cho mọi người online khi quản trị lưu khoá `clan_core` (client xin Mine khi nhận) |
| 102 | Invite | `u32 mã sứ quân, str tên, u8 cờ, u8 cấp, u8 quân số, u8 tối đa, str người mời, u16 giây còn lại` (như `sqo`) |
| 104 | OpenLogistics | `u8 thẻ` (0 Binh pháp, 1 Quân nhu): mở bảng Hậu cần (như `s2c/1265` lệnh `0x68`, byte `p`) |

### s2c 251 ClanTags

`u16 n, n × {u64 mã nhân vật, u32 mã sứ quân (0 = không có), str tên sứ quân, u8 cờ, u8 chức, u8 danh}` (như `s2c/1267`,
thêm `danh`). `danh` (giao thức 12) = 1 khi Binh pháp Uy danh của sứ quân đang có tác dụng (đã nghiên cứu, không thiếu
lương), 0 khi không; dòng bỏ thẻ là 0. Client vẽ cờ hiệu viền vàng, Chủ soái (chức 4) có danh hiệu "Danh tướng" [project
đặt: game gốc chưa có tác dụng]. Server gửi:

- cho người vừa vào bản đồ / khu: thẻ của chính mình và của mọi người cùng khu có sứ quân, ngay sau Players;
- cho người cùng khu: thẻ của người vừa vào (khi có sứ quân);
- cho người cùng khu và chính người đó khi thẻ đổi (vào, rời, đổi chức, giải tán): mã sứ quân 0 là bỏ thẻ;
- khi Uy danh của một sứ quân đổi (nghiên cứu xong, sang tuần thiếu lương, trả đủ lương, quản trị sửa): thẻ của mọi thành viên
  đang online của sứ quân đó cho người cùng khu và chính họ. Server so trạng thái sau mỗi lần sổ sứ quân đổi
  (`Book::renown_sync` trong `fan_out`: lệnh, việc nền, quản trị), nên thẻ đổi ở lần đổi sổ đó [project đặt].

### s2c 252 ClanChat (giao thức 10)

`u8 thay, u8 n, n × {u64 lúc (ms), u64 mã người gửi (0 = hệ thống), str tên, u8 chức, str chữ}` (như `s2c/1266`), cũ trước.
`thay` = 1: client xoá các dòng kênh sứ quân rồi thêm các dòng này; server luôn gửi `thay` = 1. Server gửi: lúc vào game (ngay sau
Config; chỉ khi kênh có dòng), và cho mọi người có thẻ đổi (vào, rời, bị trục xuất, giải tán) đang online. Dòng hệ thống
đã dịch sẵn sang tiếng Việt.

### Chat sứ quân

`c2s` Chat `u8 3, str chữ`; chưa ở sứ quân thì Notice "Bạn chưa ở sứ quân nào". Thành viên đang online nhận `s2c` Chat kênh
3 (mã, tên người gửi). Dòng hệ thống của sứ quân (vào, rời, lên cấp, cáo thị, góp, mục tiêu tuần) là Chat kênh 3 với mã 0, tên
rỗng. Mọi dòng (cả của người chơi) vào lịch sử của sứ quân (30 dòng). Lời có từ cấm: mỗi ký tự của đoạn đó thành `*` trước khi gửi
(người gửi cũng thấy bản đã che) và trước khi vào lịch sử ([Lọc từ cấm](#lọc-từ-cấm)).

### Lọc từ cấm

Danh sách và cách so ở `[clan_rules.filter]` của `data/world.toml` (khoá cấu hình `clan_rules`, sửa lúc chạy ở trang quản trị
"Luật Sứ quân → Từ cấm, Bạch Hổ"; server đọc lại mỗi lần dùng). Mọi số, danh sách là [project đặt]: game gốc che từ cấm bằng
`*` ([chat.md](chat.md)) nhưng danh sách của nó chưa đo. Bộ lọc thuần ở `game_core::chat::WordFilter`, kênh khác dùng lại được
(hiện chỉ sứ quân dùng).

| | Luật |
|---|---|
| So | chữ đưa về NFC (tên gõ dạng tách dấu cũng bắt; cáo thị, chat làm sạch như chat) và từ cấm cùng về chữ thường; so **cả từ** (chuỗi chữ cái, chữ số liền nhau): "vcl" khớp "ôi VCL!" nhưng không khớp "vcla"; từ cấm nhiều từ ("óc chó") phải khớp liền nhau |
| `fold_tones` (mặc định tắt) | bỏ dấu tiếng Việt cả hai bên trước khi so (đ → d): "dit" bắt cả "địt" nhưng "đĩ" cũng bắt "đi"; vì vậy danh sách mặc định ghi cả dạng có dấu và không dấu (bật lên thì hai dạng trùng nhau, không phải lỗi) |
| `joined` (mặc định tắt) | so thêm trên chuỗi chữ đã bỏ mọi dấu cách, dấu chấm ("v.c.l", "v c l"); đoạn khớp phải từ đầu một từ tới cuối một từ khác, qua ít nhất hai từ: không bắt "lồn" trong "lồng", "dm" trong "admin", "cc" trong "chiếc cốc"; vẫn có thể bắt nhầm hai từ lành ngắn liền nhau |
| Tên sứ quân (lập; quản trị đổi tên) | có từ cấm thì Notice "Tên sứ quân có từ không được dùng: X" (X là đoạn như người chơi gõ), kiểm trước khi lấy mã sứ quân và trước luật tên; không tốn Ken |
| Cáo thị (Chủ soái, Quân sư; quản trị) | "Cáo thị có từ không được dùng: X"; cáo thị cũ giữ nguyên |
| Chat sứ quân | mỗi ký tự của đoạn có từ cấm (cả các từ chồng nhau, cả dấu cách ở giữa) thành `*`, như game gốc che bằng `*`: lời không dài thêm, không vượt giới hạn độ dài chat; lời vẫn gửi |
| Kiểm dữ liệu | tối đa 500 từ, mỗi từ 1–30 ký tự và có chữ cái hay chữ số, không trùng (so chữ thường, giữ dấu) |
| Trang quản trị | ô "Thử chữ" so trên máy cùng cách với server (cả `fold_tones`, `joined`) |
| Danh sách mặc định | 14 từ tục phổ biến (có dấu, không dấu); không gồm tên người chơi thật |

## Doanh Trại

Bản đồ M26 "Doanh Trại" (`data/maps/M26.bin` từ gói s2c/11 DT4, `[[map]] id = 26`), bốn NPC 164–167 và `[clan_camp]` trong
`data/world.toml` (chỗ đứng, lời, dòng [Đo gói `doanh.jsonl`, ảnh DT4]). Không cổng, không quái, không có trên Bản đồ thế giới.

- **Vào**: Vệ Binh Lê Dũng (111, M1) dòng 0 "Vào doanh trại" (dòng 1 là "Vào Đấu Trường" như game gốc), tới (392, 544).
  Người chưa có sứ quân: Notice "Bạn chưa ở sứ quân nào" [project đặt].
- **Khu**: mỗi sứ quân một khu riêng của M26 (`presence::Pick::Camp`): vào khu đang có người cùng sứ quân, không thì khu
  trống đầu tiên; hết khu trống thì Notice "Doanh trại đang quá đông, hãy thử lại sau" và không đổi bản đồ (Vệ Binh "Vào
  doanh trại", Tiên Phong Trại "Vào ải" kiểm còn chỗ trước khi đi); vào game ở M26 / M27 mà hết khu thì về M1 (1183, 704)
  [project đặt]. Vì vậy tối đa 100 sứ quân cùng lúc có người ở doanh trại [project đặt]. Đổi khu ở M26 (và M27, M28 của `fixed_maps`) bị chặn: Notice
  "Không thể đổi khu ở nơi này" [Đo code `sqai.d`, `sqm.p = [25, 26, 27]`].
- **Ra**: Lính Gác Doanh (164) "Rời doanh trại" về M1 (1183, 704) cạnh Vệ Binh [Đo gói s2c/13 "M1"; điểm project đặt như rời
  Đấu Trường]. Vào game ở M26 mà không còn sứ quân thì về điểm này [project đặt]. **Rời sứ quân, bị trục xuất, sứ quân
  giải tán** (người chơi giải tán tới giờ, hay quản trị giải tán ngay): người đang online ở M26 hay M27 về điểm này ngay
  (server gửi `Event::RaidOver` cho những người đó, `handlers::clan::raid::over`: không còn sứ quân thì `camp::leave`); người
  đang trong trận thì về khi trận xong [project đặt].
- **Quân Sư Trại** (165): "Tiễu phỉ" khởi binh Tiễu phỉ ([Tiễu phỉ](#tiễu-phỉ)); "Phỉ tướng" (`warlord_label`) khởi binh
  Phỉ tướng ([Phỉ tướng](#phỉ-tướng)); `warlord = 0` thì dòng này vẫn Notice "…: chức năng này chưa mở."
  (`CommonNotice::Unavailable`). **Tiên Phong Trại** (166): "Vào ải" tới Sơn Trại M27 (cả hai loại lượt).
- **Hậu Cần Trại** (167): "Binh pháp" / "Quân nhu" đóng hộp thoại và gửi Clan loại 104 thẻ 0 / 1; người chưa có sứ quân
  nhận Notice như khi vào.

### Binh pháp

7 mục của `[[clan_camp.tactic]]` (mã, tên, mô tả, cấp sứ quân cần, chữ hiệu ứng từng cấp [Đo gói `doanh.jsonl:168`]).

| | Luật | Nguồn |
|---|---|---|
| Ai nghiên cứu | Quân sư, Chủ soái (người khác: "Bạn không có quyền làm việc này") | nút chỉ hiện khi chức ≥ 3 [Đo code `sqac.e`]; server kiểm cùng luật [project đặt] |
| Điều kiện | chưa tối đa ("Đã đạt cấp tối đa"), sứ quân đủ cấp ("Mở ở sứ quân cấp N"), đủ Quân lương ("Cần N Xu quân lương") | chữ [Đo code `sqac.d`]; thứ tự kiểm [project đặt] |
| Giá cấp 1, 2, 3 | 50.000, 100.000, 200.000 Xu quân lương; Uy danh (1 cấp) 500.000 | [Đo gói 168, nhật ký 321] |
| Giá cấp 4, 5 | 400.000, 800.000 (gấp đôi mỗi cấp) | [project đặt] |
| Ghi | trừ Quân lương của sứ quân, ghi cấp vào tài liệu sứ quân (`tactics`), nhật ký "X nghiên cứu Y lên cấp N, tiêu M Xu quân lương", Notice "Đã nghiên cứu Y cấp N" | chữ nhật ký, Notice [project đặt] |
| Có tác dụng | khi sứ quân không thiếu lương (`unpaid_weeks = 0`); thiếu lương thì gói gửi `có tác dụng = 0`, client ghi "Tạm ngưng: sứ quân thiếu lương" | chữ [Đo code]; "thiếu lương" = còn tuần chưa trả duy trì [project đặt] |
| Luyện binh | +2/4/6/8/10 % EXP mỗi trận thắng quái, nhân thêm vào % EXP của sự kiện | % [Đo gói 168]; cách cộng [project đặt] |
| Lương thảo | +1…5 % Xu khóa mỗi lần nhặt Xu khóa trên bản đồ (làm tròn xuống); nhiệm vụ ngày "nhặt Xu khóa" chỉ tính số của đống Xu, không tính phần thêm | % [Đo gói 168]; lúc tính, nhiệm vụ ngày [project đặt] |
| Trận pháp | +2/4/6/8/10 % sinh lực (tối đa và hiện có) và tấn công của thành viên trong trận ở ải Tiễu phỉ và trận Phỉ tướng | % [Đo gói 168]; cộng vào tấn công, sinh lực lúc vào trận, áp cả Phỉ tướng [project đặt] |
| Tiếp tế | cấp 5: +1 lượt Tiễu phỉ mỗi tuần (cấp 1–4 không có tác dụng) | [Đo gói 168] |
| Hậu cần | +2/4/6/8/10 % quân công cuối lượt Tiễu phỉ, làm tròn (5 → 5, 5, 5, 5, 6) | % [Đo gói 168]; phần Xu khóa không có (bản làm lại không thưởng Xu khóa cuối lượt); làm tròn [project đặt] |
| Hiệu triệu | +10/20/30/40/50 % quân công thưởng khi hạ Phỉ tướng (`effect = "warlord_merit"`), làm tròn; cấp 5 thêm +1 lượt Phỉ tướng mỗi tuần (`warlord_turns = [0, 0, 0, 0, 1]`) | [project đặt]: game gốc chỉ có tên, mô tả (Phỉ tướng chưa làm); "Tạm ngưng" khi thiếu lương như mọi Binh pháp |
| Uy danh | cờ hiệu viền vàng trên thẻ sứ quân, Chủ soái có danh hiệu "Danh tướng" (`effect = "renown"`, ClanTags `danh` = 1); không cộng chỉ số | [Đo gói 168: game gốc "Chưa có tác dụng, phần hình sắp có"]; tác dụng [project đặt] |

### Quân nhu

7 mục của `[[clan_camp.supply]]`: mã mục, vật phẩm, giá quân công, giới hạn mỗi tuần, cấp sứ quân cần [Đo gói
`doanh.jsonl:172`]. Vật phẩm theo mã game của gói: Trứng Gà (3 → mã server 10003), Băng Tâm (21), Trứng Linh Điểu (4 →
10004), Bình Huyết Linh (Rỗng) (16), Trứng Thần Ưng (5), Trứng Phượng Hoàng (6), Trứng Thần Long (12).

| | Luật | Nguồn |
|---|---|---|
| Quân công dùng được | quân công tổng − quân công đã tiêu (`merit_spent` của thành viên); Mine vẫn gửi quân công tổng | [project đặt] |
| Đứng ở đâu | lệnh Mua (c2s 250 loại 29) chỉ làm được khi đứng cạnh Hậu Cần Trại (167) ở Doanh Trại, như nói chuyện với NPC (`npc_menu::reach`): ở bản đồ khác "Hãy đến Doanh Trại để gặp Hậu Cần Trại", ở xa "Hãy lại gần Hậu Cần Trại để nói chuyện"; kiểm sau các luật dưới (lời báo của chúng như cũ) | [project đặt] (client gốc chỉ mở bảng qua NPC) |
| Kiểm theo thứ tự | mục có không; sứ quân đủ cấp ("Cần sứ quân cấp N để mở mục này"); còn lượt tuần ("Đã đủ giới hạn tuần"); ở sứ quân đủ 3 ngày ("Cần ở sứ quân từ 3 ngày trở lên."); đủ quân công ("Không đủ quân công, cần N") | chữ, thứ tự ba mục client kiểm [Đo code `sqac.a(sqab, J)`]; 3 ngày [Đo code, chữ chân bảng]; chỗ của mục 3 ngày [project đặt] |
| Ghi | trừ quân công, tăng lượt tuần, cho món **khoá giao dịch** vào túi trong cùng một transaction (`ClanStore::clan_commit_grant`); túi đầy thì không ghi gì | chữ "Món mua về khoá giao dịch." [Đo code]; transaction [project đặt] |
| Lượt tuần | về 0 khi sang tuần (`Clan::settle`, thứ Hai 00:00 giờ Việt Nam) | [project đặt] |
| Notice | "Đã mua N X, tiêu M quân công" | [project đặt] |

### Số project đặt của Doanh Trại

| Số / luật | Giá trị |
|---|---|
| Người chưa có sứ quân vào doanh trại, mở Hậu cần | Notice "Bạn chưa ở sứ quân nào" |
| Khu của sứ quân | khu có người cùng sứ quân, không thì khu trống đầu; hết khu: "Doanh trại đang quá đông, hãy thử lại sau" |
| Vào game ở M26 khi không còn sứ quân | về M1 (1183, 704) |
| Rời, bị trục xuất, sứ quân giải tán khi đang ở M26 / M27 | về M1 (1183, 704) ngay |
| Hết khu trống | Notice, không đổi bản đồ; vào game ở M26 / M27 thì về M1 |
| Binh pháp cấp 4, 5 | 400.000, 800.000 Xu quân lương |
| Thứ tự kiểm khi nghiên cứu | quyền, mục, tối đa, cấp sứ quân, Quân lương |
| "Thiếu lương" | `unpaid_weeks > 0` |
| Luyện binh với sự kiện x2 EXP | nhân: % sự kiện × (100 + Luyện binh) / 100 (`game_core::clan::camp::drill_exp_percent`) |
| Lương thảo | tính lúc nhặt Xu khóa, làm tròn xuống; nhiệm vụ ngày chỉ tính số gốc (`game_core::clan::camp::ration_extra`) |
| Cấp Binh pháp vượt dữ liệu | tính như cấp cao nhất có trong `[[clan_camp.tactic]]` |
| Quân công tiêu | trừ vào `merit_total − merit_spent`; Mine vẫn gửi tổng |
| Kiểm 3 ngày | sau giới hạn tuần, trước quân công |
| Chữ Notice | "Đã nghiên cứu Y cấp N", "Đã mua N X, tiêu M quân công", nhật ký nghiên cứu, "Binh pháp này không có", "Mục Quân nhu này không có" |

## Tiễu phỉ

Lượt đánh phỉ của cả sứ quân ở Sơn Trại M27. Số đo: [23-danh-phi.md](../../../docs/app/events/23-danh-phi.md) (DP1, DP2;
một lượt thật của sứ quân cấp 5, hết giờ ở ải 2). Luật: `game_core::clan::raid`, số: `[clan_raid]` của `data/world.toml` (từ 08/12 sửa lúc chạy bằng khoá `clan_raid`, trừ bản
đồ, NPC, quái, số ải: [admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân); `[clan_camp]` tương tự với khoá `clan_camp`);
server: `handlers::clan::raid`, `fight::challenge` / `finish`. Client Unity: `ClanKind.Raid`, `ClanRaid`, `ClanRaidTurns` và tab
Hoạt động của `ClanWindow` ([23-danh-phi.md#bản-làm-lại](../../../docs/app/events/23-danh-phi.md#bản-làm-lại)).

| | Luật | Nguồn |
|---|---|---|
| Bản đồ | M27 "Sơn Trại" (`data/maps/M27.bin` từ s2c/11 DP1, 80 × 26 ô, tileset 15, nền 10019 / 10049), không cổng, không NPC; mỗi sứ quân một khu riêng như Doanh Trại (`Pick::Camp`), không đổi khu được (`fixed_maps`) | [Đo gói DP1]; khu riêng [project đặt như M26] |
| Khởi binh | Quân Sư Trại (165) dòng "Tiễu phỉ": khởi binh ngay, không hỏi lại. Thống lĩnh trở lên ("Thống lĩnh trở lên mới được khởi binh"); không có lượt đang đánh, kể cả lượt đã xong còn chờ đưa người về ("Sứ quân đang có lượt đánh phỉ"); còn lượt tuần ("Sứ quân đã hết lượt Tiễu phỉ tuần này"); không đang giải tán | không hỏi lại, chữ NPC [Đo gói DP1]; câu từ chối thứ hai, ba [project đặt] |
| Khi khởi binh | ghi ngay; người làm nhận Notice "Khởi binh Tiễu phỉ thành công, vào doanh trại gặp Tiên Phong Trại để xuất trận" và Activity; cả sứ quân nhận Raid (103) và dòng kênh "X khởi binh Tiễu phỉ, bọn phỉ chiếm N ải và sào huyệt"; người khác đang online nhận Notice "X khởi binh Tiễu phỉ, vào doanh trại gặp Tiên Phong Trại để xuất trận" và Activity (tab Hoạt động đổi theo) | [Đo gói DP1: lệnh 24, 103, 105, s2c/1266] |
| Lượt mỗi tuần | Tiễu phỉ 2 (+1 với Tiếp tế 5), Phỉ tướng 1 khi sứ quân cấp ≥ 3 (+1 với Hiệu triệu 5; [Phỉ tướng](#phỉ-tướng)); về đầu khi sang tuần; lượt đang đánh qua tuần mới vẫn đánh tiếp | 2, 1 [Đo gói DP1 sqg `2,2,1,1`]; cấp 3 [Đo code]; châu Cửu Phong, Tam Khê, Lam Lĩnh chưa có |
| Vào ải | Tiên Phong Trại (166) "Vào ải": có lượt đang đánh thì tới M27 (104, 672), nhận Raid; không có: Notice "Chưa có lượt nào đang diễn ra"; lệnh 25: "Hãy vào ải qua doanh trại." | [Đo gói DP1: s2c/13 "M27", chỗ đứng (96, 640) + (8, 32) như M26]; câu [Đo code `sqar.a3`] |
| Ải | ải 1: 20 con, ải 2: 30 con, ải 3: 40 con, rồi sào huyệt: 1 Thủ Lĩnh Phỉ; cả sứ quân hạ chung (mỗi trận thắng trừ 1) | 20, 30 [Đo gói DP1]; 40, sào huyệt 1 con [project đặt] |
| Quái | spawn 49003 "Sơn Tặc" (hệ Hỏa, hình 100030) ở các ải, 49004 "Thủ Lĩnh Phỉ" (hình 100070) ở sào huyệt, cả hai đứng ở hàng 20 cạnh chỗ vào; mỗi người đánh bản riêng (quái không bị giữ); quái sai ải: "Quái này không ở ải đang đánh" | Sơn Tặc, id "mob49003" [Đo gói DP1]; chỗ đứng, Thủ lĩnh, câu [project đặt] |
| Cấp, chỉ số trong trận | quái mang cấp người đánh; chỉ số khai ở cấp 124 nhân `(cấp / 124)^pow` (HP 1,0398, tấn công 1,3964, phòng thủ 0,5256); Sơn Tặc 124: HP 2.617, tấn công 510, phòng thủ 46; Thủ lĩnh: ×3 HP, ×1,5 tấn công, phòng thủ | HP 2.617 ở cấp 124 [Đo gói DP1]; tấn công, phòng thủ [Suy luận]; cách nhân theo cấp, Thủ lĩnh [project đặt] |
| Trận | theo lượt như quái thường; tính trận ngay khi thách đấu (ghi database ngay, server sập cũng không được đánh lại); tối đa 12 trận mỗi người mỗi lượt, tính chung mọi ải; trận 13: "Bạn đã đánh đủ 12 trận trong lượt này"; hết giờ thì không thách đấu được | [Đo gói DP1]; ghi ngay [project đặt] |
| Trận nào trừ quái | trận giữ vé lúc thách đấu (`RaidTicket`: `started_at` của lượt, ải, quái); thắng chỉ trừ một con khi lượt, ải và quái còn đúng như vé; trận của lượt cũ, của ải đã phá (người khác phá trước) chỉ có EXP như trận dở | [project đặt] |
| Thưởng mỗi trận | EXP = EXP trận thắng quái cùng cấp (gồm sao, giọt nước, Luyện binh, sự kiện) × 27,8 %; Xu theo Vàng trong trận như quái thường; không Xu khóa, không rơi đồ, không tính `drop_band`; vẫn tính trận thắng (Thanh thế +1, mục tiêu tuần 1, điểm năng động) | 486–500 EXP, 0–29 Vàng, không Xu khóa / đồ [Đo gói DP1]; 27,8 % [project đặt, khớp 12 trận DP1 sai 0 / −1]; mục tiêu 1 [Đo gói DP1: +12] |
| Quân công giữa lượt | mỗi 6 trận thắng trong ải của một người: +1 quân công | [project đặt: DP1 +2 sau 12 trận, nguồn CÒN MỞ] |
| Phá ải | ải hết quái: kênh "Đã phá ải N" (ải cuối: "Đã phá ải N, tiến vào sào huyệt"), ải kế mở ngay, người đang ở ải không đổi bản đồ | [Đo gói DP1; câu sào huyệt Đo gói guild.jsonl:295] |
| Kết thúc | hết 1 giờ (server kiểm mỗi 5 giây) hay hạ Thủ lĩnh ("Đã hạ Thủ lĩnh phỉ, Tiễu phỉ toàn thắng") | 1 giờ [Đo gói DP1]; 5 giây [project đặt; gốc trễ tới 27 s] |
| Thư thưởng | sổ cộng quân công và ghi danh sách thư chưa gửi (`RaidWeek.unpaid`) cùng lần ghi kết thúc; việc nền (`check_secs`) chỉ gửi thư sau khi sổ đã ghi được, mỗi thư mang mã `clan-raid:{sứ quân}:{started_at}:{nhân vật}` (thư đã có mã đó thì không gửi lại), gửi được thì bỏ khỏi danh sách; lỗi database thì lần sau gửi tiếp phần còn lại; không thư nào gửi hai lần | [project đặt] |
| Thưởng cuối lượt | Thanh thế +200 mỗi ải phá được; hạ Thủ lĩnh: thêm +500 Thanh thế và +10.000 quân lương. Nhật ký "Tiễu phỉ: phá N ải, Thanh thế +X" (hạ Thủ lĩnh: "Tiễu phỉ: phá N ải, hạ Thủ lĩnh, Thanh thế +X, quân lương +Y Xu"); kênh "Tiễu phỉ kết thúc: phá N ải" (", hạ Thủ lĩnh phỉ"). Phá ≥ 1 ải: mỗi người đã đánh trong lượt (kể cả thua) +5 quân công (Hậu cần thêm %) và thư "Thưởng Tiễu phỉ" của "Hệ Thống": "Sứ quân X phá N ải. Phần thưởng của bạn kèm theo thư, quân công +M", quà 1 Trứng Gà khoá | 200, câu nhật ký, kênh, thư, quà, +5 [Đo gói DP1, DP2]; 500 và 10.000 [Đo gói nhật ký cũ "phá 3 ải, hạ Thủ lĩnh, Thanh thế +1.100, quân lương +10.000 Xu"]; ai nhận, phá 0 ải không thưởng [project đặt] |
| Khi kết thúc | cả sứ quân nhận Raid không còn lượt; người đang ở M27 nhận Notice "Lượt đánh phỉ đã kết thúc, sau 10 giây sẽ về doanh trại"; 10 giây sau server đưa người còn ở M27 về Doanh Trại (392, 544), người đang trong trận thì về khi trận xong; trận đang dở lúc kết thúc vẫn thưởng EXP nhưng không trừ quái | [Đo gói DP1: s2c/1256, s2c/13 "M26"]; chỗ đứng, trận dở [project đặt] |
| Vào game ở M27 | sứ quân không còn lượt đang đánh: về chỗ vào Doanh Trại (không còn sứ quân: về M1 như M26) | [project đặt; gốc CÒN MỞ] |
| Ghi | khởi binh, thách đấu (số trận), phá ải và kết thúc ghi ngay (`clan_commit`); trận thắng khác đổi sổ trong bộ nhớ, việc nền 60 giây ghi. Trước khi kết thúc lượt và trước khi tính một trận thắng, sổ sang tuần nếu tới tuần mới (`Clan::settle`) để lượt, mục tiêu tuần tính vào đúng tuần | [project đặt] |

### Số project đặt của Tiễu phỉ

| Số / luật | Giá trị | Lý do |
|---|---|---|
| Ải 3 | 40 Sơn Tặc | DP1 hết giờ ở ải 2; theo nhịp 20, 30 |
| Sào huyệt | 1 Thủ Lĩnh Phỉ (49004), HP ×3, tấn công ×1,5, phòng thủ ×1,5 của Sơn Tặc, hình 100070, không phải boss (mỗi người đánh bản riêng, ai hạ trước thì lượt xong) | chưa ai thấy sào huyệt |
| Thanh thế hạ Thủ lĩnh | +500, quân lương +10.000 | tách từ nhật ký cũ 1.100 = 3 × 200 + 500 |
| Chỉ số theo cấp | `(cấp / 124)^1,0398 / ^1,3964 / ^0,5256` | đường cong quái thường (`tools/world-from-data.py power_fit`); mới đo một người cấp 124 |
| Tấn công 510, phòng thủ 46 của Sơn Tặc 124 | | suy luận từ sát thương DP1 |
| EXP 27,8 % (`exp_permille = 278`) | | khớp 12 trận DP1 |
| Quân công giữa lượt | +1 mỗi 6 trận thắng | DP1 +2 sau 12 trận, nguồn CÒN MỞ |
| Người nhận thưởng cuối | người đã thách đấu trong lượt; phá 0 ải: không ai | DP1 chỉ có tiheo1 |
| Hậu cần | % quân công cuối, làm tròn; không Xu khóa | không đo |
| Trận pháp | % cộng vào sinh lực tối đa / hiện có và tấn công lúc vào trận | không đo cách cộng |
| Mục tiêu tuần 3 | thưởng +300 Thanh thế, "Bạn góp" = lượt phá hết có mình đánh | như mục 1, 2 |
| Kiểm hết giờ | mỗi 5 giây (`check_secs`) | gốc trễ tới 27 s |
| Chỗ về | chỗ vào Doanh Trại (392, 544) | s2c/13 không có chỗ |
| Chỗ quái | Sơn Tặc ô (15, 20), Thủ lĩnh ô (19, 20) | gốc ô (−1, −1) |
| Câu | "Sứ quân đang có lượt đánh phỉ", "Sứ quân đã hết lượt Tiễu phỉ tuần này", "Quái này không ở ải đang đánh", "Đạt mục tiêu tuần: Phá hết một lượt Tiễu phỉ"; "Thống lĩnh trở lên mới được khởi binh" dùng làm lời từ chối | |
| Vào game ở M27 không còn lượt | về Doanh Trại | |

### Khác game gốc có chủ ý

- Thưởng cuối lượt không có Xu khóa (DP2 không có Xu khóa nào).
- **Phỉ tướng** đánh được, theo số project đặt (gốc chưa đo, đánh ở M28; bản làm lại tạm ở M27): [Phỉ tướng](#phỉ-tướng).
- **Hiệu triệu** có tác dụng (% quân công Phỉ tướng, cấp 5 thêm lượt) và **Uy danh** có tác dụng (ClanTags `danh`, cờ viền
  vàng, danh hiệu Danh tướng); game gốc chỉ có tên, mô tả, Uy danh ghi "Chưa có tác dụng".

### CÒN MỞ

Ải 3, sào huyệt và Thủ lĩnh thật; cấp quái khi nhiều người cấp khác nhau đánh; nguồn +2 quân công, +2 Thanh thế giữa lượt;
thư thưởng khi phá nhiều ải, khi có Hậu cần, người không đánh có nhận không; rời ải giữa lượt, vào lại ải; lệnh 25 khi đang có
lượt; trường `c` của bản ghi quái M27; `s2c/22` đến chậm 2–6 s; lượt cộng của châu (Cửu Phong, Tam Khê, Lam Lĩnh).

Ba việc review 07/12 tìm ra đã sửa 08/12: khoá sổ trên đường nóng ([Binh pháp không khoá](#binh-pháp-không-khoá)), mua Quân
nhu từ xa ([Quân nhu](#quân-nhu): phải đứng cạnh Hậu Cần Trại), ghi mơ hồ khi mất kết nối ([Ghi và mất
kết nối](#ghi-và-mất-kết-nối)).

## Phỉ tướng

Lượt đánh một tướng phỉ của cả sứ quân (`RaidKind::Warlord`). Game gốc có dòng "Phỉ tướng" ở Quân Sư Trại và số lượt
trong Activity [Đo gói DP1 sqg `2,2,1,1`], nhưng chưa ai đo một lượt thật (gốc đánh ở M28): **mọi số dưới đây là [project
đặt]**, tạm đánh ở Sơn Trại M27. Luật: `game_core::clan::raid` (`start_warlord`, `end_warlord`), số: các trường `warlord*`
của `[clan_raid]` trong `data/world.toml` (sửa lúc chạy bằng khoá `clan_raid`, trừ `warlord`, `warlord_label`:
[admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)). Dùng chung với Tiễu phỉ: chỗ lượt
(`RaidWeek.current`, không chạy cùng lúc hai loại), bản đồ, khu, vào ải, kết thúc, về trại, thư, ghi database.

| | Luật | Số |
|---|---|---|
| Bật | `warlord` = mã quái Phỉ tướng; 0 thì tắt (dòng NPC báo "chưa mở", Activity vẫn gửi lượt) | 49005 |
| Khởi binh | Quân Sư Trại (165) dòng `warlord_label`, không hỏi lại. Kiểm theo thứ tự: Thống lĩnh trở lên ("Thống lĩnh trở lên mới được khởi binh"); không đang giải tán; sứ quân cấp ≥ `warlord_clan_level` ("Sứ quân cấp 3 mới đánh được Phỉ tướng"); không có lượt nào đang chạy, kể cả lượt Tiễu phỉ ("Sứ quân đang có lượt đánh phỉ"); còn lượt Phỉ tướng tuần ("Sứ quân đã hết lượt Phỉ tướng tuần này") | "Phỉ tướng", cấp 3 |
| Lượt mỗi tuần | `warlord_weekly` + Hiệu triệu 5 (`warlord_turns`), đếm riêng với Tiễu phỉ (`warlord_started`); Activity gửi còn / tổng, sứ quân thiếu cấp: 0 / 0; Hiệu triệu tạm ngưng khi thiếu lương | 1 (+1) |
| Khi khởi binh | người làm: Notice "Khởi binh Phỉ tướng thành công, vào doanh trại gặp Tiên Phong Trại để xuất trận", Activity; cả sứ quân: Raid (103) loại 1, kênh "X khởi binh đánh Phỉ tướng, cả sứ quân cùng xuất trận"; người khác online: Notice "X khởi binh đánh Phỉ tướng, vào doanh trại gặp Tiên Phong Trại để xuất trận" | |
| Khối lượt (Raid 103, Activity) | cùng định dạng Tiễu phỉ: loại 1, ải 1, quái còn / quái của ải = khí lực còn / tổng, trận tối đa = `warlord_battles`, số ải 0 | |
| Quái | spawn 49005 "Phỉ Tướng" ở M27 ô (11, 20) = (352, 672), cùng làn với chỗ vào (104, 672); hình 102180 (tướng cướp cầm chuỳ gai, hình của Phó Tướng Hắc Sơn); hệ 1; không phải boss: mỗi người đánh bản riêng. Mang cấp người đánh, chỉ số theo cấp như Sơn Tặc; Trận pháp cộng như Tiễu phỉ | cấp 124: HP 15.702 (≈ 2 × Thủ Lĩnh Phỉ 7.851), tấn công 918 (≈ 1,2 × 765), phòng thủ 104 (≈ 1,5 × 69) |
| Quái đúng lượt | trong lượt Phỉ tướng chỉ thách đấu được Phỉ Tướng, trong lượt Tiễu phỉ không thách đấu được Phỉ Tướng: "Quái này không ở ải đang đánh" | |
| Khí lực | chung cả sứ quân, mỗi trận thắng −1 (vé trận như Tiễu phỉ); hết khí lực là hạ được | `warlord_hits` 40 |
| Trận mỗi người | tính lúc thách đấu, ghi ngay; quá thì "Bạn đã đánh đủ N trận trong lượt này" | `warlord_battles` 6 |
| Thời gian | hết giờ thì lượt kết thúc không thưởng | `warlord_minutes` 30 |
| Thưởng mỗi trận | như Tiễu phỉ: EXP × `exp_permille`, Xu theo Vàng, không Xu khóa / đồ, +1 Thanh thế trận thắng; quân công giữa lượt `merit_every` | |
| Hạ được | kênh "Đã hạ Phỉ tướng", "Đánh Phỉ tướng kết thúc: đã hạ Phỉ tướng"; Thanh thế, quân lương; nhật ký "Phỉ tướng: đã hạ, Thanh thế +800, quân lương +8.000 Xu"; mỗi người đã đánh (kể cả thua) `warlord_merit` × (100 + % Hiệu triệu) / 100 quân công, làm tròn; thư "Thưởng Phỉ tướng" của "Hệ Thống": "Sứ quân X đã hạ Phỉ tướng. Phần thưởng của bạn kèm theo thư, quân công +M", quà khoá giao dịch (trừ món admin đặt Không khóa, [items.md](items.md#quà-cấu-hình-khoá-từng-món)), mã thư `clan-warlord:{sứ quân}:{started_at}:{nhân vật}`; không tính mục tiêu tuần 3, không tăng số lượt phá hết | Thanh thế +800, quân lương +8.000, quân công 10, quà 2 Trứng Gà (10003) |
| Hết giờ | kênh "Đánh Phỉ tướng kết thúc: không hạ được Phỉ tướng", nhật ký "Phỉ tướng: không hạ được"; không thưởng, không thư | |
| Khi kết thúc | như Tiễu phỉ: Raid không còn lượt, Notice "Lượt đánh phỉ đã kết thúc, …", sau `return_secs` về Doanh Trại | |

Kiểm dữ liệu (`RaidRules::problems`): `warlord_label` có chữ và khác `start_label`; quái `warlord` có, khác `mob`, `chief`,
có ít nhất một spawn; `warlord_minutes`, `warlord_battles`, `warlord_hits` trong khoảng (khí lực ≤ 100.000);
`warlord_prestige`, `warlord_fund` ≤ trần Xu; quà có vật phẩm và số lượng hợp lệ. Hiệu triệu: `warlord_turns` rỗng hay đủ số
cấp, mỗi số ≤ trần lượt thêm.

## 12 châu

Tranh hùng 12 châu (Công thành) của sứ quân. Game gốc có bảng (`com.g.r.sqb`, lệnh 30, 31, gói `sqa`/`sqb` [Đo gói 327]),
lịch, thuế, quyền lợi từng châu, chữ của `sqc` ([22-su-quan](../../../docs/app/events/22-su-quan.md#12-châu)) [Đo code];
**cách đánh Công thành chưa ai đo** (chưa bắt được gói nào trong giờ Công thành). Bản làm lại cho đánh **PvE**: mỗi sứ quân
khởi binh đánh quái thủ thành ở khu riêng của bản đồ châu lấy điểm [project đặt]. Luật `game_core::clan::siege`, số ở
`[clan_siege]` (+ 12 `[[clan_siege.chau]]`) của `data/world.toml`, sửa lúc chạy bằng khoá `clan_siege`
([admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)); server ở `handlers/clan/siege.rs`.

| | Luật | Số | Nguồn |
|---|---|---|---|
| Lịch | khởi binh `declare_days` (0 = thứ Hai); Công thành ngày `siege_day` từ `start_minute` tới `end_minute` (giờ Việt Nam); tuần bắt đầu thứ Hai 00:00 | thứ Hai–thứ Bảy; Chủ nhật 19:00–21:00 | [Đo code] chuỗi `sqc` |
| Khởi binh | lệnh 30 `u8 châu`: Chủ soái ("Chỉ Chủ soái mới khởi binh được"), không đang giải tán, trong ngày khởi binh ("Hôm nay không khởi binh được, hoặc đã tới giờ Công thành"), tuần trước đã chốt (server tắt qua giờ kết thúc mà chưa chốt: "Đang chốt Công thành tuần trước, thử lại sau ít giây" tới lần kiểm đầu, không xoá điểm tuần trước); đã khởi binh châu khác thì đổi sang châu này (điểm về 0), cùng châu: "Đã khởi binh châu X"; 0 = huỷ ("Chưa khởi binh châu nào" khi chưa khởi binh). Mỗi tuần một châu. Notice "Đã khởi binh châu X. Công thành vào giờ đã hẹn", kênh "X khởi binh châu Y, Công thành vào giờ đã hẹn", nhật ký | | ai được, ba hành động [Đo code `sqc.a`]; câu báo, kiểm ngày [project đặt] |
| Nhiều sứ quân | nhiều sứ quân khởi binh cùng một châu được, mỗi sứ quân đánh khu riêng; không đánh nhau | | [project đặt] |
| Bắt đầu | việc nền (`check_secs`) gửi kênh "Công thành châu X đã bắt đầu, gặp NPC châu để vào" | 5 giây | [project đặt] |
| Vào | NPC châu (mỗi châu một NPC đứng ở bản đồ châu), dòng `enter_label`: sứ quân của người này không đang giải tán ("Sứ quân đang giải tán", như bảng không đếm nó), khởi binh châu này tuần này ("Sứ quân chưa khởi binh châu X") và đang giờ Công thành ("Chưa tới giờ Công thành") → khu Công thành của sứ quân mình (khu 100 trở lên của bản đồ châu: khu có người cùng sứ quân, không thì khu trống đầu tiên; tối đa 156 sứ quân một châu), Notice "Vào Công thành châu X" | "Vào Công thành" | [project đặt] |
| Khu Công thành | không có trong danh sách khu (ZoneList), không đổi khu được: "Đang trong Công thành, không thể đổi khu. Gặp NPC châu chọn "Rời Công thành" để về khu thường"; boss bản đồ / thế giới không ra; chỉ có quái thủ thành (thách đấu quái khác ở đây, kể cả gói tự chế: "Chỉ đánh được quân thủ thành ở Công thành"); khu thường không có quái thủ thành; client ghi "Công thành" thay cho "Khu N" | | câu [Đo code `sqc`]; cách chia khu [project đặt] |
| Rời | dòng `leave_label` → khu thường đầu còn chỗ, Notice "Đã về khu thường"; đăng nhập lại, qua cổng cũng về khu thường | "Rời Công thành" | [project đặt] |
| Quái thủ thành | mỗi châu 8 spawn ở chỗ quái thường của bản đồ châu (6 Lính, 2 Tướng; mã 50000 + châu × 100 + 1…8, hồi 15 giây), mỗi người đánh bản riêng (không phải boss); mang cấp map của châu: chỉ số khai ở `base_level` nhân `(cấp / base_level)^pow` như Tiễu phỉ; không Xu gốc, không rơi đồ, không Xu khóa; EXP × `exp_permille` / 1000 | Lính Thủ Thành 49010 (hình 100660, HP 2.617 / tấn công 510 / phòng thủ 46 ở cấp 124), Tướng Trấn Thành 49011 (hình 101070, 7.851 / 765 / 69); `base_level` 124; pow 1,0398 / 1,3964 / 0,5256; EXP 500‰ | [project đặt] |
| Điểm | thắng Lính `soldier_points`, Tướng `general_points` cho sứ quân và người đánh; Notice "+N điểm Công thành (sứ quân T, bạn M)". Trận thắng sau giờ kết thúc, sau khi huỷ / đổi châu, sau khi rời sứ quân không tính | 1, 3 | [project đặt] |
| Chốt | lúc `end_minute` (hay lần kiểm đầu sau khi server chạy lại): mỗi châu, sứ quân khởi binh có điểm cao nhất (≥ `min_points`) giữ châu một tuần; bằng điểm thì sứ quân đạt số điểm đó trước, rồi mã nhỏ; không ai đủ điểm (hay không ai khởi binh) thì chủ cũ giữ. Kênh "Đã chiếm / Giữ vững / Không chiếm được châu X…", chủ cũ "Châu X đã bị sứ quân Y chiếm", nhật ký; người đã đánh của sứ quân thắng +`win_merit` quân công; người còn ở khu Công thành về khu thường, Notice "Công thành đã kết thúc, về khu thường". Sứ quân đang giải tán vẫn được chốt (đánh dấu đã chốt) nhưng không thắng | `min_points` 1, `win_merit` 10 | [project đặt] |
| Thuế châu | mỗi tuần một lần (lần đầu ngay lúc chốt), mỗi châu đang giữ: `tax_xu + tax_xu_per_level × cấp map` Xu vào quân lương, `tax_prestige` Thanh thế; nhật ký, kênh "Thuế châu X: quân lương +…, Thanh thế +…" | 10.000 + 1.000 × cấp, 1.000 (Bạch Nham: 60.000) | [Đo code `sqc.e`, nhật ký 321] |
| Quà Chủ soái | cùng lúc thuế: thư "Thưởng giữ châu" của Hệ Thống cho Chủ soái, quà khoá giao dịch (trừ món admin đặt Không khóa); mã thư `clan-siege:{sứ quân}:{tuần}:{châu}:{nhân vật}` (gửi lại không thành hai thư), chỉ gửi sau khi sổ đã ghi; sứ quân giải tán xong mà còn thư chờ thì gửi ngay sau khi xoá, không gửi được thì ghi lỗi "MẤT thư thưởng giữ châu" đủ người nhận, châu, tuần để quản trị gửi tay | 1 Trứng Phượng Hoàng (6) | quà [Đo code `sqc.e`]; thư [project đặt] |
| Quyền lợi riêng châu | Xu khóa nhặt được +% (cộng các châu, cộng Lương thảo); đá rơi: dòng bốc đá luyện (mọi món là đá) rơi ít nhất % (lấy châu cao nhất); + lượt Tiễu phỉ, + lượt Phỉ tướng mỗi tuần (Phỉ tướng vẫn cần sứ quân đủ cấp). Có tác dụng ở mọi bản đồ | bảng dưới | số [Đo code `sqc.b/c/d`]; cách cộng, phạm vi [project đặt] |
| Ai được quyền lợi | thành viên đã ở sứ quân `stay_days` ngày và vào trước giờ chốt gần nhất (lúc chiếm / lúc trả thuế tuần), xem dưới | 3 ngày | [Đo code `sqc.e`]; vào trước giờ chốt [project đặt] |
| Tab "12 châu" BXH | mỗi châu một dòng theo thứ tự châu: "Châu: Sứ quân" (mốc lúc chiếm) hay "Châu: chưa có chủ"; giá trị cấp map; dòng của mình là châu đầu tiên sứ quân mình giữ | | 12 dòng, "chưa có chủ" [Đo RK1]; giá trị, chữ có chủ [project đặt] |

| Mã | Châu | Bản đồ | NPC | Cấp map | Riêng châu |
|---:|---|---|---:|---:|---|
| 1 | Hồng Giang | M4 | 131 | 20 | +4% Xu khóa |
| 2 | Cửu Phong | M10 | 132 | 30 | +1 lượt Tiễu phỉ |
| 3 | Lạc Cốc | M5 | 133 | 40 | +4% Xu khóa |
| 4 | Bạch Nham | M8 | 134 | 50 | đá rơi 25% |
| 5 | Phong Nguyên | M13 | 147 | 60 | +6% Xu khóa |
| 6 | Tiên Cốc | M11 | 117 | 70 | đá rơi 30% |
| 7 | Tam Khê | M12 | 136 | 80 | +1 lượt Tiễu phỉ |
| 8 | Huyền Hồ | M14 | 137 | 90 | đá rơi 30% |
| 9 | Nguyệt Đàm | M7 | 138 | 100 | +8% Xu khóa |
| 10 | Tân Trạch | M6 | 139 | 110 | +8% Xu khóa |
| 11 | Lam Lĩnh | M9 | 118 | 120 | +1 lượt Tiễu phỉ, +1 lượt Phỉ tướng |
| 12 | Cổ Phong | M3 | 140 | 130 | đá rơi 35% |

Tên, cấp, riêng châu [Đo code `sqc.b/c/d`]; bản đồ (theo cấp quái của bản đồ) và NPC châu (một NPC có sẵn ở bản đồ đó, thêm
dòng "Vào Công thành" / "Rời Công thành") là [project đặt]: game gốc chưa đo châu ứng với bản đồ nào.

**Ai được quyền lợi, cụ thể** (giữ như vậy có chủ ý, người duyệt 08/12): cần **cả hai** điều kiện. (1) Đã ở sứ quân ít
nhất `stay_days` ngày tính tới lúc dùng (`joined_at + stay_days ≤ bây giờ`), theo câu của game gốc "thành viên ở sứ quân đủ
3 ngày". (2) Vào sứ quân **trước** giờ chốt gần nhất của châu đó (`joined_at ≤ locked_at`; `locked_at` đặt lại mỗi lần
thu thuế tuần, lần đầu lúc chiếm). Người vào sau giờ chốt chờ tới lần thu thuế tuần sau mới được, kể cả khi đã đủ 3 ngày
giữa chừng: chặn kéo người vào sứ quân giữ châu ngay trước khi dùng quyền lợi. Hai điều kiện là của bản làm lại; game gốc
chỉ có câu 3 ngày.

**Đá rơi nhiều châu** (giữ như vậy có chủ ý, người duyệt 08/12): `stone_percent` lấy **châu cao nhất** (`max`), không cộng
(giữ Bạch Nham 25% và Cổ Phong 35% là 35%, không phải 60%): đây là mức sàn của dòng bốc đá (`chance.max(%)`), cộng dồn sẽ
vượt 100% rất nhanh. Xu khóa thì cộng các châu (là % thêm như Lương thảo).

**Ghi** (docs [Ghi và mất kết nối](#ghi-và-mất-kết-nối)): khởi binh đi qua lệnh sứ quân (`write::commit` như mọi lệnh).
Việc nền 12 châu (`Book::siege_tick`) không đổi sổ: tính trên bản sao các sứ quân (chỉ khi có việc: báo bắt đầu, chốt, thuế),
trả `Plan` (sứ quân đổi, dòng kênh), server ghi qua `write::commit` rồi mới đổi sổ, báo kênh, đưa người về khu thường. Dấu đã
chốt (`settled`) và tuần đã thu thuế (`taxed_week`) nằm cùng tài liệu với Thanh thế, quân lương, châu, thư chờ, nên ghi lỗi
(chưa ghi, chưa rõ) thì sổ không đổi và lần kiểm sau tính lại y như cũ; ghi được rồi thì không chốt, không thu lần nữa. Châu có
sứ quân chưa rõ (khởi binh hay đang giữ) chờ tới khi đọc lại được database; sứ quân chưa rõ không được báo, không thu thuế.
Châu còn sứ quân khởi binh chưa chốt tới tuần đến hạn thuế (chốt đang chờ vì sứ quân chưa rõ) chưa thu thuế: chốt xong, người
giữ mới (có thể khác chủ cũ) mới thu, nên một châu một tuần chỉ thu một lần. Châu đã khởi binh mà sau đó bị bỏ khỏi
`[clan_siege]` (world.toml đổi) thì lúc hết giờ chốt luôn, không ai thắng (không thì sứ quân đó bị "đang chốt tuần trước" mãi).
Thư quà còn chờ của sứ quân bị xoá (giải tán xong, quản trị giải tán, hay đọc lại thấy database đã xoá) gửi ngay sau khi xoá
(`write::commit`, `write::resync`); lỗi thì ghi log "MẤT thư thưởng giữ châu" đủ người, châu, tuần, Xu, Thanh thế để quản trị
gửi tay. Tắt 12 châu thì vẫn gửi thư đã thu thuế xong.
Điểm trận thắng (`siege_won`) và bỏ thư đã gửi (`siege_paid`) đổi trong bộ nhớ, việc nền 60 giây ghi (như trận thắng quái).
Quyền lợi giữ châu (mỗi lần nhặt Xu khóa, mỗi trận thắng quái) đọc bảng không khoá ([Binh pháp không khoá](#binh-pháp-không-khoá):
bảng chép thêm châu đang giữ, lúc chốt và lúc vào sứ quân), không lấy khoá sổ.

**Tắt**: bỏ hết `[[clan_siege.chau]]`. Lệnh 30 báo "chưa mở", lệnh 31 trả bảng rỗng (không châu nào), quái thủ thành (`soldier`, `general`) vẫn ẩn ở mọi khu và
không thách đấu được. Có châu thì `soldier`, `general` phải là quái có thật (khác 0): `soldier = 0` không tắt được vì spawn của
Lính cũ sẽ thành quái thường ở khu thường (lỗi dữ liệu).

Kiểm dữ liệu (`siege::problems`): tối đa 32 châu, mã khác 0 không trùng, tên có chữ, bản đồ có và không trùng, không phải
Doanh Trại / ải, NPC đứng ở bản đồ châu, cấp 1–`BASE_LEVEL_MAX`, % ≤ 100, lượt thêm ≤ trần; mỗi châu có spawn của Lính và
Tướng; ngày khởi binh trước ngày Công thành; giờ bắt đầu < kết thúc ≤ 24:00; hai chữ dòng NPC khác nhau; quái thủ thành có,
khác 0, có thật, khác nhau, khác quái Tiễu phỉ; điểm 1–trần; pow 0–3; EXP ≤ 10.000‰; thuế ≤ trần Xu; quà có vật phẩm; `check_secs` 1–60.

Lưu: khối `siege` trong tài liệu JSON của sứ quân (`#[serde(default)]`, không cần migration): tuần và châu khởi binh, điểm,
lúc đạt, điểm từng người, đã báo / đã chốt, châu đang giữ (lúc chiếm, lúc chốt, tuần đã trả thuế), thư quà còn chờ.

### Khác game gốc có chủ ý

- Công thành là PvE (đánh quái thủ thành lấy điểm) trong khu riêng của từng sứ quân; game gốc chưa đo, có thể là đánh nhau.
- Bảng (loại 31) gửi thêm số (cấp, quyền lợi, thuế, quà, điểm) thay cho bảng châu cố định trong client gốc (`sqc.b/c/d`).
- Châu ứng với bản đồ có quái cùng cấp; NPC châu là NPC có sẵn của bản đồ đó.
- Ngoài ngày khởi binh, bảng không có nút; dòng đỏ "Đã chốt danh sách khởi binh tuần này".

### CÒN MỞ

Gói và cách đánh trong giờ Công thành của game gốc; trường `c`, `g` của `sqb`; NPC / bản đồ thật của từng châu; cách cộng
quyền lợi nhiều châu; châu có bị mất khi sứ quân giải tán (bản làm lại: sứ quân đang giải tán không thắng được, châu đang
giữ của sứ quân đã xoá thì thành chưa có chủ).

## Thưởng Bạch Hổ

Mỗi phiên boss thế giới hết (Bạch Hổ; bị tiêu diệt, hay tẩu thoát khi `on_escape`), server thưởng các sứ quân có thành viên
đã đánh (`handlers/clan/boss.rs`, luật `Book::boss_reward`). Game gốc chỉ có tin "Sứ quân … dẫn đầu Bạch Hổ hôm nay" [Đo gói
BH2]; mọi số khác là [project đặt], ở `[clan_rules.boss]` (khoá `clan_rules`, sửa lúc chạy).

| | Luật | Số |
|---|---|---|
| Người được tính | mọi dòng của mọi bậc trong bảng phiên (`boss::Record`), sát thương > 0; `reached_only` thì phải đủ ngưỡng tham gia của bậc mình (như quà tham gia, [boss.md](boss.md)); thành viên tính theo sổ lúc trả | `reached_only` bật |
| Mỗi sứ quân | Thanh thế `prestige` × số người, tối đa `prestige_max`; quân lương `fund` × số người, tối đa `fund_max` (0: không chặn); mỗi người được tính +`merit` quân công (tuần và tổng) | 20 / 400, 1.000 / 20.000 Xu, 3 |
| Dẫn đầu | khi boss bị tiêu diệt: sứ quân tổng sát thương lớn nhất (bằng nhau: nhiều người hơn, rồi mã nhỏ hơn) +`lead_prestige` Thanh thế, nhật ký "Dẫn đầu Bạch Hổ, Thanh thế +200", kênh sứ quân "Sứ quân dẫn đầu Bạch Hổ hôm nay, Thanh thế +200", kênh hệ thống (chỉ khung chat) "Sứ quân X dẫn đầu Bạch Hổ hôm nay" | 200 |
| Báo | nhật ký "Bạch Hổ: N người tham gia, Thanh thế +P, quân lương +F Xu"; kênh sứ quân "Bạch Hổ: N người tham gia, Thanh thế +P, mỗi người quân công +M"; thành viên online nhận lại Mine | |
| Bỏ qua | sứ quân đang giải tán; sứ quân đã thưởng phiên này | |
| Một lần mỗi phiên | `RaidWeek.boss_paid` giữ lúc mở phiên đã thưởng theo spawn (không đặt lại khi sang tuần); ghi lỗi database thì thử lại mỗi `PAYOUT_RETRY_MS` (tối đa 120 lần), gọi lại không thưởng hai lần | |
| Tắt | mọi số 0 (`prestige`, `fund`, `merit`, `lead_prestige`) | |

## Binh pháp không khoá

Trận thắng quái (Luyện binh) và nhặt Xu khóa (Lương thảo) hỏi % Binh pháp của người chơi rất nhiều lần; trước 08/12 mỗi lần
lấy khoá sổ sứ quân, nên phải chờ cả lệnh sứ quân đang ghi database. Nay sổ chép cấp Binh pháp và số tuần thiếu lương của mỗi
thành viên sang một bảng riêng (`clan::sync::TacticView`, `Arc<RwLock>`) mỗi khi sổ đổi thành viên hay tài liệu (`apply`, nạp,
đọc lại database: chỗ duy nhất các thứ đó đổi), server đọc bảng này (`handlers::clan::bonus`) không lấy khoá sổ. `Book::bonus`
chỉ đọc đúng mấy thứ đó nên kết quả không đổi (test so cả hai sau mỗi lần đổi).

## Ghi và mất kết nối

Mọi lần ghi sứ quân (lệnh, Quân nhu, Tiễu phỉ, 12 châu, việc nền, quản trị, thưởng Bạch Hổ) đi qua `handlers/clan/write.rs`. Lỗi kết
nối (`StoreError`) không cho biết PostgreSQL đã ghi transaction hay chưa (mất trả lời của `COMMIT`). Server không đoán:

1. Đọc lại mọi sứ quân trong database ngay (`clan_load`, vẫn giữ khoá sổ) và so (`Book::verdict`) từng tài liệu định ghi:
   database đúng bản định ghi (sứ quân xoá thì đã mất) là **đã ghi**: đổi sổ như ghi được, người làm nhận kết quả như thường
   (Quân nhu: gửi lại cả túi); database đúng bản trong sổ là **chưa ghi**: sổ không đổi, người làm nhận "Lỗi server".
2. Đọc lại được nhưng database là bản thứ ba (không khớp bản nào; vd. nhân vật của một thành viên vừa bị xoá nên
   `clan_load` bỏ thành viên đó): sổ lấy luôn bản trong database cho các sứ quân đó (như bước 4), người làm nhận "Lỗi
   server" (database có thể đã đổi; quản trị: "đã đọc lại database, sổ theo database").
3. Không đọc lại được: các sứ quân đó là **chưa rõ** (`Book::suspect`): việc nền không ghi đè, không xoá chúng; lệnh, việc
   quản trị đổi chúng báo "Sứ quân đang đọc lại dữ liệu, thử lại sau ít phút" (quản trị: "không đọc lại được database").
4. Mỗi lần ghi và mỗi lần việc nền chạy (60 giây), server thử đọc lại; được thì lấy bản trong database cho các sứ quân
   chưa rõ (cả mọi thời gian chờ), gửi lại thẻ, Mine, lịch sử kênh cho thành viên đang online. Đổi chỉ trong bộ nhớ chưa ghi
   của các sứ quân đó (Thanh thế trận thắng gần nhất, dòng chat hệ thống) mất như khi server tắt đột ngột. Lệnh tính trên
   sổ **trước** khi ghi: lệnh đụng sứ quân chưa rõ bị từ chối ("đang đọc lại dữ liệu") ngay cả khi lần ghi này đọc lại
   được, vì lệnh đã tính trên bản cũ; lần sau tính lại trên bản mới (không ghi đè thay đổi đã có trong database).

Kết quả luôn theo database: sổ không bao giờ ghi đè database bằng bản cũ. Thưởng Bạch Hổ chỉ gửi dòng kênh sứ quân và tin
"dẫn đầu" khi biết chắc đã ghi; lần thử lại thấy đã thưởng (`boss_paid`) thì không gửi lại. Test: `MemoryStore` (tính năng
`fail-points`) có `fail_clan_commit` (1 lỗi trước khi ghi, 2 ghi rồi mới lỗi) và `fail_clan_load`.

## Bảng xếp hạng

Tab 1 "Sứ quân" (cột "Cấp"): mọi sứ quân không đang giải tán, xếp cấp giảm, Thanh thế giảm, lúc đạt cấp tăng, mã tăng; một
dòng là `(hạng, mã sứ quân, tên, cấp, lúc đạt cấp)`; dòng của mình là sứ quân của người hỏi (0 khi chưa có). Tab 2 "12 châu":
mỗi châu một dòng ([12 châu](#12-châu)).

## Lưu trữ

`clans (id, name_key UNIQUE, data JSONB, updated_at)`: cả sứ quân (thành viên, đơn, nhật ký, mục tiêu tuần) là một tài liệu
JSON (cả 30 dòng lịch sử kênh); `clan_members (character_id PK, clan_id)`: mỗi nhân vật một sứ quân (khoá chính chặn vào hai nơi), xoá nhân vật thì xoá
dòng; `clan_waits (character_id PK, until_ms)`: thời gian chờ sau khi rời. Server nạp hết lúc khởi động vào sổ trong bộ nhớ
(`Shared::clans`), mọi thay đổi ghi trong **một** transaction cùng tiền của người làm (lập: Ken; góp: Xu), sổ chỉ đổi khi
ghi được. Mã sứ quân mới lấy từ `clan_id_seq` (migration 0053, bắt đầu từ mã lớn nhất + 1): mã đã dùng (kể cả của sứ
quân đã giải tán) không bao giờ cấp lại.

## Chưa có

Phỉ tướng ở M28 của game gốc (bản làm lại đánh ở M27), lệnh 24 của game gốc, Công thành kiểu game gốc (bản làm lại đánh
PvE), lọc từ cấm ở kênh Thế giới và tên nhân vật (bộ lọc dùng lại được). Phần hình của Uy danh (cờ viền vàng, danh hiệu
Danh tướng) là việc của client.

Giới hạn của bản hiện tại:

- Thanh thế, mục tiêu tuần từ trận thắng và cấp, tên mới lúc vào game chỉ đổi sổ trong bộ nhớ; việc nền ghi mỗi 60 giây
  (`handlers::clan::SWEEP_EVERY`), nên server tắt đột ngột mất tối đa 60 giây Thanh thế.
- Lịch sử kênh sứ quân, điểm năng động cũng chỉ đổi sổ trong bộ nhớ, ghi theo việc nền 60 giây: server tắt đột ngột mất tối đa
  60 giây lời chat trong lịch sử.
- Lời mời chỉ giữ trong bộ nhớ (mất khi server khởi động lại).
- Doanh trại chia khu bằng khu của M26: tối đa 100 sứ quân có người ở doanh trại cùng lúc; Sơn Trại M27 cũng vậy.
- 12 châu: điểm Công thành chỉ đổi sổ trong bộ nhớ, việc nền 60 giây ghi (server tắt đột ngột mất tối đa 60 giây điểm); khởi
  binh, chốt, thuế ghi ngay.
- Tiễu phỉ: thách đấu, trận thắng, quân công giữa lượt chỉ đổi sổ trong bộ nhớ, việc nền 60 giây ghi; server tắt giữa lượt thì
  lượt vẫn còn trong tài liệu sứ quân và hết giờ như thường sau khi khởi động lại.
- Chưa đo trên máy: chat kênh 3 có hiện bong bóng trên đầu không, vị trí các hộp thoại, Nhật ký giờ tuyệt đối hay tương đối.
