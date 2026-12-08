# Điểm năng động (Hương Lão Trần Bá)

Luật thuần ở `crates/core/src/activity/` (bảng `[activity]`, cộng điểm, đổi Xu, lời của menu), menu trong hộp thoại NPC ở
`crates/server/src/handlers/elder.rs` (cùng Đổi lượng, [npc-menu.md](npc-menu.md#dòng-server-tự-làm)). Điểm của từng nhân
vật nằm trong Phúc lợi (`Welfare::activity`, cột `activity_*` của `character_welfare`, migration 0031). Client Unity: không có
gói riêng, hộp thoại NPC vẽ NpcSay của server; Offline: `games/Assets/Games/Dev/MockElder.cs`.

Nhãn: **[Đo]** từ game gốc (docs/app/events/14-npc.md#điểm-năng-động: G1 cấp 31, J1 cấp 79, WT1 cấp 105), **[Suy luận]**,
**[Đoán]**; "project đặt" là luật riêng của server này. Các số project đặt đã chốt ngày 03/12/2026 (xem cuối trang).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Mở | Hương Lão → dòng 3 "Điểm năng động": `s2c/57` với lời và 0 Đổi Xu, 1 Cách tính điểm, 2 Đóng [Đo] | NpcSay cùng lời và ba nút (dòng lá `label` của NPC `npc` trong `[activity]`) |
| Lời | "Điểm năng động tuần này: 54/100\nHạn mức đổi (cấp 79): 7.000 Xu, cần 7.700 Xu khóa\nTuần này còn 500/500 suất. Hết tuần lúc 00:00 thứ Hai." [Đo] | cùng mẫu: điểm tuần này / `need`, hạn mức theo cấp hiện tại, `slots` − số người đã đổi tuần này / `slots` |
| Tuần | "bắt đầu 00:00 thứ Hai" [Đo] | tuần từ 00:00 thứ Hai giờ Việt Nam (`week_of`); tuần khác thì điểm và lần đổi coi như 0, không cần việc chạy lúc 0 giờ |
| Nhiệm vụ ngày | "Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày)" [Đo] | Hoàn thành nhiệm vụ ngày (DailyAction 1, [daily.md](daily.md)): `quest_points`, tối đa `quest_max` lần mỗi ngày |
| Trận thắng | "Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp so với con)" [Đo]. NP1: điểm 16 → 23 lúc trả nhiệm vụ sau 22 trận thắng, mốc 20 không thấy cộng [Suy luận] | đếm trận thắng trong ngày khi trận còn cho thưởng (không cao hơn quái quá `reward_max_gap` = 20 cấp, như EXP, Xu và đồ rơi; project chốt 03/12/2026); đủ mỗi mốc `win_steps` thì `win_points`. Thua, bỏ chạy, boss thế giới (thưởng theo sát thương) và boss bản đồ người khác hạ không đếm |
| Bạch Hổ | "Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày" [Đo] | vào trận một boss thế giới (`[[world_boss]]`, hiện chỉ Bạch Hổ Thống Lĩnh) từ cấp `boss_level`: `boss_points` một lần mỗi ngày, tính lúc vào trận (Challenge được nhận) |
| Bảo Điển | "Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / ngày)" [Đo] | chưa có: server chưa có Bảo Điển (câu vẫn giữ trong Cách tính điểm như game gốc) |
| Trần điểm | chưa đo có quá 100 không | không quá `need` (project đặt) |
| Ngày | | giờ Việt Nam; nhiệm vụ ngày, Bạch Hổ, menu và Đổi Xu theo ngày của server (`Shared::today`), trận thắng theo giờ lúc trận kết thúc |
| Hạn mức | cấp 31: 3.000 Xu, cần 3.300 Xu khóa; cấp 79: 7.000 / 7.700; cấp 105: 10.000 / 11.000 [Đo] | ⌊cấp / 10⌋ × `xu_per_10_levels` Xu, Xu khóa cần × `cost_percent` / 100 [Suy luận từ 3 lần đo]; cấp dưới 10 hạn mức 0: "Cần đạt cấp 10 để đổi." (project đặt) |
| Đổi Xu chưa đủ điểm | `s2c/1256` "Chưa đủ 100 điểm năng động (đang có 12).", hộp thoại đóng, không tốn gì [Đo G1] | Notice cùng chữ, đóng menu |
| Đổi Xu đủ điểm | **chưa đo** | trừ Xu khóa cần, cộng Xu bằng hạn mức, đánh dấu đã đổi tuần này; điểm **không** bị trừ; Notice "Bạn vừa nhận được 7.000 Xu" (cùng câu với Đổi lượng; project đặt) rồi CharacterInfo |
| Đã đổi tuần này | "đổi … một lần mỗi tuần" [Đo chữ], câu báo chưa đo | Notice "Tuần này con đã đổi rồi." (project đặt) |
| Suất | "Mỗi tuần chỉ 500 người đổi đầu tiên có suất." [Đo chữ] | `slots` người mỗi tuần, cả server; hết suất: "Tuần này đã hết suất đổi." (project đặt) |
| Thiếu Xu khóa | **chưa đo** | "Không đủ Xu khóa để thực hiện" (câu chung của ví) |
| Cách tính điểm | `s2c/0` (hộp thông báo chung của server) với chữ ở bảng dưới [Đo] | NpcSay chữ đó (theo cấu hình), xuống dòng mỗi tối đa 56 ký tự (`npc_menu::wrap`, hộp thoại client không tự xuống dòng), một nút OK; OK đóng |
| Đóng | **server không trả gì**, client kẹt "Vui lòng chờ..." [Đo G1] | NpcClose (luật "mỗi NpcChoose một gói trả lời" của [npc-menu.md](npc-menu.md)) |
| Trong trận | | không được ("Đang trong trận"), như mọi nút menu NPC |

Chữ Cách tính điểm (mặc định của `activity::help`, trùng từng chữ với G1): "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ
Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm
mỗi mốc (quái không quá thấp so với con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1
điểm (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ 500 người đổi đầu
tiên có suất." Các số trong chữ lấy từ cấu hình (trừ câu Bảo Điển).

## Lưu và khoá

- Cộng điểm và Đổi Xu chạy trong transaction của nhân vật (`act`, `Store::update_player`, khoá dòng nhân vật): cộng điểm đi
  cùng việc gây ra nó (trả thưởng nhiệm vụ ngày, kết quả trận, vào trận boss), Đổi Xu trừ Xu khóa, cộng Xu và đánh dấu đã
  đổi trong một lần ghi. Từ chối thì không đổi gì.
- Suất đã dùng của một tuần = số nhân vật có `activity_exchanged` của tuần đó (`ActivityStore::activity_exchanged`, index một
  phần trên `character_welfare`), nên suất luôn khớp với các lần đổi đã ghi. Đổi Xu đếm suất rồi đổi dưới một khoá chung của
  server (`Shared::activity`), nên hai người đổi cùng lúc không vượt `slots`. Một server game ([game-server: 1 máy
  chủ](../../README.md)); chạy nhiều tiến trình cùng database thì khoá này không đủ.
- Menu Điểm năng động đọc số suất lúc mở; người khác đổi xen giữa thì lời có thể cũ, Đổi Xu vẫn đếm lại.

## Cấu hình

```toml
[activity]
npc = 102                    # 0 là tắt: dòng báo "chưa mở" như việc chưa có
label = "Điểm năng động"     # chữ của dòng lá của NPC đó mà server định tuyến
need = 100                   # điểm cần để đổi (1–10.000)
slots = 500                  # người đổi mỗi tuần, cả server (1–1.000.000)
quest_points = 5             # mỗi lần nhận thưởng nhiệm vụ ngày
quest_max = 3                # tối đa mỗi ngày
win_steps = [10, 20, 30]     # mốc trận thắng trong ngày (tăng dần, tối đa 10 mốc, mỗi mốc 1–1.000)
win_points = 2
boss_points = 3              # vào trận boss thế giới, một lần mỗi ngày
boss_level = 30
xu_per_10_levels = 1000      # hạn mức = ⌊cấp / 10⌋ × số này
cost_percent = 110           # Xu khóa cần = hạn mức × số này / 100 (1–1.000)
```

Lúc khởi động và khi sửa dữ liệu, server kiểm (`activity::problems`, trong `Catalog::problems`): NPC có thật, `label` không
trống, các số trong khoảng ở trên, điểm mỗi lần tối đa 1.000. Từ 08/12 sửa lúc chạy bằng khoá cấu hình `activity` (màn Năng động & tự động › Điểm năng động,
[admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)); `npc`, `label` chỉ sửa trong world.toml. Trang người
chơi của quản trị chưa hiện điểm năng động.

## Số project chốt (03/12/2026)

Người dùng duyệt giữ nguyên các số project đặt dưới đây; không còn là số tạm. Đo được game gốc khác thì mới sửa.

- Trận thắng chỉ đếm khi không cao hơn quái quá 20 cấp (`reward_max_gap`): game gốc chỉ ghi "quái không quá thấp so với con".
- Điểm không quá 100; điểm không bị trừ khi đổi.
- Câu báo khi đổi được, đã đổi, hết suất, cấp dưới 10; cấp dưới 10 không đổi được.
- Hạn mức ⌊cấp / 10⌋ × 1.000 và × 1,1 suy từ ba lần đo (cấp 31, 79, 105), chưa đo cấp khác.
- Cách tính điểm hiện trong hộp thoại NPC thay cho hộp `s2c/0` của game gốc.
