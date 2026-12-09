# Bảng xếp hạng

Luật thuần ở `crates/core/src/ranking/`, lưu trữ ở `crates/storage/src/ranking.rs`, `memory/ranking.rs`, `postgres/ranking.rs` (migration 0016, 0058), gói ở `crates/server/src/handlers/ranking.rs` và `crates/server/src/packets/ranking/` (gói 130–131). Test TCP: `tests/ranking_tcp.rs`.

Mẫu là Bảng xếp hạng của game gốc: gói `c2s/1254`, `s2c/1254` ([11-panels](../../../docs/app/events/11-panels.md#s2c-1254), lượt bắt U1 30/10, bot 0.0.7 20/11, RK1 23/11), cửa sổ `com.g.e.sqfr` ([hud-windows](../../../docs/app/hud-windows.md#bxh-bảng-xếp-hạng)).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Mở bảng | `c2s/1254 00` → danh sách tab rồi danh sách tab 0 [Đo U1, RK1] | RankingOpen → RankingTabs rồi RankingList tab 0 |
| Đổi tab | `c2s/1254 01 <tab>`, cả 7 tab có dữ liệu [Đo RK1] | RankingTab `u8 tab` → RankingList |
| Tab | 0 Cao thủ (cột "Cấp độ"), 1 Sứ quân ("Cấp"), 2 12 châu ("Cấp"), 3 Cường hoá ("Tổng cấp"), 4 Hỏa, 5 Lôi, 6 Thủy ("Cấp độ") [Đo 0.0.7, RK1] | như vậy, cùng tên, cùng mã; thêm tab **11 Danh vọng** (cột "Danh vọng") sau Thủy [project đặt], xem [Tab Danh vọng](#tab-danh-vọng) |
| Cao thủ | Xếp theo cấp; 100 dòng [Đo RK1] | mọi nhân vật, xếp theo cấp |
| Hỏa, Lôi, Thủy | Top cấp độ của từng hệ [Đo RK1] | chỉ nhân vật của hệ đó (1 Hỏa, 2 Lôi, 4 Thủy), xếp theo cấp; người hỏi khác hệ thì "chưa có tên" |
| Cường hoá | Xếp theo tổng cấp nâng cấp của đồ ("Tổng cấp") [Đo RK1] | tổng cấp cường hoá (`plus`) của mọi món **đang mặc**, kể cả món hỏng [Suy luận: đồ trong túi không tính]. Nhân vật tổng 0 không có tên trong tab [Đoán] |
| Sứ quân, 12 châu | Sứ quân: danh sách sứ quân theo cấp; 12 châu: 12 dòng, mỗi châu một dòng ("Hồng Giang: chưa có chủ"), không có mốc [Đo RK1] | Sứ quân (06/12): mọi sứ quân không đang giải tán, xếp cấp, Thanh thế, lúc đạt cấp, mã; dòng là sứ quân (mã sứ quân, tên, cấp, lúc đạt cấp), dòng của mình là sứ quân của người hỏi, đọc mới mỗi lần ([Sứ quân](clan.md#bảng-xếp-hạng)). 12 châu (giao thức 13): 12 dòng như gốc, "Châu: Sứ quân" hay "Châu: chưa có chủ", giá trị cấp map của châu, mốc lúc chiếm; dòng của mình là châu đầu tiên sứ quân mình giữ ([12 châu](clan.md#12-châu)) |
| Số dòng | 100 [Đo U1] | 100 (`ranking::TOP`) |
| Hạng của mình | Hạng trên cả server, kể cả ngoài 100 (hạng 1094, cấp 4) [Đo U1]; chưa có: `-1` (Sứ quân `ffffffff`), client hiện "Bạn chưa có tên trong bảng" [Đo] | hạng trên cả server; chưa có tên: hạng **0**, giá trị 0, mốc 0 (bản làm lại dùng 0 như BossBoard) |
| Hoà điểm | Mỗi dòng có mốc "Đạt lúc" (i64 ms) từ 0.0.7; có lẽ là lúc đạt cấp, dùng để xếp người cùng cấp [Suy luận 11-panels] | giá trị lớn trước; bằng nhau thì **đạt trước xếp trên**; vẫn bằng (cùng ms) thì mã nhân vật nhỏ (tạo trước) trước, để thứ tự không đổi giữa hai lần hỏi [Đoán: game gốc chưa đo] |
| "Đạt lúc" (cấp) | [Suy luận] lúc đạt cấp hiện tại | lúc cấp đổi lần cuối; nhân vật mới: lúc tạo; nhân vật có trước migration 0016: lúc tạo (không biết lúc lên cấp) |
| "Đạt lúc" (Cường hoá) | [Chưa rõ] | lúc tổng cấp cường hoá đồ đang mặc **đổi** lần cuối (nâng cấp món đang mặc, mặc, cởi, đổi món) [Đoán]; đổi đồ mà tổng không đổi thì giữ mốc cũ |
| Tab Đấu Trường | 7 "Đấu 30+", 8 "Đấu 51+", 9 "Đấu 101+", 10 "Đấu 151+" (cột "Điểm") chỉ mở từ Lôi Đài Quan [Đo DT5] | RankingTab 7–10 đọc bảng điểm tuần của Đấu Trường; dòng giữ theo (tuần, bậc) trong `CACHE_TTL` (30 giây), cất tuần mới thì bỏ tuần khác, trận vừa ghi điểm (`settle`) bỏ dòng của bậc đó; dòng của mình ở cuối bảng cũng lấy từ bản đã giữ (hạng trong ArenaStatus thì đếm thẳng database). RankingOpen vẫn chỉ tab chung (0–6 và 11 Danh vọng). Xem [arena.md](arena.md#đấu-trường-xếp-hạng) |
| Tab Danh vọng | Client 1.2.0 có chuỗi "Xếp hạng Danh vọng" (`com.mh.sqcu`) [Code]; chỗ hiện, mã tab, tên cột, cách xếp chưa đo | tab 11 của BXH chung [project đặt]: nhân vật có danh vọng từ 1, xếp theo danh vọng, xem [Tab Danh vọng](#tab-danh-vọng) |
| Tab lạ | `s2c/1256` "Không thể thực hiện" [Đo 20/11] | Notice "Không thể thực hiện" (mã 12 trở lên; 7–10 khi Đấu Trường xếp hạng tắt) |
| Đang trong trận | [Chưa rõ] | xem được (chỉ đọc, như BossBoard, MailList) [Suy luận] |
| Tốn gì | Không [Đo: bot đọc ở map nào cũng được] | không; ở bản đồ nào cũng được |

## Tab Danh vọng

Game gốc chỉ cho một dấu vết: chuỗi "Xếp hạng Danh vọng" trong `com.mh.sqcu` của client 1.2.0 [Code]. Chưa lượt bắt gói nào có tab này, `docs/app/` không có số đo nào về chỗ hiện, mã tab hay cách xếp, nên **mọi luật dưới đây là [project đặt]** (09/12/2026).

| Luật | Server [project đặt] |
|---|---|
| Ở đâu | Tab thứ 8 của BXH chung (nút cúp), sau Thủy; có trong RankingTabs của RankingOpen. Không nằm trong BXH Đấu Trường của Lôi Đài Quan |
| Mã tab | **11** (`ranking::FAME`): 7–10 đã là bốn tab Đấu Trường, mã 0–10 giữ nguyên |
| Tên, tên cột | "Danh vọng", "Danh vọng" (`ranking.tab.fame`, `ranking.column.fame`) |
| Ai có tên | Nhân vật có danh vọng từ 1 (`characters.fame`, [arena.md](arena.md#danh-vọng)); danh vọng 0 thì không có tên, hạng của mình 0 ("Bạn chưa có tên trong bảng"), như tab Cường hoá |
| Xếp | Danh vọng lớn trước; bằng nhau thì **đạt trước xếp trên** (`fame_reached_at`); vẫn bằng thì mã nhân vật nhỏ trước: cùng luật hoà điểm với các tab khác |
| "Đạt lúc" | Lúc danh vọng **đổi** lần cuối, bất kể tăng hay giảm (thư thưởng Đấu Trường cộng, admin sửa). Sửa nhân vật mà danh vọng giữ nguyên thì mốc giữ nguyên. Nhân vật có danh vọng từ trước migration 0058 giữ mốc 0 (không biết lúc đạt): cùng danh vọng thì đứng trước người có mốc, rồi theo mã; client không hiện dòng "Đạt lúc" khi mốc 0 |
| Số dòng, hạng của mình | Top 100; hạng của mình trên cả server, kể cả ngoài 100 |
| Bộ nhớ đệm | Như tab Cao thủ: top 100 giữ 30 giây, dòng của mình đọc mới mỗi lần |
| Chạm dòng | Như các tab người chơi khác (client): popup "Xem thông tin", "Kết bạn" |
| Danh vọng về 0 | Mất tên trong tab (chỉ admin đặt được 0; game chưa có gì trừ danh vọng) |

Không có gói mới, không đổi dạng gói nào, không tăng số giao thức: tab đi trong danh sách của RankingTabs (số tab `u8` thành 8, thêm một dòng `0b, "Danh vọng", "Danh vọng"` ở cuối; 7 dòng đầu y nguyên từng byte, `packets::snapshots::ranking_packets`), bảng là RankingList như mọi tab. Vector `s2c RankingTabs` của `tests/vectors/protocol.txt` giữ mẫu 7 tab của game gốc; `s2c RankingTabs(fame)` là đúng gói 8 tab server gửi, test C# đọc cả hai.

**Client giao thức 13 (v0.1.116, chưa biết tab này)** vẫn chạy đúng, đã chạy mã client đó với danh sách 8 tab (09/12): lần mở BXH đầu của phiên chỉ có 7 tab (hàng tab dựng từ tab của client trước khi RankingTabs tới), từ lần mở sau có tab "Danh vọng" với tên và tên cột của server, số nhóm nghìn, hạng 0 hiện "Bạn chưa có tên trong bảng"; BXH Đấu Trường không đổi. Client mới dựng lại hàng tab ngay khi RankingTabs tới nên thấy tab từ lần mở đầu.

## Bộ nhớ đệm

Top 100 mỗi tab giữ **30 giây** trong `Shared` (`handlers/ranking.rs`, `CACHE_TTL`; test đổi bằng `Shared::with_ranking_ttl`) rồi mới đọc lại database, nên client bấm tab liên tục không quét bảng nhân vật mỗi lần [Đoán: game gốc làm mới bao lâu chưa đo; app bot đọc lại sau 5 phút]. **Hạng của chính người hỏi luôn đọc mới** (một phép đếm theo index), nên vừa lên cấp là dòng ghim ở cuối đúng ngay; dòng của người đó trong top 100 có thể còn số cũ tới 30 giây. Ngoài ra vẫn có giới hạn tần suất gói chung ([Giới hạn](limits.md)).

## Lưu trữ

Migration 0016 thêm vào `characters`: `level_reached_at` (ms), `equip_plus` (tổng cấp cường hoá đồ đang mặc, chép từ `equipment`), `plus_reached_at` (ms), và ba index theo đúng thứ tự xếp: `(level DESC, level_reached_at, id)`, `(element, level DESC, level_reached_at, id)`, `(equip_plus DESC, plus_reached_at, id) WHERE equip_plus > 0`.

Migration 0058 (tab Danh vọng) thêm `fame_reached_at BIGINT NOT NULL DEFAULT 0` (ms) và index `characters_rank_fame (fame DESC, fame_reached_at, id) WHERE fame > 0`. Giá trị là cột `fame` có sẵn (migration 0057); nhân vật đang có danh vọng giữ mốc 0.

Mốc do `update_player` ghi, trong cùng transaction (`postgres/ranking.rs::stamp`): cấp đổi thì `level_reached_at = now`; đồ đang mặc đổi và tổng cấp cường hoá đổi thì `equip_plus`, `plus_reached_at`; danh vọng đổi thì `fame_reached_at = now`. Mọi đường lên cấp (trận, nhiệm vụ, quà), đổi đồ và đổi danh vọng (thư thưởng Đấu Trường `handlers/arena/ranked.rs::grant_fame`, admin `PATCH /players/{id}`) đều đi qua `update_player`, nên không cần sửa luật trong `core`; ngoài `update_player` không có câu SQL nào ghi cột `fame`. Đồng hồ là giờ máy server (`inventory::now_ms`); nhân vật mới lấy giờ PostgreSQL (`DEFAULT` của cột).

Top 100: một `SELECT … ORDER BY giá trị DESC, đạt lúc, id LIMIT 100` theo index của tab. Hạng của mình: `1 +` số nhân vật có giá trị lớn hơn `+` số nhân vật cùng giá trị mà `(đạt lúc, id)` nhỏ hơn, hai phép đếm theo index. `MemoryStore` giữ cùng các mốc (`memory/ranking.rs`) và xếp bằng `game_core::ranking::{top, mine}`: cùng luật, cùng kết quả (cùng kịch bản chạy trên cả hai trong `tests/ranking_tcp.rs`, kể cả tab Danh vọng; danh vọng từ thư thưởng tuần vào bảng: `tests/arena_ranked_tcp.rs`).

## Khác gói gốc

Giao thức riêng của project nhưng giữ đủ thông tin của `s2c/1254`: danh sách tab (mã, tên, tên cột); mỗi dòng hạng, mã, tên, giá trị, mốc; dòng của mình hạng, giá trị, mốc. Mốc đặt cạnh từng dòng thay vì một mảng `i64` riêng sau dòng của mình như 0.0.7. Bỏ trường `i32 0` giữa tên và cấp, và byte cuối của danh sách tab [Chưa rõ nghĩa ở game gốc]. Mã nhân vật `u64` như các gói khác.

## Client

Bản Unity (`games/Assets/Games/Core/Ranking/RemoteRanking.cs`) gửi RankingOpen khi mở cửa sổ BXH (đang ở tab khác 0 thì gửi thêm RankingTab của tab đó) và RankingTab khi bấm tab; tab đã tải giữ tới khi đăng xuất để mở lại hiện ngay trong lúc chờ số mới. Hạng 0 hiện "Bạn chưa có tên trong bảng". Vector byte: `ranking_vectors` trong `packets/vectors.rs`.

Danh sách tab là của server: cửa sổ mở bằng 7 tab của client (`RankingState.DefaultTabs`), RankingTabs tới mà khác hàng tab đang vẽ thì cửa sổ dựng lại hàng tab (`RankingWindow`), nên tab server thêm (11 "Danh vọng") hiện ngay lần mở đầu, không cần sửa client cho từng tab mới. Tab Đấu Trường là mã 7–10 (`RemoteRanking.IsArenaTab`); mã 11 trở lên thuộc BXH chung. Cột số của mọi tab nhóm nghìn bằng "." (`ArenaTab.Group`). Test: `Tests/EditMode/Ranking/HudRankingTests.cs`.

## Chưa có

Danh hiệu hay quà theo hạng; đo trên game gốc mốc "Đạt lúc" của tab Cường hoá, cách xếp khi cùng mốc, người tổng cấp 0 có trong tab Cường hoá không, bảng làm mới bao lâu; đo trên game gốc "Xếp hạng Danh vọng" (`com.mh.sqcu`) hiện ở đâu, mã tab, tên cột, cách xếp (bản làm lại tự đặt cả bốn).
