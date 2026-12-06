# Sứ quân

Luật thuần ở `crates/core/src/clan/`; lưu ở `crates/storage` (`ClanStore`, migration 0051); sổ sứ quân lúc chạy, lệnh,
việc nền ở `crates/server/src/handlers/clan.rs`, gói ở `crates/server/src/packets/clan.rs`; test TCP `tests/clan_tcp.rs`.

Mẫu là game gốc 1.2.0: gói `c2s/1265` / `s2c/1265` (lệnh và trả lời), `c2s/1266` / `s2c/1266` (kênh sứ quân), `s2c/1267`
(thẻ trên đầu), đọc từ binary và gói bắt được ở [22-su-quan](../../../docs/app/events/22-su-quan.md). Giao thức dưới đây là
của project: giữ **số lệnh** của game gốc, đổi kiểu số cho hợp giao thức chung (mã nhân vật `u64`, chuỗi `u16`).

Nhãn nguồn: **[Đo code]** đọc trong binary 1.2.0, **[Đo gói]** từ gói bắt được, **[Đo ảnh]** đo trên ảnh, **[project đặt]**
số tự đặt vì client gốc không có (luật nằm ở server gốc): cần người dùng duyệt.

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
| Số Quân sư, Thống lĩnh tối đa | 2 Quân sư, 4 Thống lĩnh | [project đặt] |
| Phong Tinh binh | Server tự làm lúc sang tuần: Quân sĩ có quân công tuần vừa qua ≥ 30 lên Tinh binh, Tinh binh dưới 30 về Quân sĩ. Nhật ký "X được phong Tinh binh", "X trở lại làm Quân sĩ" | câu [Đo gói 321]; mốc 30: [project đặt] |

## Số và luật

| Luật | Giá trị | Nguồn |
|---|---|---|
| Lập sứ quân | 500 Lượng, nhân vật cấp ≥ 30, chưa ở sứ quân nào, hết thời gian chờ | [Đo code + gói] `sqm.e/f` |
| Cờ | 8 cờ (0–7) | [Đo gói] `sqm.d` |
| Tên | 4–14 ký tự; chữ (kể cả có dấu), số, một dấu cách giữa hai từ; không trùng (không phân biệt hoa thường) | độ dài và câu [Đo code] `sqm.k/l`, `sqt`; bộ lọc ký tự [project đặt] (`sqt.a` chưa chạy được) |
| Quân số tối đa | 20 + 5 × (cấp − 1): cấp 1 20, cấp 3 30, cấp 5 40, cấp 10 65 | cấp 5 = 40 [Đo gói 307]; cấp 3 = 30 [Đo ảnh p13]; công thức [project đặt] |
| Cấp tối đa | 10 | Uy danh mở ở cấp 10 [Đo gói doanh 168]; [project đặt] |
| Lên cấp | Cần đủ Thanh thế (không tiêu), tiêu Quân lương | câu hộp y39 [Đo code] |
| Thanh thế cần lên cấp kế | 1→2 1.000; 2→3 4.000; 3→4 9.500; 4→5 18.000; 5→6 29.500; 6→7 45.000; 7→8 65.000; 8→9 90.000; 9→10 120.000 | 5→6 [Đo gói 307]; 3→4 [Đo ảnh p13]; còn lại [project đặt] |
| Quân lương tiêu khi lên | lên 2: 50.000; lên 3: 100.000; lên 4: 150.000; lên 5: 250.000; lên 6: 350.000; lên 7: 500.000; lên 8: 700.000; lên 9: 1.000.000; lên 10: 1.500.000 | lên 3–5 [Đo gói 321]; lên 6 [Đo gói 307]; còn lại [project đặt] |
| Duy trì mỗi tuần | cấp 1 miễn phí; từ cấp 2: 5.000 × cấp Xu quân lương | cấp 5 = 25.000 [Đo gói 307]; 15.000 [Đo gói 321, Đo ảnh p13 cấp 3]; công thức [project đặt] |
| Thiếu lương | Lúc sang tuần quân lương < phí duy trì: không trừ, "tuần thiếu lương" + 1; trả được thì về 0 | chữ "Thiếu lương s tuần" [Đo code]; cách trừ [project đặt] |
| Góp | tối thiểu 1.000 Xu mỗi lần; mỗi 200 Xu = 1 quân công, tối đa 50 quân công mỗi tuần từ góp (góp thêm vẫn vào quân lương); không hoàn | [Đo code + gói] `sqm.h/i/j`, hộp x37 |
| Cáo thị | tối đa 150 ký tự; thành viên online nhận chat hệ thống "Sứ quân có cáo thị mới" | [Đo code] `sqm.m`; câu chat [Đo gói 295] |
| Cách nhận người | 0 Tự duyệt (đủ cấp là vào), 1 Xét duyệt, 2 Đóng (chỉ vào bằng lời mời); cấp tối thiểu 10–300 | [Đo code] `sqbv` |
| Đơn xin | hết hạn sau 48 giờ; mỗi người tối đa 5 đơn đang chờ; mỗi sứ quân tối đa 50 đơn | 48 giờ [Đo code]; 5 và 50 [project đặt] |
| Lời mời | người được mời phải online, chưa ở sứ quân; tự huỷ sau 60 giây | "Người được mời phải đang online." [Đo code]; 60 giây [project đặt] |
| Rời | chờ 24 giờ mới vào được sứ quân khác; quân lương đã góp không hoàn | [Đo code] hộp Rời |
| Bị trục xuất | không phải chờ | [project đặt] |
| Nhường Chủ soái | người nhận đã ở sứ quân ≥ 3 ngày; Chủ soái cũ thành Quân sĩ | 3 ngày [Đo code]; chức cũ [project đặt] |
| Giải tán | 24 giờ sau lệnh; Chủ soái huỷ được trong lúc chờ; xong thì mọi thành viên không phải chờ | 24 giờ [Đo code]; không chờ [project đặt] |
| Tuần | bắt đầu thứ Hai 00:00 giờ Việt Nam | [project đặt] |
| Thanh thế từ đánh quái | mỗi trận thắng quái của một thành viên +1 Thanh thế, tối đa 100 mỗi người mỗi tuần | [project đặt]: nguồn của game gốc (Bạch Hổ, Tiễu phỉ, Phỉ tướng, 12 châu) chưa có |
| Mục tiêu tuần | 1 mục "Thắng trận đánh quái": cả sứ quân thắng 500 trận trong tuần thì +300 Thanh thế (một lần mỗi tuần) | tên mục [Đo code] `sqac.b`; số [project đặt] |
| Nhật ký | giữ 100 dòng mới nhất | 100 dòng [Đo gói 321] |
| Chat sứ quân | như kênh Thế giới: làm sạch, 120 ký tự, cùng giới hạn tần suất; không lưu lịch sử | [project đặt] |
| Trong trận | mọi lệnh dùng được | [project đặt] |

