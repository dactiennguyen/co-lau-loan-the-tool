# Đấu Trường và Khiêu chiến

Luật thuần ở `crates/core/src/arena/` (`[arena]` của world.toml, vào/ra, kiểm lời mời, chờ mời lại, ai đi trước), sát thương
người đánh người ở `crates/core/src/battle/pvp.rs`, gói ở `crates/server/src/packets/arena.rs`, nối với kết nối ở
`crates/server/src/handlers/arena/`. Client Unity: `games/Assets/Games/Core/Arena/` (gói, `RemoteDuel`), trận qua
`RemoteBattleSession` (gói DuelStart, và WatchStart khi xem), hai hộp ở `Runtime/UI/Screens/World/Hud/Windows/DuelInvite.cs`,
cửa sổ "Trận đang diễn ra" ở `Hud/Windows/ArenaMatches.cs`.

Số đo của game gốc: [20-dau-truong](../../../docs/app/events/20-dau-truong.md) (phiên **DT1** vào/ra và NPC, **DT2** trận khiêu
chiến, **DT3** lời mời lạ, hết hạn, chờ mời lại, **CS1** và **PK1** sát thương; mục "Khiêu chiến tự do" có trong bản của nhánh
chính, 04/12). Nhãn: **[Đo]** đo trên game gốc, **[Code]** đọc từ binary client 1.2.0, **[Suy luận]**, **[Chưa đo]** / **[Chưa đo
đủ]**; "project đặt" là luật riêng của server này.

Không có: Báo danh, hàng chờ, ghép trận, điểm, bảng xếp hạng, danh sách trận của Đấu Trường xếp hạng (mở 20:00–20:45 ở game gốc,
chưa đo được một trận của chính mình); cửa hàng Lôi Đài (bảng món đã đo nhưng chưa mua thử lần nào); "Vào doanh trại" của Vệ Binh
(cần sứ quân, bản làm lại chưa có).

## Map và NPC

