# Điểm năng động (Hương Lão Trần Bá)

Luật thuần ở `crates/core/src/activity/` (bảng `[activity]`, cộng điểm, đổi Xu, đổi vật phẩm, lời của menu), menu trong hộp
thoại NPC ở `crates/server/src/handlers/elder.rs` (cùng Đổi Ken, [npc-menu.md](npc-menu.md#dòng-server-tự-làm)). Điểm của
từng nhân vật nằm trong Phúc lợi (`Welfare::activity`, cột `activity_*` của `character_welfare`, migration 0031, 0067). Client
Unity: không có gói riêng, hộp thoại NPC vẽ NpcSay của server; Offline: `games/Assets/Games/Dev/MockElder.cs` (chưa có Đổi vật
phẩm: mock chọn nút theo chữ, không có nút vật phẩm thì không sai gì).

Nhãn: **[Đo]** từ game gốc (docs/app/events/14-npc.md#điểm-năng-động: G1 cấp 31, J1 cấp 79, WT1 cấp 105), **[Suy luận]**,
**[Đoán]**; "project đặt" là luật riêng của server này. Các số project đặt đã chốt ngày 03/12/2026 (xem cuối trang).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Mở | Hương Lão → dòng 3 "Điểm năng động": `s2c/57` với lời và 0 Đổi Xu, 1 Cách tính điểm, 2 Đóng [Đo] | NpcSay cùng lời (dòng lá `label` của NPC `npc` trong `[activity]`); nút: 0 Đổi Xu, rồi một nút mỗi dòng `[[activity.items]]` ("Đổi 5 Đá cấp 5 (50 điểm)"), rồi Cách tính điểm, Đóng (`activity::row`; không có dòng vật phẩm thì đúng ba nút như gốc) |
| Lời | "Điểm năng động tuần này: 54/100\nHạn mức đổi (cấp 79): 7.000 Xu, cần 7.700 Xu khóa\nTuần này còn 500/500 suất. Hết tuần lúc 00:00 thứ Hai." [Đo] | cùng mẫu: điểm tuần này / `need`, hạn mức theo cấp hiện tại, `slots` − số người đã đổi tuần này / `slots`; có dòng vật phẩm thì thêm dòng cuối "Điểm còn để đổi vật phẩm: 24" (project đặt) |
| Tuần | "bắt đầu 00:00 thứ Hai" [Đo] | tuần từ 00:00 thứ Hai giờ Việt Nam (`week_of`); tuần khác thì điểm và lần đổi coi như 0, không cần việc chạy lúc 0 giờ |
| Nhiệm vụ ngày | "Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày)" [Đo] | Hoàn thành nhiệm vụ ngày (DailyAction 1, [daily.md](daily.md)): `quest_points`, tối đa `quest_max` lần mỗi ngày |
| Trận thắng | "Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp so với con)" [Đo]. NP1: điểm 16 → 23 lúc trả nhiệm vụ sau 22 trận thắng, mốc 20 không thấy cộng [Suy luận] | đếm trận thắng trong ngày khi trận còn cho thưởng (không cao hơn quái quá `reward_max_gap` = 20 cấp, như EXP, Xu và đồ rơi; project chốt 03/12/2026); đủ mỗi mốc `win_steps` thì `win_points`. Thua, bỏ chạy, boss thế giới (thưởng theo sát thương) và boss bản đồ người khác hạ không đếm |
| Bạch Hổ | "Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày" [Đo] | vào trận một boss thế giới (`[[world_boss]]`, hiện chỉ Bạch Hổ Thống Lĩnh) từ cấp `boss_level`: `boss_points` một lần mỗi ngày, tính lúc vào trận (Challenge được nhận) |
| Bảo Điển | "Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / ngày)" [Đo] | chưa có: server chưa có Bảo Điển (câu vẫn giữ trong Cách tính điểm như game gốc) |
| Trần điểm | chưa đo có quá 100 không | điểm **đã kiếm** trong tuần không quá `need` (project đặt); điểm tiêu vào Đổi vật phẩm không làm điểm đã kiếm giảm, nên không kiếm lại được trong tuần |
| Ngày | | giờ Việt Nam; nhiệm vụ ngày, Bạch Hổ, menu và Đổi Xu theo ngày của server (`Shared::today`), trận thắng theo giờ lúc trận kết thúc |
| Hạn mức | cấp 31: 3.000 Xu, cần 3.300 Xu khóa; cấp 79: 7.000 / 7.700; cấp 105: 10.000 / 11.000 [Đo] | ⌊cấp / 10⌋ × `xu_per_10_levels` Xu, Xu khóa cần × `cost_percent` / 100 [Suy luận từ 3 lần đo]; cấp dưới 10 hạn mức 0: "Cần đạt cấp 10 để đổi." (project đặt) |
| Đổi Xu chưa đủ điểm | `s2c/1256` "Chưa đủ 100 điểm năng động (đang có 12).", hộp thoại đóng, không tốn gì [Đo G1] | Notice cùng chữ, đóng menu |
| Đổi Xu đủ điểm | **chưa đo** | trừ Xu khóa cần, cộng Xu bằng hạn mức, đánh dấu đã đổi tuần này; điểm **không** bị trừ; Notice "Bạn vừa nhận được 7.000 Xu" (cùng câu với Đổi Ken; project đặt) rồi CharacterInfo |
| Đã đổi tuần này | "đổi … một lần mỗi tuần" [Đo chữ], câu báo chưa đo | Notice "Tuần này con đã đổi rồi." (project đặt) |
| Suất | "Mỗi tuần chỉ 500 người đổi đầu tiên có suất." [Đo chữ] | `slots` người mỗi tuần, cả server; hết suất: "Tuần này đã hết suất đổi." (project đặt) |
| Thiếu Xu khóa | **chưa đo** | "Không đủ Xu khóa để thực hiện" (câu chung của ví) |
| Đổi vật phẩm | không có | [Đổi vật phẩm](#đổi-vật-phẩm) (project đặt 12/12/2026) |
| Cách tính điểm | `s2c/0` (hộp thông báo chung của server) với chữ ở bảng dưới [Đo] | NpcSay chữ đó (theo cấu hình), xuống dòng mỗi tối đa 56 ký tự (`npc_menu::wrap`, hộp thoại client không tự xuống dòng), một nút OK; OK đóng |
| Đóng | **server không trả gì**, client kẹt "Vui lòng chờ..." [Đo G1] | NpcClose (luật "mỗi NpcChoose một gói trả lời" của [npc-menu.md](npc-menu.md)) |
| Trong trận | | không được ("Đang trong trận"), như mọi nút menu NPC |

Chữ Cách tính điểm (mặc định của `activity::help`, trùng từng chữ với G1): "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ
Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm
mỗi mốc (quái không quá thấp so với con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1
điểm (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ 500 người đổi đầu
tiên có suất." Các số trong chữ lấy từ cấu hình (trừ câu Bảo Điển). Có dòng `[[activity.items]]` thì thêm câu (project đặt, `activity.help_items`): " Đổi vật
phẩm trừ vào điểm tuần này (đổi Xu vẫn tính đủ điểm đã kiếm; điểm đã trừ không kiếm lại được trong tuần): 5 Đá cấp 5 giá 50
điểm (mỗi người 1 lần / tuần; cả server 500 suất / tuần)." (nhiều dòng nối bằng ", ").

## Đổi vật phẩm

Project đặt 12/12/2026 (chủ game chọn, game gốc không có): điểm năng động còn lại đổi được vật phẩm theo danh sách
`[[activity.items]]` mà quản trị viên sửa. Khác Đổi Xu, đổi vật phẩm **trừ điểm**, và trừ thêm Xu thường khi dòng có `xu`
(chủ game chọn 12/12/2026: "đổi tốn xu").

| Luật | Server |
|---|---|
| Điểm còn để đổi | `points − spent` của tuần: `points` là điểm đã kiếm (không quá `need`), `spent` là điểm đã tiêu vào Đổi vật phẩm. Đổi Xu vẫn xét `points` ≥ `need`, nên đổi vật phẩm trước không chặn Đổi Xu và ngược lại |
| Nút | một nút mỗi dòng, ngay sau Đổi Xu: "Đổi %{qty} %{tên món} (%{giá})", giá là "50 điểm" hay, khi dòng có `xu`, "50 điểm + 10.000 Xu" (`activity.price`, `activity.price_xu`). Dòng giữ theo menu lúc gửi; quản trị sửa dòng đó (hay bỏ) xen giữa thì bấm báo "Danh sách đổi vừa thay đổi, con mở lại để xem." |
| Thiếu điểm | "Không đủ điểm để đổi (cần 50 điểm, còn 24 điểm)." |
| Hết lượt người | `weekly` lần mỗi nhân vật mỗi tuần cho dòng đó: "Tuần này con đã đổi món này đủ 1 lần rồi." |
| Hết suất | `slots` lần mỗi tuần cho dòng đó, cả server (tổng số lần mọi người đã đổi): "Tuần này Đá cấp 5 đã hết suất đổi." |
| Thiếu Xu | dòng có `xu` mà Xu thường ít hơn: câu chung "Không đủ Xu để thực hiện" (Xu khóa không thay được), không trừ gì |
| Túi đầy | "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (câu chung), không trừ gì |
| Được | trừ `points` điểm và `xu` Xu, cộng một lần đổi dòng đó, `qty` món vào túi (khoá giao dịch nếu `locked`); Notice "Bạn vừa đổi 50 điểm lấy 5 Đá cấp 5. Điểm còn để đổi: 50" (có Xu: "Bạn vừa đổi 50 điểm + 10.000 Xu lấy …") rồi BagSlots, có Xu thì gửi thêm ví mới. Lịch sử tiền ghi Xu đã trừ cùng nguồn. Lịch sử đồ ghi nguồn `activity` (Đổi Xu cũng vậy từ 12/12; trước là `other`) |
| Thứ tự kiểm | tắt → dòng đã đổi → thiếu điểm → hết lượt người → hết suất → thiếu Xu → túi đầy |
| Tuần mới | 00:00 thứ Hai giờ Việt Nam: điểm đã kiếm, đã tiêu, số lần từng dòng đều về 0 (như Đổi Xu) |
| Trong trận | không được ("Đang trong trận"), như mọi nút menu NPC |

Số lần đã đổi lưu theo **mã món** của dòng (không có hai dòng cùng món): sửa giá, số lượng của dòng giữ số lần đã đổi tuần
này; đổi sang món khác là dòng mới, đếm từ 0.

## Lưu và khoá

- Cộng điểm và Đổi Xu chạy trong transaction của nhân vật (`act`, `Store::update_player`, khoá dòng nhân vật): cộng điểm đi
  cùng việc gây ra nó (trả thưởng nhiệm vụ ngày, kết quả trận, vào trận boss), Đổi Xu trừ Xu khóa, cộng Xu và đánh dấu đã
  đổi trong một lần ghi. Từ chối thì không đổi gì.
- Suất đã dùng của một tuần = số nhân vật có `activity_exchanged` của tuần đó (`ActivityStore::activity_exchanged`, index một
  phần trên `character_welfare`), nên suất luôn khớp với các lần đổi đã ghi. Đổi Xu đếm suất rồi đổi dưới một khoá chung của
  server (`Shared::activity`), nên hai người đổi cùng lúc không vượt `slots`.
- Đổi vật phẩm: điểm đã tiêu (`activity_spent`) và số lần từng dòng (`activity_items` mã món, `activity_item_counts` số lần,
  hai mảng cùng độ dài, migration 0067) nằm cùng dòng `character_welfare`, ghi trong cùng transaction của `update_player` với
  món vào túi. Suất đã dùng của một dòng = tổng số lần của món đó ở mọi nhân vật có `activity_week` của tuần đó
  (`ActivityStore::activity_items_used`, index một phần trên `activity_week` khi mảng không rỗng), đếm rồi đổi dưới cùng khoá
  `Shared::activity` như Đổi Xu, nên không vượt `slots` và luôn khớp với số đã ghi. Một server game ([game-server: 1 máy
  chủ](../../README.md)); chạy nhiều tiến trình cùng database thì khoá này không đủ.
- Menu Điểm năng động đọc số suất lúc mở; người khác đổi xen giữa thì lời có thể cũ, Đổi Xu và Đổi vật phẩm vẫn đếm lại.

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

[[activity.items]]           # Đổi vật phẩm (#đổi-vật-phẩm), tối đa 20 dòng, không trùng món; không khai thì không có nút nào
item = 415                   # Đá cấp 5 (món phải có trong [[item]], không phải tiền)
qty = 5                      # 1–chồng tối đa của món
locked = true                # khoá giao dịch (không ghi: true)
points = 50                  # giá, 1–need
xu = 0                       # Xu thường trừ thêm mỗi lần đổi (0–1.000.000.000.000; không ghi: 0, không tốn Xu)
weekly = 1                   # lần mỗi nhân vật mỗi tuần (1–1.000)
slots = 500                  # lần mỗi tuần cả server (1–1.000.000)
```

Lúc khởi động và khi sửa dữ liệu, server kiểm (`activity::problems`, trong `Catalog::problems`): NPC có thật, `label` không
trống, các số trong khoảng ở trên, điểm mỗi lần tối đa 1.000, các dòng `[[activity.items]]` như chú thích. Từ 08/12 sửa lúc chạy bằng khoá cấu hình `activity` (màn Năng động & tự động › Điểm năng động,
[admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)); `npc`, `label` chỉ sửa trong world.toml. Từ 12/12
có thẻ "Đổi vật phẩm (trừ điểm)" sửa `items`; bản sửa đã lưu trước đó (không có `items`) chạy dòng của world.toml, lưu lại vẫn
không có khoá `items` cho tới khi quản trị viên sửa thẻ này. Trang người
chơi của quản trị chưa hiện điểm năng động.

## Số project chốt (03/12/2026)

Người dùng duyệt giữ nguyên các số project đặt dưới đây; không còn là số tạm. Đo được game gốc khác thì mới sửa.

- Trận thắng chỉ đếm khi không cao hơn quái quá 20 cấp (`reward_max_gap`): game gốc chỉ ghi "quái không quá thấp so với con".
- Điểm không quá 100; điểm không bị trừ khi đổi.
- Câu báo khi đổi được, đã đổi, hết suất, cấp dưới 10; cấp dưới 10 không đổi được.
- Hạn mức ⌊cấp / 10⌋ × 1.000 và × 1,1 suy từ ba lần đo (cấp 31, 79, 105), chưa đo cấp khác.
- Cách tính điểm hiện trong hộp thoại NPC thay cho hộp `s2c/0` của game gốc.

## Số project đặt (12/12/2026)

Đổi vật phẩm là luật riêng của server này (chủ game chọn 12/12/2026), chủ game đổi được ở admin:

- Dòng mặc định của world.toml: 5 Đá cấp 5 (415) khoá giao dịch, 50 điểm, 1 lần mỗi người mỗi tuần, 500 suất mỗi tuần cả
  server.
- Đổi vật phẩm trừ điểm, Đổi Xu không trừ; Đổi Xu xét điểm đã kiếm.
- Tối đa 20 dòng, `weekly` 1–1.000, `slots` 1–1.000.000, giá không quá `need`.
- Giá Xu `xu` mỗi dòng (mặc định 0): chủ game muốn đổi tốn Xu, số Xu và giới hạn suất (ví dụ 100 mỗi tuần cả server) đặt ở
  admin.
- Các câu: nút, dòng "Điểm còn để đổi vật phẩm", câu thêm của Cách tính điểm, báo đổi được, thiếu điểm, hết lượt, hết suất,
  danh sách đã đổi.
