# Đấu Trường và Khiêu chiến

Luật thuần ở `crates/core/src/arena/` (`[arena]` của world.toml, vào/ra, kiểm lời mời, chờ mời lại, ai đi trước; xếp hạng ở
`arena/ranked/`), sát thương
người đánh người ở `crates/core/src/battle/pvp.rs`, gói ở `crates/server/src/packets/arena.rs`, nối với kết nối ở
`crates/server/src/handlers/arena/`. Client Unity: `games/Assets/Games/Core/Arena/` (gói, `RemoteDuel`, `RemoteArenaRanked`,
luật chữ của tab "Đấu" `ArenaTab`), trận qua `RemoteBattleSession` (gói DuelStart, và WatchStart khi xem), hai hộp ở
`Runtime/UI/Screens/World/Hud/Windows/DuelInvite.cs`, cửa sổ "Trận đang diễn ra" ở `Hud/Windows/ArenaMatches.cs`, tab "Đấu" của bảng
nhiệm vụ ở `Hud/HudQuest.cs` + `Hud/HudQuestArena.cs`, nối gói ở `World/WorldScreen.Arena.cs` ([Client
Unity](#client-unity-xếp-hạng)).

Số đo của game gốc: [20-dau-truong](../../../docs/app/events/20-dau-truong.md) (phiên **DT1** vào/ra và NPC, **DT2** trận khiêu
chiến, **DT3** lời mời lạ, hết hạn, chờ mời lại, **CS1** và **PK1** sát thương, **DT5** 6 trận xếp hạng, BXH, đóng phiên, thư
thưởng ngày; mục "Khiêu chiến tự do" có trong bản của nhánh chính, 04/12). Nhãn: **[Đo]** đo trên game gốc, **[Code]** đọc từ binary client 1.2.0, **[Suy luận]**, **[Chưa đo]** / **[Chưa đo
đủ]**; "project đặt" là luật riêng của server này.

Có từ đợt 2 (07/12): [Cửa hàng Lôi Đài](#cửa-hàng-lôi-đài), [Thưởng tuần](#thưởng-tuần); từ đợt 3 (08/12, giao thức 13):
[Danh hiệu](#danh-hiệu) (Dũng Sĩ Lôi Đài 726, thẻ 7 ngày của thưởng tuần), [Danh vọng](#danh-vọng). Kế hoạch:
[arena-ranked-plan](../../../docs/remake/arena-ranked-plan.md).

## Map và NPC

| Luật | Game gốc | Server |
|---|---|---|
| Map | M29 "Đấu Trường" 2048 × 704, tileset 17, nền 10019 và 10055, không cổng, không quái [Đo DT1] | `data/maps/M29.bin` (bản ghi `s2c/11` đã ở dạng CLMP), `[[map]] 29` trong khối viết tay của world.toml |
| Vào | Vệ Binh Lê Dũng (111, M1): "Ngươi muốn về doanh trại của sứ quân hay vào Đấu Trường?" [Vào doanh trại, Vào Đấu Trường, Đóng]; vào không mất phí [Đo DT1] | dòng `enter_label` của `enter_npc` (bỏ "Vào doanh trại"); tới `enter_x`, `enter_y` = (392, 544): chỗ sinh của `s2c/11` (384, 512) cộng (8, 32) như khi qua Bản đồ thế giới [Suy luận] |
| Cấp để vào | `s2c/1274` ghi cấp 30 cho map M29 [Đo], chưa thử vào bằng NPC khi dưới 30 [Chưa đo] | không chặn |
| Ra | Người Dẫn Đường (170): "Ngươi muốn rời Đấu Trường?" [Rời Đấu Trường, Đóng], về M1 cạnh Vệ Binh [Đo DT1] | về `leave_map` 1 ở (1183, 704): chân Vệ Binh [Chưa đo đúng điểm] |
| Lôi Đài Quan (168) | 6 dòng, "Luật và Thưởng" mở menu con [Luật, Thưởng, Đóng], mỗi dòng trả một đoạn chữ dài [Đo DT1] | Luật và Thưởng: NpcSay đúng chữ đo (`rules_text`, `reward_text`) với nút OK; "Danh sách trận đấu" (`matches_label`): NpcClose rồi WatchList mở cửa sổ ([Xem trận](#xem-trận)); bốn dòng đầu: [Đấu Trường xếp hạng](#đấu-trường-xếp-hạng) |
| Thương nhân Lôi Đài (169) | [Cửa hàng Lôi Đài, Đóng] | dòng 0 mở Cửa hàng Lôi Đài ([mục dưới](#cửa-hàng-lôi-đài)) |
| Đóng | đóng hộp thoại | dòng "Đóng" của bất kỳ NPC nào: NpcClose ([npc-menu.md](npc-menu.md#dòng-server-tự-làm)) |

## Lời mời

| Luật | Game gốc | Server |
|---|---|---|
| Mở hộp | menu chạm người chơi, nút **Khiêu chiến** (sáng ở M29) → hộp "Khiêu chiến": "Mời X (cấp N) đấu", ô Cho xem (bật), ô Không dùng kỹ năng (tắt), Gửi / Huỷ [Đo DT2, Code `com.g.m.sqj`] | |
| Client kiểm trước | "Không thể khiêu chiến chính mình.", "Cần đạt cấp 10 để khiêu chiến", "Người chơi này chưa đạt cấp 10" [Code `com.mh.p.sqt`] | kiểm lại cùng thứ tự (`arena::check`), cùng chữ; `duel_level` = 10 (Luật của Lôi Đài Quan: "từ cấp 10") [Code; chưa thử nhân vật dưới cấp 10] |
| Gửi | `c2s/16`; client tự hiện "Đã gửi lời mời khiêu chiến tới X." [Đo DT2] | DuelInvite; được thì không trả gì cho người mời |
| Ngoài Đấu Trường | người mời ở M1: "Chỉ khiêu chiến được trong Đấu Trường" [Đo DT3] | người mời không ở `map`: cùng chữ. Người được mời không ở M29 hay khác khu, không trong game: "Người này không còn ở Đấu Trường" [project đặt: client gốc chỉ mời được người đang thấy] |
| Đang đánh | [Chưa đo] | người kia đang trong trận (quái hay khiêu chiến): "X đang trong trận đấu" [project đặt]; người mời đang trong trận: "Đang trong trận" như mọi gói chặn trong trận |
| Đồng ý khi một bên đã vào trận khác | [Chưa đo] | hai lời mời chéo nhau được đồng ý cùng lúc, hay hai người cùng đồng ý lời mời của một người: chỉ một trận mở. Người mời đã vào trận khác: người đồng ý nhận "X đang trong trận đấu". Người đồng ý đã vào trận khác (lời mời của chính họ vừa được đồng ý): họ nhận "Đang trong trận", người mời nhận DuelRefused. Người mời đã rời game: "Người này không còn ở Đấu Trường" [project đặt] |
| Mời lại | "Vui lòng chờ N giây để mời lại người này": cùng một người trong 30 giây tính từ lời mời trước, dù bị từ chối, hết hạn hay đã đánh xong (N = 6 sau 24 giây) [Đo DT3] | `cooldown_secs` = 30 theo cặp (người mời, người được mời), N làm tròn lên |
| Hộp lời mời tới | "X (cấp N) mời bạn đấu / Thắng a, Thua b / Cho xem / tự đóng sau N giây", Đồng ý / Từ chối; dòng Cho xem chỉ khi cờ bật [Đo DT2, Code `com.g.m.sqf`] | DuelInvited mang tên, cấp, thắng, thua, hai cờ, `invite_secs` |
| Hết hạn | sau 20 giây chính client tự gửi từ chối, người mời nhận `s2c/16` như bị từ chối; trả lời muộn: "Lời mời giao chiến đã hết hạn" [Đo DT3] | `invite_secs` = 20. Đồng ý quá 20 giây, hay lời mời không còn: cùng chữ. Từ chối được thêm `REFUSE_GRACE_SECS` = 5 giây [project đặt]: client Unity tự từ chối lúc hết giờ đếm từ lúc gói mời tới, tới server sau 20 giây một chút, người mời vẫn nhận DuelRefused, người từ chối không nhận gì như game gốc. Từ chối quá 25 giây: "Lời mời giao chiến đã hết hạn" |
| Từ chối | người mời nhận `s2c/16`: "X từ chối lời mời khiêu chiến của bạn!" [Đo DT2, Code] | DuelRefused (tên người từ chối) |
| Nhiều lời mời | [Chưa đo] | mỗi cặp một lời mời; hộp mới thay hộp cũ ở client Unity (lời mời cũ để server tự hết hạn) |

## Trận

| Luật | Game gốc | Server |
|---|---|---|
| Vào trận | người mời nhận `s2c/1112`, rồi cả hai nhận `s2c/22`; mỗi bên gửi `c2s/18` sẵn sàng ("Đang đợi đối thủ!") [Đo DT2] | đồng ý thì cả hai nhận DuelStart ngay, không có bước sẵn sàng; người mời là bên 0 của trận, mỗi người nhận trận nhìn từ phía mình (mình luôn là bên 0, `Battle::mirrored`) |
| Máu | cả hai vào trận với máu đầy, ngoài trận giữ nguyên máu cũ [Đo DT2] | `fighter_of(…, full_hp = true)`; hết trận không lưu máu |
| Nội lực, nộ | như trận quái [Suy luận] | như trận quái: 0 |
| Đi trước | bên cấp 121 đi trước bên cấp 105 cả 5 trận, không theo ai mời hay ai sẵn sàng trước [Đo DT2, DT3; chưa tách được cấp, mã nhân vật hay chỉ số] | theo `[arena.first] duel`, mặc định bốc theo tỉ lệ Thân Pháp ([Ai đi trước](#ai-đi-trước)) [chủ game chọn 12/12, khác gốc] |
| Lượt | 30 giây; hết giờ chỉ chuyển lượt, không xử thua [Đo DT2] | `[battle] turn_secs`; hết giờ: BattleSkip cho cả hai |
| Kỹ năng | Không dùng kỹ năng: hộp Kỹ năng trống [Đo DT2] | cờ `no_skills`: BattleSkill bị từ chối "Trận này không dùng kỹ năng" |
| Bình | luật Đấu Trường xếp hạng: "Không dùng bình trong trận" [Đo DT1, chữ Luật]; khiêu chiến tự do [Chưa đo] | chặn: "Không dùng bình trong trận khiêu chiến" [Suy luận] |
| `c2s/47` | trước mỗi nước client gửi ô đầu, đối thủ nhận `s2c/47` [Đo DT2] | không có (không ảnh hưởng nước đi: bot không gửi vẫn đi được) |
| Hao độ bền | [Chưa đo] | không hao |
| Thưởng | THẮNG / THUA, 0 Xu, 0 EXP, Điểm Phạt 0 [Đo DT2] | BattleEnd 0 EXP, 0 Xu; không quà, không đồ rơi, không nhiệm vụ |
| Đầu hàng | người đầu hàng về map ngay, người thắng nhận THẮNG; đầu hàng tính thua [Đo DT2, DT3] | Flee: người đầu hàng nhận BattleEnd bỏ chạy, người kia thắng; tính thua |
| Rời game giữa trận | [Chưa đo] | tính đầu hàng [project đặt], kể cả người mời rời game ngay sau khi người kia đồng ý, trước khi kết nối của họ nhận trận |
| Server dừng giữa trận | [Chưa đo] | trận huỷ, không ai thua [project đặt]: lúc dừng có trật tự (README.md, mục "Dừng server") mọi kết nối cùng bị đẩy ra, kết nối nào rời trước là ngẫu nhiên, nên `abandon` gọi `void` thay cho `finish`: không cộng `duel_wins` / `duel_losses`, phần thưởng đang giữ hoàn đủ cả hai, trận xếp hạng không ghi điểm và không tính trận (`ranked::settle` không chạy), trận Tàn Sát không ghi điểm (`war::duel_over` không chạy). Hai kết nối của trận cùng gọi thì khoá `Duel::live` cho một bên làm. Bàn cờ đã có kết quả (hay một bên đã lỡ đủ lượt) trước lúc dừng thì khép như thường (`finish`) |
| Thắng / thua | bộ đếm của khiêu chiến, hiện trong lời mời [Đo DT2] | `characters.duel_wins`, `duel_losses` (migration 0042) |
| Chat | có ô chat trong trận; câu của đối thủ hiện thành bong bóng ở phía đối thủ ([battle-ui](../../../docs/app/battle-ui.md#bong-bóng-chat-commhsqch)); gói chưa giải mã | BattleChat ([Chat trong trận](#chat-trong-trận)) |
| Cho xem | trận được đưa vào danh sách xem; dòng chạy "[Đấu trường] A (Lv.x) đang thi đấu với B (Lv.y)" [Đo DT1, Code] | gửi đúng dòng đó lên kênh server; trận hiện trong "Danh sách trận đấu" và xem được ([Xem trận](#xem-trận)) |

### Ai đi trước

Chủ game chọn 12/12, khác game gốc (gốc: khiêu chiến tự do bên cấp cao đi trước, xếp hạng không theo cấp). Bảng
`[arena.first]`, sửa ở admin Đấu Trường › Ai đi trước, áp cho trận mở sau khi lưu. `arena::first_chance` tính tỉ lệ bên
người mời (bên 0; xếp hạng: bên được ghép trước) đi trước, server bốc một số 0..1 của trận, nhỏ hơn tỉ lệ thì bên đó đi trước.

| Cách (`duel`, `ranked`) | Tỉ lệ A đi trước |
|---|---|
| `agility` (mặc định) | Thân Pháp A / (Thân Pháp A + Thân Pháp B), Thân Pháp đã gồm đồ (`Stats::potentials[1]`); chặn trong `100 − cap` .. `cap` % (mặc định 80: 20–80 %); cả hai 0 thì 50 % |
| `level` | cấp cao hơn: 100 %; bằng cấp 50 % (như game gốc ở khiêu chiến tự do) |
| `coin` | 50 % |

Ví dụ `agility`, `cap = 80`: 300 với 100 → 75 % / 25 %; 1.000 với 10 → 80 % / 20 %. `cap` nhận 50–100 (50 là luôn 50/50,
100 là không chặn). Bản sửa `arena` lưu trước 12/12 không có `first` thì lấy theo world.toml.

### Phần thưởng khiêu chiến

[project đặt, chủ game chọn 19/12; game gốc không có.] Người mời có thể thêm phần thưởng Xu hay Kim: hai bên góp bằng nhau, người
thắng nhận cả hai phần trừ phí. Bảng `[arena.prize]`, sửa ở admin Đấu Trường › Phần thưởng khiêu chiến. **Mặc định ẩn**
(`enabled = false`): client không hiện mục này, server từ chối "Phần thưởng khiêu chiến đang tắt". Chỉ khiêu chiến tự do; trận xếp hạng
không có.

| Luật | Server |
|---|---|
| Loại tiền | Xu, Kim, bật tắt riêng (`xu`, `kim`); client để Xu trước và chọn sẵn. Xu khóa không bao giờ được |
| Số mỗi bên góp | trong `xu_min`..`xu_max` hay `kim_min`..`kim_max` (mặc định 1.000–1.000.000 Xu, 10–1.000 Kim); tối đa cấu hình được 1.000.000.000 |
| Phí | `fee_percent` (mặc định 10, tối đa 50) của tổng hai bên, làm tròn xuống: góp 10.000 thì người thắng nhận 18.000. Phí mất đi, không ai nhận |
| Mỗi ngày | `per_day` (mặc định 10, 0 là không giới hạn) trận có phần thưởng của mỗi nhân vật theo ngày giờ Việt Nam, tính lúc vào trận; trận được hoàn không tính |
| Lúc mời | kiểm loại tiền, khoảng số, ví và số trận trong ngày của người mời; chưa trừ gì. Số góp và phí chốt lúc mời. Người được mời nhận DuelPrizeInvited thay cho DuelInvited |
| Lúc đồng ý | trừ ví cả hai trong một transaction (`Store::duel_prize_open`) rồi mới mở trận. Một bên thiếu tiền, hết lượt trong ngày, hay quản trị vừa tắt loại tiền đó: không ai mất gì, người đồng ý nhận lý do, người mời nhận DuelRefused |
| Hết trận | người thắng nhận ngay vào ví (Notice), ví đầy thì vào Hòm thư; người thua nhận Notice số đã mất. Đầu hàng, rớt mạng, thoát game, bị quản trị đá khỏi game đều là thua. Bị đẩy ra vì **server dừng** thì không phải thua (dòng dưới) |
| Hoàn đủ, không phí | trận không mở được sau khi đã trừ; người mời vừa vào trận quái lúc được đồng ý (trận huỷ); server dừng giữa trận: dừng có trật tự thì trận huỷ và hoàn ngay vào ví cả hai lúc dừng (`arena::void`, ví đầy thì vào Hòm thư), bị tắt ngang hay lần hoàn đó lỗi database thì lần khởi động sau gửi bằng thư (`prize::refund_left`) |
| Lịch sử đồ | nguồn `duel`: một dòng lúc trừ, một dòng lúc nhận hay hoàn vào ví; qua thư thì có dòng `mail` khi nhận thư. Cảnh báo coi `duel` là chuyển giữa người chơi, như Chợ trời |
| Quà tri ân | Kim góp không tính vào [mốc tiêu Kim](spend.md) |

Mỗi trận một dòng ở bảng `duel_prizes` (migration 0081, giữ mãi): hai người, loại tiền, số góp, phí, trạng thái (0 đang đánh, 1 đã trả,
2 đã hoàn). `duel_prize_close` chỉ xử lý dòng còn ở trạng thái 0 nên trả hay hoàn đúng một lần. Lỗi database lúc trả thì thử lại mỗi 5 giây
trong 5 phút; vẫn lỗi thì lần khởi động sau hoàn cả hai.

Gói thêm, không tăng giao thức: client cũ không nhận ra DuelPrizeRules, DuelPrizeInvited nên không hiện mục này và **không thấy lời mời có
phần thưởng** (tự hết hạn sau 20 giây), không thể lỡ đồng ý mà không biết. Client mới chỉ thêm phần thưởng vào DuelInvite sau khi nhận
DuelPrizeRules, vì server cũ coi byte thừa là sai bố cục. Deploy server, admin, rồi bản game mới.

Kim mua được bằng tiền thật: góp Kim rồi thắng thua Kim dễ bị cửa hàng ứng dụng và cơ quan quản lý coi là cờ bạc, dù gọi là phần thưởng.
Tắt riêng được bằng `kim = false`.

### Sát thương

Server gốc tính nên không đọc được từ client. Công thức đánh quái ([battle.md](battle.md#công-thức-sát-thương)) không khớp trận
người đánh người: CS1 đo 234 (cấp 105, Tấn công 693 đánh cấp 121, P.Thủ 444) và 376 (chiều ngược, P.Thủ 163), công thức đánh quái
ra 155 và 462. PK1: cùng người đánh 376 lúc P.Thủ 163, 397 lúc 144, 396 lúc 120; cởi vũ khí lại đánh mạnh hơn [Đo].

Mọi số nằm ở **`crates/core/src/battle/pvp.rs`** (`pvp_hit3`, `PVP_LEVEL_GAP`, `PVP_DEFENSE_K`) [Chưa đo đủ]: tạm bỏ hệ số cấp và
dùng hằng số P.Thủ 227, cách hợp nhất với số đo (CS1 ra 234 và 381, PK1 ra 401 và 428). Phần còn lại như trận quái: hụt, chí mạng,
nộ đầy gấp đôi, kỹ năng, hiệu ứng; không có % sát thương lên quái. Đo thêm (cùng cấp, khác hệ vũ khí, nhân vật thứ ba) thì sửa ở
file đó.

## Xem trận

Game gốc (DT1, đọc binary 1.2.0): Lôi Đài Quan dòng 4 mở cửa sổ "Trận đang diễn ra" (`com.g.m.sqa`), dữ liệu là `s2c/1269`
loại `0x6a`, `0x67` (danh sách), `0x68` (một trận, khoảng mỗi giây), `0x6b` (trận mới), làm mới / đóng bằng `c2s/1269 08` / `09`.
Chạm một trận: `c2s/49 (tên, 1)`, server trả `s2c/22` byte 1 = 9 rồi các gói lượt như trận thường; Thoát hỏi "Bạn muốn thoát
khỏi trận đấu", OK gửi `c2s/49 (tên mình, 0)` và tải lại M29 [Đo DT1]. Bố cục cửa sổ và dòng: [20-dau-truong](../../../docs/app/events/20-dau-truong.md#cửa-sổ-trận-đang-diễn-ra).

| Luật | Game gốc | Server |
|---|---|---|
| Trận trong danh sách | trận khiêu chiến cho xem (Luật: "Trận cho xem sẽ được báo khắp nơi và hiện ở Danh sách trận đấu") [Đo DT1] và mọi trận xếp hạng [Đo DT5] | trận có cờ `watch` đang đánh, mọi khu (trận xếp hạng luôn có cờ); trận không cho xem không hiện và không xem được ("Trận đấu đã kết thúc") |
| Một dòng | mã trận, hai bên (id, tên, cấp), số giây đã đánh, số người xem, cờ không kỹ năng [Code `com.mh.u.sqe`], cặp `(xếp hạng, bậc)`: `01 01`–`01 04` cho trận xếp hạng, `00 00` cho khiêu chiến [Đo DT5] | MatchRow: cùng các trường, mã nhân vật u64, `xếp hạng, bậc` ở cuối mỗi dòng (game gốc dồn cặp này cuối gói `0x67`) |
| Cập nhật | `0x68` mỗi giây (giây đã đánh), `0x6b` trận mới [Đo DT1]; trận hết thì bỏ dòng thế nào [Chưa đo] | WatchMatch loại 0 lúc trận mở và mỗi khi số người xem đổi, loại 1 lúc trận hết. Giây do client tự đếm từ `secs` (không gửi mỗi giây) [project đặt] |
| Ai nhận cập nhật | `0x6b` tới người đứng trong M29 [Đo DT2] | người đã mở cửa sổ (hay Làm mới, chỉ được ở map Đấu Trường: ngoài đó "Chỉ xem trận được trong Đấu Trường") và còn ở map Đấu Trường, tới khi đóng (WatchList 1; client gửi cả khi cửa sổ bị bỏ lúc màn thế giới ẩn), rời Đấu Trường hay rời game. Dòng thêm gửi dưới khoá của trận, trước lúc trận hết, nên không bao giờ tới sau dòng bỏ, và số người xem tới đúng thứ tự |
| Xem ở đâu | trong M29 [Đo DT1; ngoài M29 chưa thử] | phải đứng ở map Đấu Trường: "Chỉ xem trận được trong Đấu Trường" [project đặt] |
| Ảnh chụp | `s2c/22` 1188 byte, byte 1 = 9, bàn và máu lúc vào xem [Đo DT1] | WatchStart: hai người (người mời trước), cờ không kỹ năng, giây đã đánh, giây còn lại của lượt (đồng hồ lượt đầu của client bắt đầu từ số này), rồi BattleStart kiểu 9 nhìn từ phía người mời (bên 0 = người mời): bàn, máu, nội lực, nộ, lượt của ai lúc này |
| Sau ảnh chụp | các lượt đến bằng `s2c/20`, `s2c/19`, `s2c/24` như trận thường [Đo DT1] | mọi BattleTurn, BattleCast, BattleSkip của trận, đúng bản của người mời; WatchStart gửi dưới khoá của trận nên không gói nào lọt giữa |
| Người xem bận | [Chưa đo] | không được mời ("X đang trong trận đấu"), không mời, không nói chuyện NPC, không đi, không qua cổng, không dùng đồ ("Đang trong trận"), như đang đánh; vào xem được thì lời mời của mình bị bỏ (trận vừa hết lúc vào thì lời mời còn nguyên). Người đang đánh hay đang xem trận khác không xem được ("Đang trong trận") |
| Thôi xem | Thoát → "Bạn muốn thoát khỏi trận đấu" → `c2s/49 (tên mình, 0)`, tải lại M29 [Đo DT1] | WatchLeave (hay Flee lúc đang xem): không trả gì; client về M29 như sau một trận |
| Trận hết | [Chưa đo] | người xem nhận BattleEnd không thưởng: 1 nếu người mời thắng, 0 nếu thua (kể cả khi một bên đầu hàng hay rớt mạng); không CharacterInfo, không cộng thắng thua [project đặt] |
| Rời game lúc xem | [Chưa đo] | bỏ khỏi trận, số người xem giảm |

## Gói

| Hướng | Gói | Bố cục |
|---|---|---|
| C2S 220 | DuelInvite | `str tên, u8 cho xem, u8 không dùng kỹ năng` (như `c2s/16`, bỏ các trường server gốc bỏ qua) |
| C2S 221 | DuelAnswer | `u64 mã lời mời, u8 đồng ý` |
| S2C 220 | DuelInvited | `u64 mã lời mời, u64 mã người mời, str tên, u16 cấp, u32 thắng, u32 thua, u8 cho xem, u8 không dùng kỹ năng, u16 giây` |
| S2C 221 | DuelRefused | `str tên người từ chối` |
| C2S 220 | DuelInvite, có [phần thưởng](#phần-thưởng-khiêu-chiến) | như trên, thêm `u8 loại tiền (0 Xu, 2 Kim), u64 số mỗi bên góp` |
| S2C 226 | DuelPrizeRules | `u8 loại tiền được chọn (bit 0 Xu, bit 1 Kim; 0 là ẩn), u8 phí %, u64 Xu ít nhất, u64 Xu nhiều nhất, u64 Kim ít nhất, u64 Kim nhiều nhất, u16 số trận mỗi ngày (0 không giới hạn)` |
| S2C 227 | DuelPrizeInvited | bố cục DuelInvited, rồi `u8 loại tiền, u64 số mỗi bên góp, u64 người thắng nhận, u8 phí %` |
| S2C 222 | DuelStart | `u64 mã trận`, đối thủ như một người của Players, `u8 không dùng kỹ năng, u8 cho xem`, rồi đúng bố cục BattleStart (spawn 0, mã quái 0, tên và cấp đối thủ, hình 0) |
| C2S 222 | WatchList | `u8 lệnh`: 0 làm mới (trả WatchList mở = 0; chỉ ở Đấu Trường, ngoài đó trả Notice), 1 đóng cửa sổ (thôi nhận WatchMatch) |
| C2S 223 | WatchStart | `u64 mã trận` |
| C2S 224 | WatchLeave | rỗng |
| S2C 223 | WatchList | `u8 mở cửa sổ, u16 n`, n × trận. Trận: `u64 mã, u64 mã người mời, str tên, u16 cấp, u64 mã người được mời, str tên, u16 cấp, u32 giây đã đánh, u16 số người xem, u8 không dùng kỹ năng, u8 xếp hạng, u8 bậc` (hai byte cuối từ giao thức 8; trận xếp hạng: người mời = bên 0 = người chờ lâu hơn) |
| S2C 224 | WatchMatch | `u8 loại`: 0 thêm hay đổi + một trận, 1 bỏ + `u64 mã trận` |
| S2C 225 | WatchStart | `u64 mã trận`, người mời rồi người được mời như hai người của Players, `u8 không dùng kỹ năng, u32 giây đã đánh, u8 giây còn lại của lượt`, rồi đúng bố cục BattleStart nhìn từ phía người mời (tên và cấp người được mời, kiểu trận 9) |

| C2S 28 | BattleChat | `str chữ` ([Chat trong trận](#chat-trong-trận)) |
| S2C 33 | BattleChat | `u64 mã người nói, u8 bên (theo phía người nhận), str chữ`; mã 0: câu của mình bị từ chối, chữ là lời từ chối |

Sau DuelStart là các gói trận thường (BattleTurn, BattleCast, BattleSkip, BattleEnd) cho cả hai, mỗi người theo phía của mình;
lượt của đối thủ là bên 1 như lượt quái. Nước, kỹ năng, Flee dùng BattleMove, BattleSkill, Flee như trận quái. Người xem nhận
cùng các gói đó, bản của người mời (bên 0 = người mời), sau WatchStart. Giao thức 5 từ khi có các gói này (README.md, Hello).

### Chat trong trận

Game gốc có nút chat trong trận người đánh người; câu của đối thủ hiện thành bong bóng ở phía đối thủ, câu mới thay câu cũ
([battle-ui](../../../docs/app/battle-ui.md#bong-bóng-chat-commhsqch)). Gói của game gốc chưa giải mã, nên gói ở đây là của
project [project đặt, chủ game yêu cầu 11/12].

- Client gửi BattleChat (c2s 28) `str chữ` khi đang đánh trận khiêu chiến hay xếp hạng. Trận quái không gửi (chỉ hiện bong
  bóng trên máy mình như trước); người đang xem trận không có nút chat (server cũng từ chối), vẫn thấy câu của hai bên.
- Server làm sạch và giới hạn như kênh bản đồ ([chat.md](chat.md)): trống "Chưa nhập nội dung chat.", quá 120 ký tự, quá
  nhanh "Bạn chat quá nhanh" (dùng chung thùng tần suất với kênh bản đồ: liền 3 tin rồi 1 tin mỗi 2 giây). Không lọc từ cấm,
  như kênh bản đồ. Câu bị từ chối thì người nói nhận BattleChat `mã 0, bên 0, lời từ chối` (client hiện thành thông báo), không
  phải Notice: Notice tới lúc đang chờ kết quả nước đi là lời từ chối nước đó, gửi Notice cho chat thì client có thể lấy nhầm
  "Bạn chat quá nhanh" làm lý do nước bị từ chối (sửa 11/12). Không trong trận khiêu chiến: Notice "Không ở trong trận".
- Được thì đối thủ nhận BattleChat (s2c 33) `u64 mã người nói, u8 bên = 1, str chữ`; người xem nhận cùng câu với bên nhìn từ
  phía người mời (0 nếu người mời nói, 1 nếu người được mời nói). Người nói không nhận lại: client đã hiện bong bóng của mình
  lúc bấm gửi (bản chưa làm sạch). Trận vừa hết thì câu bị bỏ.
- Client hiện câu ở bong bóng chat của trận phía đó, ẩn nếu người nói nằm trong danh sách chặn chat ([social.md](social.md)).
- Gói thêm, không tăng giao thức: client cũ không đăng ký s2c 33 nên bỏ qua, không gửi c2s 28. Deploy server trước client
  (server cũ coi c2s 28 là gói lạ: gửi Error rồi đóng kết nối).

## Đấu Trường xếp hạng

Đợt 1 (05/12): báo danh, hàng chờ, ghép, trận, điểm Elo, BXH 4 tab, thư thưởng ngày, đóng phiên. Luật thuần ở
`crates/core/src/arena/ranked/` (`mod.rs` bậc, lịch, Elo, điểm tuần, hàng chờ, lỡ lượt, thưởng ngày; `config.rs`
`[arena.ranked]`), lưu ở bảng `arena_standings` (migration 0048, `crates/storage/src/arena.rs`), server ở
`crates/server/src/handlers/arena/ranked.rs`. Nhãn: **[Đo DT5]**, **[Đo DT1]**, **Luật** / **Thưởng** (nguyên văn chữ của
Lôi Đài Quan, DT1), **[Suy luận]**, **project đặt**.

| Luật | Game gốc | Server |
|---|---|---|
| Phiên | 20:00–20:45 (Luật), đóng thật lúc 20:44:59; Chủ nhật 06/12 không có phiên, "Phiên kế: thứ Hai, 07/12" [Đo DT5] | `days` (1 thứ Hai … 7 Chủ nhật), `start`, `minutes` theo giờ Việt Nam; mặc định thứ Hai–thứ Bảy 20:00, 45 phút. Phiên là `[mở, đóng)`: đóng đúng 20:45:00 [project đặt] |
| Bậc | theo cấp hiện tại: 30-50, 51-100, 101-150, 151+ (mã 1–4) [Luật, Đo DT5] | `rk::bracket`; đổi bậc giữa tuần thì điểm, số trận tuần tính lại từ đầu ở bậc mới (Luật). Số trận trong ngày đi theo nhân vật sang bậc mới (`Standing::current` giữ `day`, `matches_day`): thưởng ngày tính theo người mỗi phiên, lên cấp giữa phiên không mất trận đã đánh, thư theo bậc của trận cuối trong phiên (bậc của dòng điểm đã lưu) [Suy luận, project đặt] |
| Dưới cấp 30 | [Chưa đo] | Báo danh, Điểm của tôi: "Cần đạt cấp 30 để báo danh Đấu trường" [project đặt]; ArenaStatus bậc 0 |
| Báo danh ngoài phiên | "Đấu trường mở lúc 20:00 ngày 05/12" [Đo DT5] | "Đấu trường mở lúc HH:MM ngày DD/MM" của phiên kế; không vào hàng. Đấu Trường tắt (`map = 0`) hay lịch trống: "Báo danh: chức năng này chưa mở", cả dòng NPC lẫn gói ArenaSignup (gói báo "chưa mở" trước cả điều kiện đứng ở Đấu Trường) [project đặt] |
| Báo danh trong phiên | `0x69` (trong hàng = 1) rồi "Đã báo danh, đang tìm đối thủ" [Đo DT5] | ArenaStatus rồi Notice cùng chữ; báo danh lại khi đã trong hàng: vẫn giữ lúc vào hàng cũ [project đặt] |
| Đồng hồ hàng chờ | tab Đấu "Tìm đối thủ... m:ss" = `i32` giây đã chờ của `0x69` / `0x07` + giây client tự đếm từ lúc nhận gói; server chỉ gửi gói khi trạng thái đổi [Code 1.2.0, `com.mh.u.sqa`] | ArenaStatus mang `queued_secs` = giây từ lúc vào hàng tới lúc gửi (0 khi không trong hàng); tự vào lại hàng sau trận thì đếm lại từ 0 |
| Rời hàng chờ | `0x69` (trong hàng = 0) rồi "Đã rời hàng chờ Đấu trường", kể cả khi không trong hàng [Đo DT5] | như vậy (dòng 1 và ArenaLeaveQueue); rời Đấu Trường (Người Dẫn Đường, đổi map) hay rời game cũng ra khỏi hàng, không báo [project đặt]. Rời hàng **ở bất kỳ lúc nào** (đang chờ, vừa được ghép, giữa trận, giữa lúc trận hết và lúc ghi điểm; ArenaLeaveQueue không bị chặn trong trận): không được mở trận, hết trận không tự vào lại hàng tới khi báo danh lại (`RankedState::wants`) [Suy luận] |
| Hàng chờ | ghép trong 6–21 giây, khác khu vẫn ghép, chênh tới 47 cấp cùng bậc [Đo DT5]; luật ghép [Chưa đo] | một hàng mỗi bậc cho cả server, mọi khu. Mỗi nhịp 250 ms: cặp có chênh điểm nhỏ nhất được ghép trước, rồi người chờ lâu hơn; chênh cho phép = `gap` + `gap_per_sec` × giây chờ, tối đa `gap_max` (lấy của người chờ lâu hơn trong cặp) [project đặt]. Người đang đánh, đang xem hay đang trong trận quái chưa được ghép |
| Ghép được | `s2c/1112` (rỗng), `0x69` (trong hàng = 0), khoảng 1 giây sau `s2c/22` [Đo DT5]. Thẻ đối thủ "tên · Cấp N · danh hiệu" (hộp VS `com.mh.sqdn`) không phải một gói: client tự hiện lúc vào trận, sau `s2c/22` [Code 1.2.0; ảnh `p45` chụp sau `s2c/22` 5 giây] | ArenaMatchFound (bậc, đối thủ, điểm hai bên) ngay trước DuelStart, rồi ArenaStatus; không chờ 1 giây. ArenaMatchFound chỉ là dữ liệu cho thẻ VS client hiện lúc vào trận [project đặt] |
| Tin chạy | "[Đấu trường] A (Lv.x) đang thi đấu với B (Lv.y)" [Đo DT1, Code] | như trận khiêu chiến cho xem, A = người chờ lâu hơn |
| Trận | như khiêu chiến: `s2c/22` byte 1 = 0, 30 giây/lượt, cờ không kỹ năng = 0 ở mọi trận [Đo DT5]; không bình (Luật) | trận khiêu chiến có `Duel::ranked`, cờ cho xem bật, dùng kỹ năng; không bình như khiêu chiến |
| Đi trước | 6 trận: mình đi trước ở trận 1, 2, 3, 6, đối thủ cấp cao hay thấp hơn đều có [Đo DT5]; không theo cấp như khiêu chiến | theo `[arena.first] ranked`, mặc định bốc theo tỉ lệ Thân Pháp ([Ai đi trước](#ai-đi-trước)) [chủ game chọn 12/12] |
| Lỡ lượt | lỡ 2 lượt: "Bạn đã bỏ lỡ 2 lượt, bỏ lỡ lượt thứ 3 sẽ bị xử thua" [Đo DT5]; lượt thứ 3 xử thua (chính câu đó) | đếm lượt hết giờ của mỗi bên trong cả trận (không cần liền nhau) [Suy luận]; lần thứ `miss_limit − 1` báo Notice trên, lần thứ `miss_limit` thua như **kết thúc sớm**: bên lỡ bị trừ như thua, trận không tính cho bên đó; bên kia tính trận, 0 điểm (treo máy không cày được trận thưởng ngày) [project đặt, theo luật đã chốt 06/12]; bàn cờ đã có kết quả (nước cuối) thì hết giờ lượt không còn bỏ lượt hay đếm lượt lỡ, và kết quả bàn cờ thắng lượt lỡ tới cùng lúc; bên lỡ không tự vào lại hàng ("Không sẵn sàng hoặc treo máy là thua và ra khỏi hàng": Luật). Khiêu chiến tự do giữ luật cũ (chỉ chuyển lượt) |
| Điểm | 1.000 đầu tuần (Luật); cộng/trừ 5–13 mỗi trận, khác nhau theo đối thủ [Đo DT5]; công thức [Chưa đo đủ] | Elo: `k × (kết quả − 1 / (1 + 10^((điểm đối thủ − điểm mình) / 400)))`, làm tròn, `k` = 20 [project đặt; gói cấu hình `0x64` có số 20]; điểm không dưới 0 |
| Kết thúc sớm | "Kết thúc sớm: bên thắng không được điểm" (Luật) | đầu hàng hay rớt mạng: bên ở lại 0 điểm, bên bỏ bị trừ như thua [project đặt phần trừ]; trận tính cho bên ở lại (số trận hôm nay/tuần, đối thủ), **không** tính cho bên bỏ, để không cày thư thưởng ngày bằng 3 lần đầu hàng [project đặt, người dùng chốt 06/12] (`rk::apply`, `Standing::forfeit`); bên bỏ không tự vào lại hàng, bên ở lại thì có. Lỡ đủ lượt cũng tính như vậy (dòng Lỡ lượt). Bỏ chạy (Flee) ở **bất kỳ lượt nào**, kể cả trước lượt đầu, là bỏ trận như trên: không có đường huỷ miễn phí; client không tự bỏ DuelStart xếp hạng mà giữ tới lúc vào được màn trận [project đặt] |
| Thắng thua | [Chưa đo] | trận xếp hạng vẫn cộng `duel_wins`, `duel_losses` như khiêu chiến [project đặt] |
| Sau trận | BattleEnd, CharacterInfo, `0x69` điểm mới; khoảng 5 giây sau `0x69` trong hàng = 1: tự vào lại hàng [Đo DT5] | ArenaStatus cho cả hai ngay sau khi lưu điểm; `requeue_secs` = 5 giây sau vào lại hàng (chưa đóng phiên, còn ở Đấu Trường, còn online) với điểm mới. Trong 5 giây chờ ArenaStatus đã báo trong hàng (giây chờ 0) để tab hiện Rời hàng; bấm Rời hàng bỏ cả chỗ chờ này [project đặt] |
| Trần trận | không có: "Hôm nay 6/3 trận" [Đo DT5] | không có |
| Điểm của tôi | "Bậc 101-150: 983 điểm, hạng 16. Hôm nay 6/3 trận, tuần này 13 trận (cần 15 trận để xếp hạng)."; chưa đánh tuần này: "…, chưa có hạng. …" [Đo DT1, DT5] | NpcSay của Lôi Đài Quan cùng chữ, nút OK; hạng = hạng trên BXH (theo điểm cao nhất tuần), có khi đã có ít nhất một trận được tính tuần này [project đặt]. "Hôm nay" (`rk::day_at`): trong phiên là ngày lúc mở phiên; ngoài phiên là ngày của phiên đóng hôm nay (phiên qua nửa đêm vẫn đếm đúng như thư), không thì ngày hiện tại; tuần lấy cùng mốc đó [Suy luận]. DT5: hạng 16 trong "Điểm của tôi", hạng 15 trên BXH cùng lúc (chưa rõ vì sao) |
| BXH | `c2s/57 (3, …)` → tab 7 "Đấu 30+", 8 "Đấu 51+", 9 "Đấu 101+", 10 "Đấu 151+", cột "Điểm", mở tab của bậc mình; điểm = điểm **cao nhất** tuần, kèm "Đạt lúc"; dòng của mình: hạng, điểm hiện tại [Đo DT5] | NpcClose, RankingTabs 4 tab Đấu Trường, RankingList tab của bậc mình (dưới 30: tab 7); RankingTab 7–10 đổi tab. Xếp: điểm cao nhất, đạt trước đứng trên, rồi mã nhân vật [project đặt]. BXH chung (RankingOpen) vẫn chỉ tab 0–6. Đấu Trường hay xếp hạng tắt (cấu hình): RankingTab 7–10 báo "Không thể thực hiện" như tab không có. Dòng BXH giữ theo (tuần, bậc) cùng hạn với BXH chung (`ranking::CACHE_TTL`, 30 giây), chỉ cho RankingList; cất dòng của một tuần thì bỏ dòng của tuần khác; trận vừa ghi điểm bỏ dòng của bậc đó. Hạng trong ArenaStatus / Điểm của tôi đếm thẳng trong database (`arena_rank`: số người hơn mình + 1), không đọc cả bậc. Thư thưởng ngày đọc thẳng database [project đặt] |
| Tuần mới | [Chưa đo] | tuần bắt đầu thứ Hai 00:00 giờ Việt Nam: điểm về `start_points`, số trận về 0 (đọc lại lúc dùng, không có việc chạy nền) [project đặt]. Trong phiên, tuần và ngày lấy theo lúc **mở phiên** (`rk::key_time`, `rk::week_at`): phiên qua nửa đêm Chủ nhật → thứ Hai vẫn là tuần, ngày của lúc mở ở trạng thái, báo danh, BXH, ghi điểm và thư. Ngoài phiên tuần và ngày dùng cùng một mốc (`key_time`: lúc mở của phiên đóng hôm nay, không thì giờ hiện tại), nên ngay sau phiên Chủ nhật 23:30 → thứ Hai 00:15 tab, "Điểm của tôi" vẫn hiện số của tuần vừa đánh tới khi phiên thứ Hai mở [Suy luận] |
| Đóng phiên | lúc đóng: `0x69` (trong hàng = 0, giờ mở/đóng của **phiên kế**), tin chạy "Đấu trường đã đóng, hẹn gặp lại ở phiên sau", thư mới [Đo DT5] | hàng chờ bỏ hết, không ghép nữa; tin chạy cùng chữ (kênh server); ArenaStatus mang giờ phiên kế cho người vừa trong hàng và người ở Đấu Trường |
| Trận đang đánh lúc đóng | [Chưa đo] | đánh tiếp, hết thì vẫn tính điểm và số trận của phiên đó; đủ trận thì thư thưởng gửi ngay lúc trận hết [project đặt]. Trận hết sát lúc đóng: ghi điểm (`settle`) và thư lúc đóng (`pay_session`) cùng giữ khoá `results`; `settle` đọc lại giờ sau khi lưu, nên một trong hai luôn trả thư, khoá thư chống trùng |
| Mở phiên | [Chưa đo] | ArenaStatus cho người đang ở Đấu Trường [project đặt] |
| Thưởng ngày | đủ 3 trận một phiên: hết phiên thư "Quà Đấu trường" từ "Hệ Thống", "Bạn đã hoàn thành 3 trận Đấu trường hôm nay", Xu khóa theo bậc (800 / 1.300 / 2.000 / 2.800) + 3 Lệnh bài Lôi Đài (716), đều khoá; 6 trận vẫn một thư, số trong thư vẫn là 3 [Đo DT5, Thưởng] | `daily_matches`, `daily_rewards` theo bậc của trận cuối trong phiên (bậc của dòng điểm đã lưu, `Standing::bracket`) [project đặt]; một thư mỗi người mỗi ngày phiên (khoá thư `arena:daily:<ngày của phiên>`, số ngày từ 1970-01-01 giờ Việt Nam: sửa lịch giữa phiên hay trả bù không gửi hai lần); "+10 danh vọng" của Thưởng: `daily_fame`, cộng thẳng vào nhân vật khi thư vào hòm, thư thêm dòng "Danh vọng +10 (đã cộng
vào nhân vật)" ([Danh vọng](#danh-vọng)). Server không chạy lúc đóng phiên: nhịp đầu sau khi lên lại trả thư còn sót của các phiên đóng trong 7 ngày (`CATCH_UP_DAYS`), cùng khoá thư nên không gửi hai lần. Lỗi database lúc trả (đóng phiên, trả bù, trận hết sau lúc đóng): phiên vào danh sách thử lại, 5 giây một lần, tới khi trả xong hay phiên đã đóng quá 7 ngày [project đặt] |
| Thưởng tuần | chốt sau phiên thứ Bảy; cần 15 trận và 5 đối thủ khác nhau; top 10 mỗi bậc, Xu theo hạng, Lệnh bài, Kim Thạch, Huyết Thạch, trứng; luật 2k người [Thưởng] | [mục dưới](#thưởng-tuần) |
| Khiêu chiến tự do | vẫn chạy trong và sau phiên [Đo DT5] | không đổi: không điểm, không lỡ lượt, không cờ xếp hạng. Trận Tàn Sát của Tranh Bá dùng luật lỡ lượt này ([clan.md](clan.md#tranh-bá-sứ-quân)) |

### Thưởng tuần

Đợt 2 (07/12). Luật: `rk::last_of_week`, `rk::weekly_eligible`, `rk::weekly_winners`, `rk::weekly_mail` (`arena/ranked/mod.rs`),
`[[arena.ranked.weekly_rewards]]` (`config.rs`); server: `ranked::pay_week` (`handlers/arena/ranked.rs`).

| Luật | Game gốc | Server |
|---|---|---|
| Lúc chốt | "chốt sau phiên thứ Bảy" [Thưởng] | sau phiên **cuối tuần theo lịch** (`last_of_week`: không còn phiên nào mở sau nó trong cùng tuần thứ Hai–Chủ nhật, xét theo lịch lúc phiên đóng; lịch mặc định là thứ Bảy), và thêm một lần lúc **tuần hết** (00:00 thứ Hai, `rk::week_end`; cả tuần trước lúc server lên) cho tuần chưa trả: admin bỏ phiên cuối sau khi phiên trước đã đóng thì tuần vẫn được trả lúc hết tuần. Chỉ trả khi tuần không còn phiên đang mở, không còn trận xếp hạng của tuần đang đánh hay **đang ghi điểm** (`Settling`: trận đã ra khỏi `running` mà `settle` chưa lưu xong), kiểm dưới khoá `results` ngay trước khi đọc điểm; chưa được thì thử lại 5 giây một lần [project đặt] |
| Được xếp hạng | "cần đủ 15 trận và gặp ít nhất 5 đối thủ khác nhau" [Thưởng; `0x64` có 15 và 5] | `matches_week` ≥ `week_matches` (15) và số đối thủ khác nhau ≥ `week_opponents` (5) |
| Hạng | top 10 mỗi bậc [Thưởng] | thứ tự BXH (điểm cao nhất tuần, đạt trước, mã nhân vật) **chỉ trong những người được xếp hạng**: người không đủ điều kiện không chiếm hạng [Suy luận]. Bậc là bậc của dòng điểm tuần |
| Xu | bảng theo bậc và hạng 1 / 2 / 3 / 4-5 / 6-10 [Thưởng] | đúng bảng đó (30-50: 30.000 / 25.000 / 20.000 / 15.000 / 10.000; 51-100: 50.000 / 40.000 / 30.000 / 25.000 / 20.000; 101-150: 80.000 / 60.000 / 50.000 / 40.000 / 30.000; 151+: 100.000 / 80.000 / 70.000 / 60.000 / 50.000) |
| Luật 2k | "Hạng k nhận Xu khi bậc có từ 2k người được xếp hạng, ít hơn thì nhận cùng số Xu khóa" [Thưởng] | như vậy (`Winner::xu_locked`: số người được xếp hạng của bậc < 2 × hạng); Xu không khoá, Xu khóa khi thiếu người |
| Lệnh bài | 40 / 30 / 20 / 15 / 10 [Thưởng] | như vậy, món khoá [project đặt: khoá như thư thưởng ngày] |
| Kim Thạch, Huyết Thạch, trứng | "Hạng 1 đến 3 còn có Kim Thạch (từ bậc 51-100 thêm Huyết Thạch), hạng 1 thêm trứng" [Thưởng], số lượng chưa đo | Kim Thạch (9) hạng 1 / 2 / 3: 3 / 2 / 1; Huyết Thạch (10) cùng số từ bậc 51-100; trứng Thần Ưng (5) × 1 cho hạng 1 mọi bậc; đều khoá [project đặt] |
| Danh vọng | hạng 1 / 2 / 3 / 4-5 / 6-10: 100 / 60 / 40 / 30 / 20 [Thưởng] | `fame` của mốc, như vậy; cộng thẳng vào nhân vật khi thư vào hòm, thư thêm dòng "Danh vọng +N (đã cộng vào nhân vật)" ([Danh vọng](#danh-vọng)) |
| Thẻ danh hiệu 7 ngày | "Top 10 có thẻ danh hiệu Đấu trường 7 ngày" [Thưởng]; bảng vật phẩm chỉ có thẻ hạng 1–3: 723 Vô địch, 724 Á quân, 725 Hạng ba Đấu trường [Mô tả game] | 723 Đấu Trường Vô Song / 724 Đấu Trường Á Quân / 725 Đấu Trường Quý Quân cho hạng 1 / 2 / 3; hạng 4–10: thẻ 737 "Dũng Sĩ Lôi Đài (7 ngày)" (đeo danh hiệu 726 7 ngày) [project đặt: game gốc không có thẻ hạng 4–10]. Thẻ là một dòng ở cuối `items` của mốc, vào thư như món thường, khoá ([Danh hiệu](#danh-hiệu)) |
| Thư | [Chưa đo] | một thư "Thưởng tuần Đấu trường" từ "Hệ Thống": "Bạn đứng hạng K bậc 30-50 Đấu trường tuần qua", khi Xu thành Xu khóa thêm ". Bậc chưa có đủ N người được xếp hạng nên phần Xu nhận bằng Xu khóa" [project đặt] |
| Một lần | — | khoá thư `arena:weekly:<tuần>` (một thư mỗi người mỗi tuần, cả khi đổi bậc) và dấu tuần đã trả `arena_weeks_paid` (migration 0054): trả xong mọi thư thì ghi dấu; trả bù, tuần hết hay đóng phiên lại thấy dấu thì bỏ qua, không tính hạng lại từ điểm đã bị tuần mới ghi đè. Admin **thêm** phiên sau khi tuần đã trả (thêm Chủ nhật sau phiên thứ Bảy): trận của phiên đó vẫn tính điểm, Elo, thưởng ngày như thường, nhưng thưởng tuần đã chốt, không trả lại hay trả thêm [project đặt] |
| Trả bù, thử lại | — | như thưởng ngày: nhịp đầu sau khi server lên xét các phiên đóng trong 7 ngày (`recent_closed`), phiên cuối tuần nào chưa có dấu thì trả; lỗi database (đọc điểm, gửi thư) thì `RankedState::unpaid_weeks` thử lại sau `RETRY_MS`, bỏ khi phiên đã đóng quá `CATCH_UP_DAYS` [project đặt]. Dòng điểm tuần bị tuần mới ghi đè khi người đó đánh trận đầu tuần sau, nên trả bù sau thứ Hai có thể thiếu người đã đánh tuần mới |

```toml
[arena.ranked]
week_opponents = 5          # đối thủ khác nhau để được xếp hạng tuần (cùng week_matches)

[[arena.ranked.weekly_rewards]]   # hạng từ (to của bậc trên) + 1 tới `to`; tăng dần
to = 1
fame = 100                                   # danh vọng, cộng thẳng vào nhân vật (0–1.000.000)
xu = [30000, 50000, 80000, 100000]           # theo bậc 1–4
items = [                                    # theo bậc 1–4, [mã, số] khoá ([mã, số, false] không khoá); thẻ danh hiệu ở cuối
  [[716, 40], [9, 3], [5, 1], [723, 1]],
  [[716, 40], [9, 3], [10, 3], [5, 1], [723, 1]],
  [[716, 40], [9, 3], [10, 3], [5, 1], [723, 1]],
  [[716, 40], [9, 3], [10, 3], [5, 1], [723, 1]],
]
# … to = 2, 3, 5, 10 như bảng trên (world.toml)
```

Kiểm lúc nạp: `to` tăng dần từ 1, đúng 4 số Xu (≤ `XU_MAX`) và 4 danh sách món (món có thật, số > 0) mỗi mức, `fame` ≤
1.000.000 (`FAME_GAIN_MAX`). Test:
`crates/core/src/arena/ranked/tests.rs` (`the_week_closes_after_its_last_session_from_the_schedule`,
`weekly_winners_need_15_matches_and_5_opponents_and_rank_like_the_board`, `weekly_mail_pays_the_tier_of_the_rank`,
`bad_weekly_config_is_reported`), `crates/server/src/handlers/arena/tests.rs`
(`weekly_mails_wait_for_running_matches_and_retry_after_a_database_error`: chờ trận của phiên thứ Bảy, lỗi database thử lại, một
thư; `weekly_mails_wait_for_a_match_released_but_not_yet_saved`: phiên còn mở, trận đã ra khỏi `running` mà chưa ghi điểm thì
chưa trả, ghi xong thì trả, gọi lại không gửi thêm; `a_week_whose_last_session_never_closes_is_paid_when_the_week_ends`), `tests/arena_ranked_tcp.rs` (`weekly_mail_after_restart`: server tắt lúc phiên thứ Bảy đóng, lên lại trả bù; 3 người được
xếp hạng ở bậc 30-50: hạng 1 Xu, hạng 2–3 Xu khóa; người 14 trận và người 4 đối thủ không có thư; bậc 51-100 một người: Xu khóa;
lên lại lần nữa không gửi lại; bộ nhớ và PostgreSQL).

### Cửa hàng Lôi Đài

Thương nhân Lôi Đài (169) dòng 0, `[[shop]] id = 14` của world.toml; luật chung của cửa hàng trả bằng vật phẩm:
[shops.md#giới-hạn-tuần](shops.md#giới-hạn-tuần).

| Món | Giá (Lệnh bài 716) | Mỗi tuần | Ô cửa hàng |
|---|---:|---:|---|
| Đá cấp 5 (415) | 3 | 3 | 1000000003 |
| Đá cấp 6 (416) | 10 | 3 | 1000000012 |
| Băng Tâm (21) | 10 | 10 | 1000000004 |
| Bình Huyết Linh (Rỗng) (16) | 20 | 3 | 1000000005 |
| Tăng Kinh Nghiệm (7) | 36 | 1 | 1000000008 |
| Dũng Sĩ Lôi Đài (726; game gốc Võ sĩ Lôi Đài) | 30 | 1 | 1000000011 |

Deploy: bản sửa màn Cửa hàng của admin (`PUT /config/shops`, lưu trong database) **thay cả danh sách** `[[shop]]`
(`tuning::Override::Shops`), nên server production đã có bản sửa đó thì không thấy cửa hàng 14 mới của world.toml: mở màn Cửa
hàng, xoá bản sửa (về mặc định) rồi sửa lại, hay thêm cửa hàng 14 vào bản sửa. Không tự gộp cửa hàng world.toml vào bản sửa:
cửa hàng admin đã xoá sẽ hiện lại.

Giá, giới hạn, ô [Đo DT1, DS1]; danh hiệu 726: 30 Lệnh bài, 1 mỗi tuần [Đo DT1, DS1], ô 1000000011 [project đặt: số ô của
game gốc chưa đo], bán từ 08/12 ([Danh hiệu](#danh-hiệu)). Mã cửa hàng 14 [project đặt] (game gốc 0, trùng Vũ khí [Xu]). Mua: Lệnh bài khoá trừ trước, món mua về khoá, trả túi → Shop mới → "Đã mua Đá cấp 5" [Đo
DS1]; hết lượt "Đã hết lượt mua tuần này" [Code 1.2.0]; lượt về đầy 0 giờ thứ Hai [project đặt; game gốc "sáng thứ Hai"].

Client Unity (`ShopWindow`, `ShopRules`, REA ở [hud-windows.md](../../../docs/app/hud-windows.md#cửa-hàng-lôi-đài-giới-hạn-tuần)):
ô hàng có giới hạn tuần ghi "còn/giới hạn" ở góc dưới-phải (trắng viền đen) thay cho số lượng; hết lượt thì "Hết" màu đỏ, hình món
tối đi (×0,45), bấm Mua chỉ báo "Đã hết lượt mua tuần này". Ô của món mua bằng Xu khóa hay bằng vật phẩm có ổ khoá ở góc trên-trái
[project đặt: theo loại tiền, gói Shop không có cờ khoá]. Cửa hàng trả bằng vật phẩm chỉ còn một ô tiền ở chỗ ô Xu: icon Lệnh bài
(`ld_icon_token`) và số Lệnh bài trong túi, tự cập nhật. Ô thông tin: "Giá mua: N" kèm icon Lệnh bài, "Còn mua tuần này: z/A"
(xanh đậm), "Làm mới lượt mua: sáng thứ Hai" (xám). Hộp số lượng không xét số Lệnh bài (như game gốc, server kiểm), chỉ cắt theo
chồng và lượt còn. Sau khi mua, Shop mới vẽ lại cửa sổ, giữ dòng đang chọn. Vật phẩm trả khác 716 dùng icon của chính nó [project
đặt; game gốc chỉ có 716].

### Danh hiệu

Đợt 3 (08/12, giao thức 13): danh hiệu, danh vọng. Đợt 4 (09/12, giao thức 14): Sổ danh hiệu (nhiều danh hiệu, Đeo / Tháo,
hết hạn báo ngay). Luật thuần `crates/core/src/titles/` (`TitleCard`, `grant`, `wear`, `unwear`, `expire_now`, `book`, `active`,
`days_left`), dùng thẻ ở `inventory/use_item.rs`, dáng nhân vật `items::look_of`, gói và đồng hồ hết hạn ở
`crates/server/src/handlers/titles.rs`; `[[arena.titles]]` của world.toml (khoá tuning `arena`, admin sửa được).

| Luật | Game gốc | Server |
|---|---|---|
| Thẻ | 723 Vô địch Đấu trường, 724 Á quân, 725 Hạng ba (thưởng tuần hạng 1–3, "Hạn 7 ngày"), 726 Võ sĩ Lôi Đài (Cửa hàng Lôi Đài, "Hạn 30 ngày kể từ lúc mua"); loại 7, hình `vfx/battle/9288…9291` [Mô tả game, bảng `it1`] | `[[arena.titles]]`: `item` (món dùng) → `title` (mã danh hiệu = mã vật phẩm danh hiệu) trong `days` ngày: 723→723, 724→724, 725→725 7 ngày; 726→726 30 ngày; 737→726 7 ngày (thẻ hạng 4–10 thưởng tuần) [project đặt: 737]; 12 thẻ 804–815 → chính nó 30 ngày, chưa có nguồn phát. Từ 16/12 mọi danh hiệu là của bản làm lại: 723 Đấu Trường Vô Song, 724 Đấu Trường Á Quân, 725 Đấu Trường Quý Quân, 726 Dũng Sĩ Lôi Đài, mã giữ như game gốc ([title-art.md](../../../docs/remake/title-art.md#8-gắn-vào-game)) [chủ game] |
| Dùng thẻ | [Chưa đo] | UseItem như món dùng được: thẻ mất 1, danh hiệu **vào Sổ danh hiệu và được đeo ngay**, báo "Đã dùng <thẻ>: đeo danh hiệu <tên>, còn N ngày" (N làm tròn lên); server gửi Notice, CharacterInfo, BagSlots, Titles [project đặt] |
| Hạn | 726: "kể từ lúc mua" [Mô tả game] | **từ lúc dùng thẻ** [project đặt, chủ game 08/12: "dùng thì có danh hiệu 30 ngày"]; thẻ trong túi không hết hạn |
| Sổ đã có danh hiệu đó, còn hạn | [Chưa đo] | cộng thêm `days` ngày vào hạn còn lại, dù đang đeo hay không; dòng đã quá hạn thì tính lại từ lúc dùng [project đặt] |
| Đang đeo danh hiệu khác | [Chưa đo] | danh hiệu của thẻ được đeo, danh hiệu cũ **ở lại trong sổ** với hạn của nó; báo "Đã dùng <thẻ>: đeo danh hiệu <mới>, còn N ngày; danh hiệu <cũ> vẫn ở trong Sổ danh hiệu" [project đặt] |
| Số danh hiệu | Sổ danh hiệu `com.g.r.sqa` có nhiều danh hiệu, nút Đeo / Tháo; dữ liệu `sqa(đangĐeo, sqb[])`, mỗi dòng `sqb(mã, nhóm, đãCó, hạn, cáchLấy)` [Code 1.2.0, [hud-windows.md](../../../docs/app/hud-windows.md#sổ-danh-hiệu-comgrsqa)] | Sổ là bảng `character_titles` (nhân vật, danh hiệu, hạn; migration 0059), mỗi danh hiệu một dòng. Đang đeo ở `characters.title` (0 = không đeo); `characters.title_until` là bản chép hạn của dòng đang đeo, để dáng nhân vật, CharacterInfo, PlayerInfo không phải đọc sổ [project đặt] |
| Đeo / Tháo | nút "Đeo" / "Tháo" trong sổ [Code 1.2.0]; gói gửi lên [Chưa rõ] | TitleWear. Đeo: danh hiệu có trong sổ, còn hạn ("Đã đeo danh hiệu <tên>"). Tháo (mã 0): danh hiệu ở lại sổ ("Đã tháo danh hiệu <tên>"). Không đổi hạn. Từ chối bằng Notice: chưa có "Bạn chưa có danh hiệu <tên>", mã không phải danh hiệu của `[[arena.titles]]` "Không có danh hiệu này", Tháo khi không đeo "Bạn đang không đeo danh hiệu nào", trong trận "Đang trong trận" (như mặc đồ) [project đặt] |
| Hết hạn | [Chưa đo] | `titles::active` = 0 khi `now ≥ hạn`: dáng nhân vật, CharacterInfo, PlayerInfo gửi 0. Đang online thì server tự báo ngay lúc tới hạn ([Hết hạn báo ngay](#hết-hạn-báo-ngay)); offline thì ở lần vào game kế tiếp. Dòng quá hạn bị xoá khỏi sổ và không bao giờ có trong gói Titles [project đặt] |
| Hiện ở đâu | trên đầu (`sqls.a`), dòng 3 hộp VS ("Đại Hiệp" ở `p45`) [Code 1.2.0, ảnh DT5] | trên đầu (CharacterLabel), dòng 3 hộp VS (tên món danh hiệu) cho cả hai bên khi có, Sổ danh hiệu ([Client Unity](#client-unity-danh-hiệu)) |

Kiểm lúc nạp (`titles::problems`): `item`, `title` có trong bảng vật phẩm, `days` 1–3650 (`DAYS_MAX`), không trùng `item`, món
thẻ không có `use` khác.

```toml
[[arena.titles]]
item = 726        # món dùng
title = 726       # danh hiệu đeo (mã vật phẩm danh hiệu, hình graphic của bảng vật phẩm client)
days = 30
```

<a id="hết-hạn-báo-ngay"></a>

**Hết hạn báo ngay** [project đặt]. Mỗi kết nối giữ `handlers::titles::Watch`: `next` là hạn gần nhất trong sổ, tính lại sau mỗi
thao tác của nhân vật (`session::act_with`) và lúc vào game. Vòng phiên (`router::run`) tự thức dậy đúng lúc đó như Effects và Phúc
lợi: không quét cả server, không có task nền, không giữ khoá qua `.await`. Tới hạn thì một thao tác (`titles::expire_now`) xoá mọi
dòng quá hạn trong một transaction:

- Danh hiệu đang đeo hết hạn: người đeo nhận Notice "Danh hiệu <tên> đã hết hạn", CharacterInfo (danh hiệu 0, hạn 0), Titles; người
  cùng khu nhận PlayerLook không còn danh hiệu.
- Danh hiệu không đeo hết hạn: chỉ gói Titles (sổ đang mở tự vẽ lại), không Notice, dáng không đổi.
- Đang trong trận: người cùng khu nhận PlayerLook ngay (`presence::drop_title`); Notice, CharacterInfo, Titles và việc xoá dòng chờ
  tới lượt vòng phiên đầu tiên sau trận (CharacterInfo không gửi giữa trận, như `gear::refresh`). Xin sổ (Titles) giữa trận vẫn được
  và không có dòng quá hạn.
- Hết hạn lúc offline: CharacterInfo của lần vào game đã không có danh hiệu; ngay sau chuỗi gói vào game là Notice, CharacterInfo,
  Titles và dòng bị xoá.
- Chỉ báo một lần: sau thao tác, `next` tính lại từ sổ đã bỏ dòng quá hạn. Đổi khu, đổi bản đồ không đụng `Watch`; rời game
  (`leave_game`) thì đặt lại.
- Quản trị chỉ sửa sổ khi người chơi offline (hay sau khi đẩy ra), nên hạn mới có hiệu lực từ lần vào game kế tiếp.

Test: `tests/arena_title_tcp.rs` (đồng hồ giả: hết hạn không đeo, đang đeo, lúc offline, giữa trận đánh quái, giữa trận
Khiêu chiến), `handlers/titles.rs`.

<a id="client-unity-danh-hiệu"></a>

**Client Unity.** `CharacterRecord.title` (người khác: đuôi đồ của Players / PlayerEnter / PlayerLook, `RemotePlayerFeed.Look`;
mình: CharacterInfo). `CharacterLabel.ShowTitle` vẽ hình `.fx` của món danh hiệu (`graphic` 9400…9415 trong
`CharacterExtraArt.asset`), động tác 0, căn 33 (giữa + đáy) ở (cx, đỉnh hàng thẻ sứ quân − 2), không có thẻ thì đỉnh tên − 2, nửa
cỡ tấm × 0,85 (`LabelSpec.TitleScale`, chủ game 16/12), bước `Ticks[(tick 40 ms / hold + mã nhân vật) % số bước]` như `sqls.a` (REA:
[character-sprites.md#danh-hiệu-trên-đầu](../../../docs/app/character-sprites.md#danh-hiệu-trên-đầu)). Hộp VS: dòng 3 là tên món danh
hiệu (`VsDialogView.TitleLine`). Sổ danh hiệu khi Online (giao thức 14): mở cửa sổ thì gửi Titles
(`IWorldDataSource.OpenTitles`), hiện ngay bản đang có rồi vẽ lại khi gói về. Mỗi dòng của gói là một danh hiệu đã có, xếp vào nhóm
Chung (`TitleState.ArenaGroup`) với "Cách lấy" là chữ của client (`titles.source.arena`): gói không mang nhóm và cách lấy. Hạn còn
lại = hạn − (giờ máy chủ trong gói + thời gian đã trôi trên máy từ lúc nhận gói) (`TitleBook.LeftMs`), nên đồng hồ máy sai vẫn
đúng. Nút Đeo / Tháo gửi TitleWear (`WearTitle`); sổ chỉ đổi khi gói của server về (`RemoteCharacter.Changed` →
`WorldHud.ServerUpdated` → `TitlesWindow.ServerUpdated`, giữ tab và dòng đang chọn): dùng thẻ, Đeo, Tháo, hết hạn đều vẽ lại sổ
đang mở. Chưa có gói Titles (vừa vào game) thì sổ tạm có dòng đang đeo của CharacterInfo. Offline: sổ giả, Đeo / Tháo đổi tại chỗ
(`MockWorldSource.WearTitle`). Bố cục cửa sổ không đổi.

### Danh vọng

`characters.fame` (migration 0057), `titles::add_fame` (trần 2.000.000.000, `FAME_MAX`).

| Luật | Game gốc | Server |
|---|---|---|
| Thưởng ngày | "+10 danh vọng mỗi ngày" [Thưởng] | `daily_fame` = 10, mọi bậc |
| Thưởng tuần | 100 / 60 / 40 / 30 / 20 theo hạng [Thưởng] | `fame` của mốc thưởng tuần |
| Cộng lúc nào | [Chưa đo] | ngay sau khi thư thưởng vào hòm (lần đầu của khoá thư, nên trả bù hay gửi lại không cộng hai lần), không phải lúc nhận quà trong thư; thư ghi thêm dòng "Danh vọng +N (đã cộng vào nhân vật)". Người đang online nhận CharacterInfo mới [project đặt] |
| Hiện ở đâu | BXH "Xếp hạng Danh vọng" có trong chuỗi của client (`com.mh.sqcu`) [Code 1.2.0]; chỗ hiện trong bảng nhân vật và chỗ mở BXH đó chưa đo | dòng "Danh Vọng" cuối bảng chỉ số của Bản thân (CharacterInfo) và Xem thông tin (PlayerInfo) [project đặt]; tab **Danh vọng** (mã 11) của BXH chung, sau Thủy: nhân vật có danh vọng từ 1, nhiều trước, bằng nhau thì ai đạt trước xếp trên [project đặt] ([ranking.md](ranking.md#tab-danh-vọng)) |
| Dùng làm gì | [Chưa đo] | chưa dùng vào việc gì (chỉ hiện) |

Rủi ro: server tắt giữa lúc thư vào hòm và lúc cộng danh vọng thì mất phần danh vọng của lần đó (thư đã có, khoá thư chặn gửi lại);
lỗi database lúc cộng ghi log `danh vọng`.

**Bản sửa `arena` lưu trước 08/12** (không có `titles`, `fame` của mốc tuần, thẻ trong món): server lấy các khoá thiếu theo
world.toml (`ArenaRules::missing`, `tuning::pinned::arena_applied`): `titles` của world.toml; mốc thiếu `fame` lấy `fame` của mốc
cùng `to` (không có thì cùng vị trí) và thêm thẻ danh hiệu của mốc đó vào món từng bậc nếu chưa có. Khoá có mà rỗng / 0
(`titles: []`, `fame: 0`) là admin chọn, giữ nguyên. Lưu lại bản cũ vẫn không có các khoá đó. Test
`an_old_arena_patch_without_titles_or_fame_takes_world_toml`, `a_new_arena_patch_with_empty_titles_and_zero_fame_is_kept`.

### Còn mở (danh hiệu, danh vọng)

- Danh vọng có thể mất giữa lúc gửi thư (`send_mail`) và lúc cộng danh vọng: hai transaction riêng (xem Rủi ro ở trên).
- Nguồn chữ "Đại Hiệp" dòng 3 hộp VS chưa lần; chỗ game gốc hiện danh vọng và chỗ mở "Xếp hạng Danh vọng" chưa đo (BXH Danh vọng
  của bản làm lại là tab 11 của BXH chung, tự đặt: [ranking.md](ranking.md#tab-danh-vọng));
  mô tả 726 của game gốc ghi "kể từ lúc mua" (bản làm lại: lúc dùng).
- Sổ danh hiệu: gói đọc sổ của game gốc (`com.g.r.sqi.a`) chưa rõ mã và bố cục, gói Đeo / Tháo chưa lần, nên Titles / TitleWear là
  gói của bản làm lại. Sổ của server chỉ có danh hiệu đã có: danh hiệu chưa có (dòng "Chưa có" của game gốc) không hiện khi Online.
  Game gốc có chữ "Đang tải..." / "Chưa tải được Sổ danh hiệu." lúc mở sổ; bản làm lại hiện ngay bản đang có, chưa có hai trạng
  thái đó.
- Hạn còn lại trong cửa sổ Danh hiệu là chữ tĩnh: tính lúc mở và mỗi lần có gói của server, không tự đếm từng phút khi để mở.

### Gói (danh hiệu, danh vọng, giao thức 13)

| Gói | Thêm ở cuối |
|---|---|
| S2C Players / PlayerEnter / PlayerLook | dáng nhân vật (`packets/players.rs`): `u16 danh hiệu` (0 không đeo hoặc hết hạn) sau đuôi đồ |
| S2C CharacterInfo | `u32 danh vọng, u16 danh hiệu, u64 hạn danh hiệu` (ms Unix, 0 khi không đeo) |
| S2C PlayerInfo (Xem thông tin) | đuôi đồ có `u16 danh hiệu` như trên, rồi `u32 danh vọng` ở cuối gói |

Không có gói mới: dùng thẻ là UseItem cũ. Giao thức 13 (README.md, Hello), vector `tests/vectors/protocol.txt` viết lại; deploy
server và Game publish cùng lúc.

<a id="gói-sổ-danh-hiệu"></a>

### Gói (Sổ danh hiệu, giao thức 14)

| Gói | Bố cục |
|---|---|
| C2S 243 Titles | rỗng: xin Sổ danh hiệu. Trả Titles. Dùng được cả trong trận |
| C2S 244 TitleWear | `u16 danh hiệu` (mã vật phẩm danh hiệu; 0 = Tháo). Trả Notice; được thì thêm CharacterInfo, Titles, và PlayerLook cho người cùng khu. Trong trận: Notice "Đang trong trận" |
| S2C 243 Titles | `u64 giờ máy chủ (ms Unix), u16 đang đeo (0 = không đeo), u16 n`, n × `u16 danh hiệu, u64 hạn (ms Unix)`, theo mã tăng dần, chỉ dòng còn hạn. Trả lời Titles; server tự gửi (sau CharacterInfo nếu có) mỗi khi sổ đổi: dùng thẻ, Đeo, Tháo, hết hạn |

**Không gói cũ nào đổi một byte.** Chỉ số phiên bản trong Hello / Welcome thành 14; `tests/vectors/protocol.txt` đổi đúng hai dòng
đó (`000d` → `000e`) và thêm 5 dòng (`c2s Titles`, `c2s TitleWear`, `c2s TitleWear(off)`, `s2c Titles`, `s2c Titles(empty)`) của Sổ danh hiệu,
cùng một dòng `s2c RankingTabs(fame)` (8 tab của BXH chung, [ranking.md](ranking.md#tab-danh-vọng)). Mã
gói [project đặt], trong dải Đấu Trường 240–249 (gói của game gốc chưa rõ). Gói sai bố cục (thừa, thiếu byte): Error rồi đóng kết
nối như mọi gói; mã danh hiệu lạ chỉ là Notice. Client giao thức 13 bị từ chối ở Hello: deploy server và Game publish cùng lúc.

### Khác game gốc có chủ ý (danh hiệu, danh vọng)

- Hạn danh hiệu tính từ lúc **dùng** thẻ, không phải lúc mua (chủ game 08/12).
- Thẻ 737 "Dũng Sĩ Lôi Đài (7 ngày)" cho hạng 4–10 thưởng tuần (game gốc ghi "Top 10 có thẻ" mà bảng vật phẩm chỉ có thẻ hạng 1–3).
- Sổ danh hiệu của server chỉ có danh hiệu đã có, còn hạn; sổ game gốc có cả dòng chưa có (`đãCó` = false) và chữ "Cách lấy"
  trong dữ liệu. Nhóm (Chung) và "Cách lấy" do client đặt.
- Danh vọng cộng ngay khi thư vào hòm, thư có thêm dòng báo.
- BXH Danh vọng là một tab của BXH chung (mã 11); game gốc có chuỗi "Xếp hạng Danh vọng" nhưng chưa đo chỗ hiện.

### Gói

| Hướng | Gói | Bố cục |
|---|---|---|
| C2S 240 | ArenaStatus | rỗng (như `c2s/1269 07` client gửi khi vào M29) |
| C2S 241 | ArenaLeaveQueue | rỗng: như dòng "Rời hàng chờ" (nút Rời hàng của tab Đấu) |
| C2S 242 | ArenaSignup | rỗng: như dòng "Báo danh" (nút Báo danh của tab Đấu; game gốc gửi `c2s/57 (0, "M29", 168)` thẳng từ tab). Cùng điều kiện với dòng đó (cấp ≥ 30, phiên đang mở, không trong trận: router trả "Đang trong trận") trừ khoảng cách tới Lôi Đài Quan; ngoài M29 chỉ Notice "Chỉ báo danh được trong Đấu Trường" [Suy luận]. Hộp thoại NPC đang mở giữ nguyên. Trả ArenaStatus rồi Notice như dòng 0 |
| S2C 240 | ArenaStatus | `u8 trong hàng, u32 giây đã chờ (0 khi không trong hàng), u8 bậc (0 dưới cấp 30), u32 điểm, u32 hạng (0 chưa có), u16 trận hôm nay, u16 trận cần cho thưởng ngày, u16 trận tuần, u16 trận cần để xếp hạng tuần, u64 giờ mở, u64 giờ đóng, u8 đang mở` (như `0x07` / `0x69`; giờ ms Unix của phiên đang mở, ngoài phiên là phiên kế, 0 0 khi lịch rỗng) |
| S2C 241 | ArenaMatchFound | `u8 bậc`, đối thủ như một người của Players, `u32 điểm đối thủ, u32 điểm của mình` (như `s2c/1112` + thẻ đối thủ) |

Dòng NPC (TalkNpc 168, NpcChoose 0–3): Báo danh, Rời hàng chờ, Điểm của tôi, Bảng xếp hạng. BXH dùng RankingTabs, RankingList,
RankingTab như [ranking.md](ranking.md), với tab 7–10. Giao thức 8 từ khi có các gói này (README.md, Hello): WatchList thêm
cờ xếp hạng và bậc, nên vector WatchList / Hello trong `tests/vectors/protocol.txt` viết lại. Đây là lần tăng giao thức đã chấp nhận:
deploy server và Game publish cùng lúc. Mã bậc trên dây và trong database giữ 1–4 (`rk::Bracket::id`), thứ trong `days` giữ
1–7 (`rk::Weekday`).

<a id="client-unity-xếp-hạng"></a>

### Client Unity

Bố cục và số đo REA: [hud-windows.md#tab-đấu](../../../docs/app/hud-windows.md#tab-đấu).

- Vào M29: ArenaStatus (C2S 240); tab "Đấu" hiện "Đang tải..." tới khi có. Đồng hồ "còn m:ss" và "Tìm đối thủ... m:ss" client tự đếm
  từ giờ nhận gói, nên server chỉ gửi ArenaStatus khi trạng thái đổi.
- Nút Báo danh của tab: ArenaSignup (C2S 242), như `c2s/57 (0, "M29", 168)` game gốc gửi thẳng từ tab; đứng đâu trong M29 cũng được.
- Nút Rời hàng: ArenaLeaveQueue (C2S 241).
- ArenaMatchFound được giữ tới DuelStart của đúng đối thủ: trận đó mở hộp VS ngay (không chờ 10 tick), đối thủ ở tấm trên, HUD vẫn
  hiện, tên đủ (thu nhỏ chữ khi tràn tấm) [Suy luận, theo ảnh `p45`].
- Số chấm "Hôm nay" theo trận mỗi ngày server gửi (tối đa 5) [Suy luận].
- Dòng Danh sách trận vẽ khiên `ld_kind_free` (tự do) hay `ld_rank_<bậc>` (xếp hạng), từ hai byte cuối của dòng.
- RankingTabs toàn tab 7–10 không thay tab chung: RankingList đầu tiên sau đó mở cửa sổ BXH ở tab đó, chỉ 4 tab, hàng tab cuộn cho
  tab đó nằm trọn; nút cúp vẫn gửi RankingOpen với tab chung (0–6 và 11 Danh vọng, [ranking.md](ranking.md#tab-danh-vọng)). Cột số mọi tab nhóm nghìn "1.012" [Suy luận].

Các giá trị client chọn khi binary và ảnh máy chưa chốt: [hud-windows.md#suy-luận-tab-đấu](../../../docs/app/hud-windows.md#suy-luận-tab-đấu).

### Cấu hình

```toml
[arena.ranked]
days = [1, 2, 3, 4, 5, 6]  # 1 thứ Hai … 7 Chủ nhật; [] tắt: bốn dòng báo "chưa mở"
start = "20:00"
minutes = 45
start_points = 1000
k = 20                     # Elo, project đặt
gap = 50                   # ghép: chênh điểm lúc vào hàng, project đặt
gap_per_sec = 10           # cộng mỗi giây chờ
gap_max = 1000
requeue_secs = 5
miss_limit = 3
daily_matches = 3
daily_fame = 10            # danh vọng mỗi ngày đủ trận (0–1.000.000), xem Danh vọng
week_matches = 15
week_opponents = 5         # thưởng tuần: đối thủ khác nhau, xem Thưởng tuần
daily_rewards = [          # bậc 1–4
  { xu_khoa = 800, items = [[716, 3]] },
  { xu_khoa = 1300, items = [[716, 3]] },
  { xu_khoa = 2000, items = [[716, 3]] },
  { xu_khoa = 2800, items = [[716, 3]] },
]
signup_label = "Báo danh"
leave_label = "Rời hàng chờ"
points_label = "Điểm của tôi"
board_label = "Bảng xếp hạng"
```

Kiểm lúc nạp (`ranked::problems`): thứ 1–7 không trùng, giờ đúng `HH:MM` (hai chữ số ASCII mỗi bên, giờ 0–23, phút 0–59:
"+2:00", "2:000", "8:00", "24:00" đều sai), phiên 1–1439 phút, `start_points` 1–1.000.000, `k`
1–1000, `gap_max` ≥ `gap`, `requeue_secs` ≤ 3600, `miss_limit` và `daily_matches` từ 1, đúng 4 phần thưởng ngày với món có thật,
bốn chữ dòng không rỗng. `[arena]` của world.toml ghi đủ các số mặc định trên (test `builtin_arena_is_m29_with_measured_numbers`).

### Server làm thế nào

- `Duels::ranked` (`Ranked`): dưới một khoá `RankedState` có `wants` (người muốn được ghép), hàng chờ (`rk::Queue`), danh sách tự
  vào lại (mã, lúc), phiên đang mở. Thứ tự khoá: `Duels::state` rồi khoá xếp hạng, khoá xếp hạng rồi `presence`; không `.await`
  dưới khoá. `results` (khoá tokio) cho mỗi lần đọc–ghi điểm sau trận một lúc một trận; `pay_session` cũng đọc điểm và chọn người
  dưới khoá này, rồi nhả khoá mới gửi thư.
- `wants` là nơi duy nhất trả lời "người này có muốn được ghép không": báo danh thêm vào (`RankedState::wish`, mỗi lần một số
  mới); mọi đường bỏ ra đi qua `RankedState::drop_wish`, bỏ cùng lúc khỏi `wants`, hàng chờ và danh sách tự vào lại: `forget`
  (Rời hàng, rời Đấu Trường, rời game, bận lúc nhận trận), bỏ trận / lỡ đủ lượt (`settle`), người không còn ở Đấu Trường lúc ghép
  hay lúc tới hạn vào lại, nhân vật không còn trong database; đóng phiên bỏ hết (`drop_all`). Hàng chờ và danh sách tự vào lại
  luôn là tập con. Bên bỏ trận: `finish` ghi số lần báo danh lúc trận hết, `settle` chỉ bỏ nếu vẫn là lần đó (báo danh lại trong
  lúc lưu thắng thua, ghi điểm là mong muốn mới, giữ trong hàng) [project đặt]. Mọi đường
  đưa người vào hàng hay mở trận kiểm `wants` ngay lúc làm, dưới cùng khoá với quyết định: `back`, `requeue_due` (sau khi đọc
  điểm), `settle` (đưa vào danh sách tự vào lại), và `arena::start` (dưới khoá `Duels::state` lồng khoá xếp hạng, cùng với việc
  còn ở Đấu Trường).
- Sửa lịch giữa phiên (`tick`): phiên mới theo lịch còn trùm lúc này, chồng lên phiên đang chạy và cùng ngày thì nhận làm phiên
  đang chạy (giờ đóng mới), không báo "đã đóng", không trả thư; ArenaStatus mới cho người ở Đấu Trường. Phiên mới không trùm lúc
  này, không chồng lên hay khác ngày thì đóng phiên cũ (trả thư) rồi mở phiên mới như thường [project đặt].
- Việc chạy nền `ranked::run` (mỗi 250 ms, đồng hồ `Shared::clock`): phát hiện mở/đóng phiên, đưa người tới hạn vào lại hàng, bỏ
  người đã rời Đấu Trường hay rời game khỏi hàng, ghép (`Queue::pairs`, chỉ người không bận), rồi `arena::start(shared, None, …)`
  mở trận như khi đồng ý lời mời: người chờ lâu hơn là bên 0 (người mời), cả hai vào `joining` dưới cùng một khoá; kết nối của
  họ nhận trận ở `adopt`. `start` kiểm lại ngay trước khi gửi gì: cả hai còn trong `wants` và còn ở Đấu Trường (không thì như đã
  rời), không đang đánh quái (`presence.battle`). Mở không được (rời hàng hay rời Đấu Trường từ lúc ghép, vừa vào trận khác hay
  trận quái, rời game, vừa lên bậc khác) thì bỏ cặp; ai còn online, còn ở Đấu Trường, còn trong `wants` và chưa đứng lại trong
  hàng về lại hàng, giữ lúc vào hàng (`ranked::back`).
- Lên bậc lúc đang chờ: mỗi nhịp `matchmake` so bậc theo cấp hiện tại với bậc của chỗ trong hàng; khác thì bỏ khỏi hàng bậc cũ,
  đọc điểm bậc mới rồi vào hàng bậc mới, giữ lúc vào hàng. `start_match` cũng từ chối cặp có người không còn ở bậc của cặp.
- Lỗi database lúc đọc nhân vật (`start_match`), đọc điểm lúc tự vào lại hàng (`requeue_due`) hay lúc chuyển bậc: ghi log và
  cho người đó (còn trong `wants`) thử lại sau `RETRY_MS` = 5 giây qua danh sách tự vào lại (`Rejoin`, giữ lúc vào hàng), không
  ghép lại cặp đó mỗi nhịp. Nhân vật không còn trong database: người đó ra khỏi `wants`, người kia về hàng ngay.
- Nhận trận lúc đang đánh quái (`adopt`, có `conn.fight`: vừa vào trận quái giữa lúc ghép và lúc kết nối nhận trận): trận khiêu
  chiến tự do vẫn tính người đó đầu hàng; trận xếp hạng thì huỷ (`arena::cancel`): không điểm, không tính trận, không cộng thắng
  thua; bên kia (và người xem) nhận BattleEnd thắng không thưởng, bên kia thêm Notice "Đối thủ không vào trận, trận không tính
  điểm" rồi
  về lại hàng nếu còn đủ điều kiện (`ranked::cancelled` → `back`, giữ lúc vào hàng cũ: `RankedMatch::since`); bên bận không bị
  trừ, ra khỏi hàng (`forget`) [Suy luận, project đặt]. Đây là đường huỷ duy nhất; Flee trong trận xếp hạng ở lượt nào cũng là bỏ
  trận (`finish`).
- Lỡ lượt: `Live::missed` đếm mỗi bên trong `arena::timeout` (chỉ trận xếp hạng); đủ thì đặt `Live::forfeit` và `finish`.
- `finish` chốt kết quả dưới khoá `Duel::live` một lần (`ranked::Outcome`: thắng thường, đầu hàng / rớt mạng, lỡ đủ lượt; bàn cờ
  có kết quả thì luôn là thắng thường) và đưa đúng kết quả đó cho `ranked::settle`, không đọc lại `Live::forfeit`. `timeout` bỏ qua
  khi bàn cờ đã có kết quả.
- `finish` gọi `ranked::settle` sau BattleEnd: đọc điểm hai bên (tuần, bậc của trận), `rk::apply` = `rk::deltas` (thường hay kết
  thúc sớm: đầu hàng, rớt mạng, lỡ đủ lượt) rồi `Standing::record` (điểm, điểm cao nhất tuần + lúc đạt, trận hôm nay theo ngày của
  phiên, trận tuần, đối thủ) cho bên tính trận, `Standing::forfeit` (chỉ điểm) cho bên bỏ, lưu hai dòng chung một lần
  (`ranked::record` → `arena_save_pair`: PostgreSQL một giao dịch, bộ nhớ một khoá; lỗi thì không dòng nào đổi, chỉ log), bỏ BXH
  đã giữ của bậc đó, rồi (còn giữ `results`) xét phiên đã đóng chưa: phiên `run` đang giữ (`RankedState::session`) cùng ngày với
  phiên của trận thì theo giờ đóng của phiên đang giữ (lịch sửa giữa phiên đã được nhận làm phiên này); không có hay khác ngày
  (xếp hạng tắt, phiên đã đóng) là đã đóng, trả thư thưởng ngày ngay (cùng khoá thư theo ngày nên không trùng thư của `close`). Bên đã lên bậc khác bậc của trận (cấp lúc ghi) thì không ghi dòng của bên đó: không bao giờ ghi điểm vào bậc không
  phải bậc hiện tại; bên kia vẫn được ghi. Lỗi đọc hay ghi vẫn gửi ArenaStatus và cho người ở lại vào lại hàng (không thư).
  ArenaStatus sau trận gửi sau khi đã đưa người ở lại vào danh sách tự vào lại, nên gói đầu tiên đã báo trong hàng.
- Đóng phiên (`close`): tin chạy, ArenaStatus, rồi với mỗi bậc đọc `arena_entries` của tuần, ai đủ trận trong ngày của phiên thì
  `rk::daily_mail` → `send_mail` (khoá thư chống gửi hai lần) → MailNew cho người online (`pay_session`). `pay_session` báo trả
  xong hay chưa (lỗi đọc điểm, lỗi gửi thư); chưa xong thì phiên vào `RankedState::unpaid`, `tick` thử lại mỗi phiên sau
  `RETRY_MS`, bỏ khi phiên đã đóng quá `CATCH_UP_DAYS` ngày (`rk::still_owed`). Trận hết sau lúc đóng mà gửi thư lỗi cũng vậy.
- Trả bù: nhịp đầu tiên **có xếp hạng bật** của `run` (`RankedState::caught_up`; tắt lúc server lên thì chờ tới lúc bật) gọi
  `pay_session` cho mọi phiên của `rk::recent_closed` (đóng trong
  `CATCH_UP_DAYS` = 7 ngày, kể cả tuần trước). Điểm tuần chỉ giữ ngày của trận cuối, nên mỗi người được bù nhiều nhất phiên cuối
  cùng mình đánh; phiên đã trả rồi thì khoá thư (`mail_keys`, còn cả khi thư đã xoá) chặn. Phiên trả bù lỗi vào `unpaid` như lúc
  đóng.
- Lưu: `ArenaStore` (`arena_standing`, `arena_save`, `arena_save_pair`, `arena_entries(tuần, bậc)`, `arena_rank(tuần, bậc, mã)`:
  đếm người có trận tuần đó mà điểm cao nhất hơn, bằng thì đạt trước, rồi mã nhỏ hơn), một dòng mỗi nhân vật (tuần trước bị ghi
  đè khi có trận tuần mới).
- Test: `crates/server/src/handlers/arena/tests.rs` (bên bỏ trận báo danh lại trong lúc ghi điểm vẫn trong hàng, không báo danh lại thì ra khỏi `wants`, hàng chờ, chỗ chờ tự vào lại; lỗi database lúc đóng phiên hay trả bù: thử lại sau 5 giây trả đúng một thư, quá 7 ngày thì bỏ (`MemoryStore::fail_arena_entries`, feature `fail-points` chỉ bật trong test); ArenaSignup lúc Đấu Trường tắt báo "chưa mở" trước điều kiện bản đồ; sửa lịch giữa phiên: nhận phiên mới, không đóng, đúng một thư lúc đóng thật và trả lại phiên cũ không gửi thêm; trận hết 10 ms trước lúc đóng, nhịp đóng phiên chạy giữa chừng: đúng một thư
  dù bên nào lấy khoá trước; cặp không mở được trận chỉ đưa về hàng người còn online, còn ở Đấu Trường, còn trong `wants`, chưa
  đứng lại trong hàng; rời hàng ngay sau khi được ghép hay rời Đấu Trường thì `start` không mở trận, người kia về hàng giữ lúc vào
  hàng; rời hàng giữa lúc nhả trận và lúc ghi điểm thì không tự vào lại; rời game xoá `wants`; trận xếp hạng nhận lúc đang đánh
  quái thì huỷ không điểm, bên kia về hàng giữ lúc vào hàng cũ, bên bận ra khỏi `wants`; thắng trên bàn cờ cùng lúc lượt lỡ thứ 3
  vẫn là thắng thường (Elo ±10, cả hai tính trận) và hết giờ lượt sau khi có kết quả không bỏ lượt; nhân vật không còn thì thôi
  muốn, người kia về hàng; lên bậc lúc chờ thì chuyển hàng, cặp theo bậc cũ không mở; trận không ghi đè dòng bậc thật của người đã
  lên bậc; trận hết sau khi `run` đóng phiên sớm vẫn trả thư; ArenaSignup và RankingTab 7–10 khi Đấu
  Trường tắt; trả bù chờ tới khi xếp hạng bật), `tests/arena_store.rs` (`arena_save_pair` ghi đủ hai dòng, `arena_rank` khớp
  `rk::rank_of` với điểm bằng nhau, chưa có trận, bậc khác; bộ nhớ, và PostgreSQL khi có `TEST_DATABASE_URL`), `crates/core/src/arena/ranked/tests.rs` (lên bậc giữa phiên giữ trận trong ngày, bậc, lịch và giờ Việt Nam, phiên kế, Elo, kết thúc sớm (bên bỏ không
  tính trận), phiên qua nửa đêm Chủ nhật giữ tuần và ngày lúc mở, tuần mới, đổi bậc, điểm
  cao nhất và lúc đạt, BXH và hạng, ghép theo chênh điểm và giờ chờ, lỡ lượt, thưởng ngày một lần), `tests/arena_ranked_tcp.rs`
  (đồng hồ giả, 5 nhân vật qua TCP: báo danh ngoài phiên và dưới cấp 30, rời hàng khi không trong hàng, Điểm của tôi, mở phiên,
  báo danh / rời / báo danh lại, ghép hai người bậc 30-50 với ArenaMatchFound trước DuelStart và tin chạy, lỡ lượt (báo lượt 2, thua
  lượt 3) và Elo ±10, tự vào lại hàng sau 5 giây (người treo máy thì không), đầu hàng hai chiều (một lần ngay trước lượt đầu: vẫn
  là bỏ trận; bên ở lại 0 điểm, trận không tính cho bên bỏ), trận 4 hết bình thường tính cho cả hai và rời hàng giữa trận thì không tự vào lại, BXH tab 7–10
  và RankingTab, BXH chung vẫn 0–6 và 11 (Danh vọng), khiêu chiến tự do trong phiên không đổi, danh sách trận có cờ xếp hạng và bậc 2, đóng phiên:
  tin chạy, trạng thái mang phiên kế, đúng một thư cho người đủ 3 trận, không thư cho người 1 trận, trận dở lúc đóng vẫn tính,
  hết phiên không vào lại hàng; giây đã chờ: 0 lúc vào hàng, 7 sau 7 giây, 0 khi đã ghép, 0 khi tự vào lại hàng; trả bù thư
  sau khi lên lại (server không thấy đóng phiên, server lên sau 20:45 trả đúng một thư, lên lại lần nữa không gửi lại, người 2 trận
  và phiên quá 7 ngày không có thư); bộ nhớ, và Postgres khi có `TEST_DATABASE_URL`; phần Postgres của hai test chạy lần lượt vì cùng tuần giả và cùng database, tên nhân vật giữ trong 15 ký tự).

## Cấu hình

Từ 08/12 sửa lúc chạy bằng khoá `arena` (màn Đấu Trường, [admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)): bản đồ, NPC, chỗ, chữ dòng menu,
`duel_level`, `invite_secs` (client Unity giữ 10 và 20) chỉ sửa trong world.toml; lời `rules_text`, `reward_text` phải sửa
cùng lúc với số (cảnh báo khi chưa).

```toml
[arena]
map = 29
enter_npc = 111          # Vệ Binh Lê Dũng
enter_label = "Vào Đấu Trường"
enter_x = 392
enter_y = 544
leave_npc = 170          # Người Dẫn Đường
leave_label = "Rời Đấu Trường"
leave_map = 1
leave_x = 1183
leave_y = 704
judge_npc = 168          # Lôi Đài Quan: Luật, Thưởng, Danh sách trận đấu
matches_label = "Danh sách trận đấu"
duel_level = 10
invite_secs = 20
cooldown_secs = 30
rules_text = "…"         # nguyên văn s2c/0 (DT1)
reward_text = "…"

[arena.first]            # ai đi trước (#ai-đi-trước), sửa được ở admin
duel = "agility"         # agility | level | coin
ranked = "agility"
cap = 80                 # theo Thân Pháp: một bên tối đa 80 %, bên kia ít nhất 20 %

[arena.prize]            # #phần-thưởng-khiêu-chiến, sửa được ở admin
enabled = false          # hiện trong game
xu = true
kim = true
fee_percent = 10
xu_min = 1_000
xu_max = 1_000_000
kim_min = 10
kim_max = 1_000
per_day = 10
```

`map = 0` tắt Đấu Trường: dòng NPC báo "chưa mở", lời mời báo "Đấu Trường chưa mở".

## Server làm thế nào

- Lời mời của cả server nằm ở `Shared::duels` (`arena::Invites` dưới một khoá, không `.await` dưới khoá). Trận là một
  `Arc<Duel>` có khoá riêng cho trận; không có task riêng. Người được mời gắn trận vào kết nối của mình lúc đồng ý; người mời nhận ở
  đầu vòng của `router` (`arena::adopt`) sau khi DuelStart đánh thức kết nối.
- `start` kiểm lại cả hai bên và ghi họ vào `fighting` (người mời cả vào `joining`) trong **một** lần khoá `Duels::state`, sau mọi
  `.await` của `answer`: một người không thể ở hai trận, `joining` không bị ghi đè, `finish` không bỏ người đang ở trận khác.
- Rời game: `abandon` (trước khi bỏ phiên) ghi nhân vật vào `leaving`, bỏ lời mời, tính đầu hàng trận đang đánh hay trận đang nằm ở
  `joining`; `left` (sau khi phiên đã bỏ khỏi `presence`) xoá dấu. `start` không mở trận khi người mời ở `leaving` hay không còn
  trong `presence`, nên không trận nào nằm lại ở `joining` của kết nối đã đi.
- Trong trận khiêu chiến, đổi `[gear]` lúc chạy không gửi CharacterInfo, Equipment, Bag giữa trận (như trận quái); trận xong mới
  gửi (`gear::refresh`, `Conn::in_battle`).
- Mọi gói của trận gửi cho cả hai qua `presence.send_to`; nước của ai thì kết nối người đó xử lý dưới khoá của trận. Hết giờ lượt:
  kết nối nào thức trước xử lý (`arena::timeout`). Hết trận: `finish` gửi BattleEnd, cộng thắng thua (`Store::update_player`), gửi
  CharacterInfo, rồi báo cả hai kết nối bỏ trận (`watch`).
- Trong trận khiêu chiến, `Conn::in_battle()` đúng như trận quái: chặn đi lại, qua cổng, Chợ trời, Hòm thư, Tự động…; chat
  trong trận đi qua BattleChat (`arena::chat`: khoá `Duel::live` rồi `presence`, như `broadcast`).
- Xem trận (`handlers/arena/spectate.rs`): trận đang đánh nằm ở `State::running`, người xem ở `State::watching` (nhân vật → mã
  trận) và `Live::watchers`, người mở cửa sổ ở `State::listeners`. Thứ tự khoá như trên: `Duels::state` rồi `presence`,
  `Duel::live` rồi `presence`, không giữ `state` và `live` cùng lúc. Vào xem: ghi `watching` dưới khoá `state` (kiểm bận và
  `arena::watch_check`), rồi dưới khoá `live` thêm vào `watchers` và gửi WatchStart; trận vừa hết (`over`) thì bỏ dấu và báo
  "Trận đấu đã kết thúc"; vào được rồi mới bỏ lời mời của mình (khoá `state` lần nữa). WatchMatch thêm (`listed`): lấy người
  nhận dưới khoá `state` rồi nhả, dựng dòng và gửi ngay dưới khoá `live` (chưa `over`), nên mọi dòng thêm tới trước dòng bỏ của
  `finish`. `broadcast` gửi bản của người mời cho `watchers` cùng lúc với hai người đánh. `finish` lấy hết `watchers`
  lúc đặt `over`, gửi BattleEnd, bỏ dấu `watching`, gửi WatchMatch bỏ; kết nối người xem thức dậy nhờ `done` của trận
  (`viewer_ended` trong `router`) rồi bỏ `Conn::watch`. Rời game: `abandon` bỏ người xem khỏi trận và khỏi `listeners`.
  `Conn::in_battle()` đúng cả khi đang xem.
- Test: `crates/core/src/arena/tests.rs` (kiểm lời mời, chờ mời lại, hết hạn theo giờ, tự từ chối lúc hết hạn, ai đi trước),
  `crates/core/src/battle/tests.rs` (`pvp_*`), `crates/server/src/handlers/arena/tests.rs` (lời mời chéo, hai người cùng đồng ý,
  người mời rời game trước khi nhận trận), `tests/arena_tcp.rs` (tự từ chối lúc hết hạn với đồng hồ giả; ba nhân vật qua TCP:
  vào/ra bằng NPC, Luật, mời ngoài Đấu Trường, tự mời, dưới cấp 10, từ chối, chờ mời lại, trả lời lời mời đã hết, đang bận, không
  kỹ năng, không bình, hết giờ lượt, nước tới hai phía khớp CRC, đầu hàng, rớt mạng là thua, thắng thua lưu lại;
  server dừng giữa trận: `stopping_the_server_*` trong `handlers/arena/tests.rs` (xếp hạng, Tàn Sát chưa nhận trận, kết quả đã
  có thì giữ), `tests/shutdown_tcp.rs` (`stopping_mid_prize_duel_refunds_both_sides`, `stopping_mid_ranked_match_writes_no_points`),
  `tests/clan_war_tcp.rs` (`stopping_mid_slaughter_duel_scores_nothing`);
  `arena_prize_duels_*`: phần thưởng tắt, sai số, thiếu tiền, trừ và trả, rớt mạng, ví đầy, hết lượt, hoàn lúc khởi động, lịch sử đồ; bộ nhớ, và
  Postgres khi có `TEST_DATABASE_URL`), `tests/arena_watch_tcp.rs` (xem trận: cửa sổ từ Lôi Đài Quan, trận không cho xem,
  trận mới và số người xem, xem ngoài Đấu Trường, ảnh chụp lúc đầu và giữa trận khớp bàn, gói lượt giống của người mời, người xem
  bận, thôi xem, người xem rớt mạng, người đánh rớt mạng và đầu hàng, đóng cửa sổ).