## Giao thức

Opcode `c2s` 250 `Clan`, `s2c` 250 `Clan` và 251 `ClanTags` (giao thức 9). Chat sứ quân dùng `Chat` (`c2s` 50 /
`s2c` 55) với kênh **3**. Mọi lời từ chối và báo thành công là `Notice` (13).

### c2s 250 Clan: `u8 lệnh` + trường

| Lệnh | Trường | Việc | Server trả |
|---|---|---|---|
| 0 | — | Sứ quân của mình (mở bảng, tab Tổng quan) | Mine |
| 1 | `str tìm, u16 trang (từ 1)` | Danh sách sứ quân (tìm theo tên chứa chữ, không phân biệt hoa thường) | List |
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
| 23 | — | Hoạt động (mục tiêu tuần) | Activity |

### s2c 250 Clan: `u8 loại` + thân

| Loại | Tên | Thân |
|---|---|---|
| 0 | Mine | `u8 có`. 0: `u64 vào lại được lúc (ms, 0 = ngay), u8 n, n × u32 mã sứ quân đang xin`. 1: `u32 mã, str tên, u8 cờ, u8 cấp, u64 Thanh thế, u64 Thanh thế cần lên cấp (0 = cấp tối đa), u64 Quân lương, u64 Quân lương tiêu khi lên cấp (0 = cấp tối đa), u8 quân số, u8 tối đa, u32 duy trì mỗi tuần (0 = miễn phí), u8 tuần thiếu lương, u64 giải tán lúc (ms, 0 = không), str cáo thị, u8 cách nhận, u16 cấp tối thiểu, u64 mã Chủ soái, str tên Chủ soái, u8 chức của mình, u64 vào lúc, u32 quân công tuần, u64 quân công tổng, u8 quân công từ góp tuần này, u8 quân công từ góp tối đa, u16 số đơn đang chờ` (như `sqad`) |
| 1 | List | `u16 trang, u16 tổng trang (≥ 1), u8 n, n × {u32 mã, str tên, u8 cờ, u8 cấp, u8 quân số, u8 tối đa, u8 cách nhận, u16 cấp tối thiểu, str Chủ soái, u8 đã xin}` (như `sqp`); 10 dòng mỗi trang, xếp cấp giảm, Thanh thế giảm, mã tăng |
| 6 | Applications | `u8 n, n × {u64 mã, str tên, u16 cấp, u64 lúc xin}` (như `sqw`), mới nhất trước |
| 11 | Members | `u8 n, n × {u64 mã, str tên, u16 cấp, u8 chức, u32 quân công tuần, u64 quân công tổng, u8 online, u64 vào lúc}` (như `sqs`); xếp chức giảm, quân công tuần giảm, tên |
| 22 | Logs | `u8 n, n × {u64 lúc, str nội dung}` (như `sqr`), mới nhất trước; câu server dịch sẵn |
| 23 | Activity | `u8 n, n × {u8 mã mục tiêu, u64 tiến độ, u64 mục tiêu, u64 bạn góp}` (như `sqh`) |
| 100 | Config | `u8 số cờ, u32 phí Lượng, u16 cấp cần để lập, u32 Xu góp tối thiểu, u32 Xu mỗi quân công, u8 quân công góp tối đa mỗi tuần, u8 tên ngắn nhất, u8 tên dài nhất, u16 cáo thị dài nhất, u16 cấp tối thiểu nhỏ nhất, u16 cấp tối thiểu lớn nhất` (như `sqm`), gửi lúc vào game ngay sau Durability (client xin Mine khi nhận) |
| 102 | Invite | `u32 mã sứ quân, str tên, u8 cờ, u8 cấp, u8 quân số, u8 tối đa, str người mời, u16 giây còn lại` (như `sqo`) |