| Luật | Game gốc | Server |
|---|---|---|
| Map | M29 "Đấu Trường" 2048 × 704, tileset 17, nền 10019 và 10055, không cổng, không quái [Đo DT1] | `data/maps/M29.bin` (bản ghi `s2c/11` đã ở dạng CLMP), `[[map]] 29` trong khối viết tay của world.toml |
| Vào | Vệ Binh Lê Dũng (111, M1): "Ngươi muốn về doanh trại của sứ quân hay vào Đấu Trường?" [Vào doanh trại, Vào Đấu Trường, Đóng]; vào không mất phí [Đo DT1] | dòng `enter_label` của `enter_npc` (bỏ "Vào doanh trại"); tới `enter_x`, `enter_y` = (392, 544): chỗ sinh của `s2c/11` (384, 512) cộng (8, 32) như khi qua Bản đồ thế giới [Suy luận] |
| Cấp để vào | `s2c/1274` ghi cấp 30 cho map M29 [Đo], chưa thử vào bằng NPC khi dưới 30 [Chưa đo] | không chặn |
| Ra | Người Dẫn Đường (170): "Ngươi muốn rời Đấu Trường?" [Rời Đấu Trường, Đóng], về M1 cạnh Vệ Binh [Đo DT1] | về `leave_map` 1 ở (1183, 704): chân Vệ Binh [Chưa đo đúng điểm] |
| Lôi Đài Quan (168) | 6 dòng, "Luật và Thưởng" mở menu con [Luật, Thưởng, Đóng], mỗi dòng trả một đoạn chữ dài [Đo DT1] | Luật và Thưởng: NpcSay đúng chữ đo (`rules_text`, `reward_text`) với nút OK; "Danh sách trận đấu" (`matches_label`): NpcClose rồi WatchList mở cửa sổ ([Xem trận](#xem-trận)); các dòng xếp hạng: "chưa mở" như mọi dòng chưa làm |
| Thương nhân Lôi Đài (169) | [Cửa hàng Lôi Đài, Đóng] | Cửa hàng: "chưa mở" |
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
| Đi trước | bên cấp 121 đi trước bên cấp 105 cả 5 trận, không theo ai mời hay ai sẵn sàng trước [Đo DT2, DT3; chưa tách được cấp, mã nhân vật hay chỉ số] | bên cấp cao hơn (`arena::first`); bằng cấp thì bốc [Chưa đo] |
| Lượt | 30 giây; hết giờ chỉ chuyển lượt, không xử thua [Đo DT2] | `[battle] turn_secs`; hết giờ: BattleSkip cho cả hai |
| Kỹ năng | Không dùng kỹ năng: hộp Kỹ năng trống [Đo DT2] | cờ `no_skills`: BattleSkill bị từ chối "Trận này không dùng kỹ năng" |
| Bình | luật Đấu Trường xếp hạng: "Không dùng bình trong trận" [Đo DT1, chữ Luật]; khiêu chiến tự do [Chưa đo] | chặn: "Không dùng bình trong trận khiêu chiến" [Suy luận] |
| `c2s/47` | trước mỗi nước client gửi ô đầu, đối thủ nhận `s2c/47` [Đo DT2] | không có (không ảnh hưởng nước đi: bot không gửi vẫn đi được) |
| Hao độ bền | [Chưa đo] | không hao |
| Thưởng | THẮNG / THUA, 0 Xu, 0 EXP, Điểm Phạt 0 [Đo DT2] | BattleEnd 0 EXP, 0 Xu; không quà, không đồ rơi, không nhiệm vụ |
| Đầu hàng | người đầu hàng về map ngay, người thắng nhận THẮNG; đầu hàng tính thua [Đo DT2, DT3] | Flee: người đầu hàng nhận BattleEnd bỏ chạy, người kia thắng; tính thua |
| Rời game giữa trận | [Chưa đo] | tính đầu hàng [project đặt], kể cả người mời rời game ngay sau khi người kia đồng ý, trước khi kết nối của họ nhận trận |
| Thắng / thua | bộ đếm của khiêu chiến, hiện trong lời mời [Đo DT2] | `characters.duel_wins`, `duel_losses` (migration 0042) |
| Cho xem | trận được đưa vào danh sách xem; dòng chạy "[Đấu trường] A (Lv.x) đang thi đấu với B (Lv.y)" [Đo DT1, Code] | gửi đúng dòng đó lên kênh server; trận hiện trong "Danh sách trận đấu" và xem được ([Xem trận](#xem-trận)) |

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
| Trận trong danh sách | trận khiêu chiến cho xem (Luật: "Trận cho xem sẽ được báo khắp nơi và hiện ở Danh sách trận đấu") [Đo DT1] | trận có cờ `watch` đang đánh, mọi khu; trận không cho xem không hiện và không xem được ("Trận đấu đã kết thúc") |
| Một dòng | mã trận, hai bên (id, tên, cấp), số giây đã đánh, số người xem, cờ không kỹ năng [Code `com.mh.u.sqe`; 2 byte cuối của mẫu DT1 chưa rõ] | MatchRow: cùng các trường, mã nhân vật u64 |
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
| S2C 222 | DuelStart | `u64 mã trận`, đối thủ như một người của Players, `u8 không dùng kỹ năng, u8 cho xem`, rồi đúng bố cục BattleStart (spawn 0, mã quái 0, tên và cấp đối thủ, hình 0) |
| C2S 222 | WatchList | `u8 lệnh`: 0 làm mới (trả WatchList mở = 0; chỉ ở Đấu Trường, ngoài đó trả Notice), 1 đóng cửa sổ (thôi nhận WatchMatch) |
| C2S 223 | WatchStart | `u64 mã trận` |
| C2S 224 | WatchLeave | rỗng |
| S2C 223 | WatchList | `u8 mở cửa sổ, u16 n`, n × trận. Trận: `u64 mã, u64 mã người mời, str tên, u16 cấp, u64 mã người được mời, str tên, u16 cấp, u32 giây đã đánh, u16 số người xem, u8 không dùng kỹ năng` |
| S2C 224 | WatchMatch | `u8 loại`: 0 thêm hay đổi + một trận, 1 bỏ + `u64 mã trận` |
| S2C 225 | WatchStart | `u64 mã trận`, người mời rồi người được mời như hai người của Players, `u8 không dùng kỹ năng, u32 giây đã đánh, u8 giây còn lại của lượt`, rồi đúng bố cục BattleStart nhìn từ phía người mời (tên và cấp người được mời, kiểu trận 9) |

Sau DuelStart là các gói trận thường (BattleTurn, BattleCast, BattleSkip, BattleEnd) cho cả hai, mỗi người theo phía của mình;
lượt của đối thủ là bên 1 như lượt quái. Nước, kỹ năng, Flee dùng BattleMove, BattleSkill, Flee như trận quái. Người xem nhận
cùng các gói đó, bản của người mời (bên 0 = người mời), sau WatchStart. Giao thức 5 từ khi có các gói này (README.md, Hello).

## Cấu hình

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
- Trong trận khiêu chiến, `Conn::in_battle()` đúng như trận quái: chặn đi lại, qua cổng, chat, Chợ trời, Hòm thư, Tự động…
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
  kỹ năng, không bình, hết giờ lượt, nước tới hai phía khớp CRC, đầu hàng, rớt mạng là thua, thắng thua lưu lại; bộ nhớ, và
  Postgres khi có `TEST_DATABASE_URL`), `tests/arena_watch_tcp.rs` (xem trận: cửa sổ từ Lôi Đài Quan, trận không cho xem,
  trận mới và số người xem, xem ngoài Đấu Trường, ảnh chụp lúc đầu và giữa trận khớp bàn, gói lượt giống của người mời, người xem
  bận, thôi xem, người xem rớt mạng, người đánh rớt mạng và đầu hàng, đóng cửa sổ).