### s2c 251 ClanTags

`u16 n, n × {u64 mã nhân vật, u32 mã sứ quân (0 = không có), str tên sứ quân, u8 cờ, u8 chức}` (như `s2c/1267`). Server
gửi:

- cho người vừa vào bản đồ / khu: thẻ của chính mình và của mọi người cùng khu có sứ quân, ngay sau Players;
- cho người cùng khu: thẻ của người vừa vào (khi có sứ quân);
- cho người cùng khu và chính người đó khi thẻ đổi (vào, rời, đổi chức, giải tán): mã sứ quân 0 là bỏ thẻ.

### Chat sứ quân

`c2s` Chat `u8 3, str chữ`; chưa ở sứ quân thì Notice "Bạn chưa ở sứ quân nào". Thành viên đang online nhận `s2c` Chat kênh
3 (mã, tên người gửi). Dòng hệ thống của sứ quân (vào, rời, lên cấp, cáo thị, góp) là Chat kênh 3 với mã 0, tên rỗng.

## Bảng xếp hạng

Tab 1 "Sứ quân" (cột "Cấp"): mọi sứ quân không đang giải tán, xếp cấp giảm, Thanh thế giảm, lúc đạt cấp tăng, mã tăng; một
dòng là `(hạng, mã sứ quân, tên, cấp, lúc đạt cấp)`; dòng của mình là sứ quân của người hỏi (0 khi chưa có). Tab 2 "12 châu"
vẫn rỗng.

## Lưu trữ

`clans (id, name_key UNIQUE, data JSONB, updated_at)`: cả sứ quân (thành viên, đơn, nhật ký, mục tiêu tuần) là một tài liệu
JSON; `clan_members (character_id PK, clan_id)`: mỗi nhân vật một sứ quân (khoá chính chặn vào hai nơi), xoá nhân vật thì xoá
dòng; `clan_waits (character_id PK, until_ms)`: thời gian chờ sau khi rời. Server nạp hết lúc khởi động vào sổ trong bộ nhớ
(`Shared::clans`), mọi thay đổi ghi trong **một** transaction cùng tiền của người làm (lập: Lượng; góp: Xu), sổ chỉ đổi khi
ghi được.

## Chưa có

Doanh Trại M26 và Hậu cần (Binh pháp, Quân nhu), Tiễu phỉ, Phỉ tướng, Tranh hùng 12 châu, xem chi tiết một sứ quân (lệnh 2),
lịch sử chat sứ quân khi mở lại game, mục tiêu tuần 2 và 3, thưởng sứ quân ở Bạch Hổ.

Giới hạn của bản hiện tại:

- Thanh thế, mục tiêu tuần từ trận thắng và cấp, tên mới lúc vào game chỉ đổi sổ trong bộ nhớ; việc nền ghi mỗi 60 giây
  (`handlers::clan::SWEEP_EVERY`), nên server tắt đột ngột mất tối đa 60 giây Thanh thế.
- Mã sứ quân mới là mã lớn nhất trong sổ + 1: chỉ đúng khi một server ghi vào database (như hiện nay).
- Lời mời chỉ giữ trong bộ nhớ (mất khi server khởi động lại).
- Trang quản trị vẫn coi tab Sứ quân của BXH là rỗng (`ranking::Source::Empty`); chưa có màn quản trị sứ quân.
- Chưa đo trên máy: chat kênh 3 có hiện bong bóng trên đầu không, vị trí các hộp thoại, Nhật ký giờ tuyệt đối hay tương đối.
