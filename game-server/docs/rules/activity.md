# Điểm năng động (Hương Lão Trần Bá)

Luật thuần ở `crates/core/src/activity/` (bảng `[activity]`, cộng điểm, đổi vật phẩm, lời của menu), menu trong hộp
thoại NPC ở `crates/server/src/handlers/elder.rs` (cùng Đổi Kim, [npc-menu.md](npc-menu.md#dòng-server-tự-làm)). Điểm của
từng nhân vật nằm trong Phúc lợi (`Welfare::activity`, cột `activity_*` của `character_welfare`, migration 0031, 0067). Client
Unity: không có gói riêng, hộp thoại NPC vẽ NpcSay của server; Offline: `games/Assets/Games/Dev/MockElder.cs` (chưa có Đổi vật
phẩm: mock chọn nút theo chữ, không có nút vật phẩm thì không sai gì).

Nhãn: **[Đo]** từ game gốc (docs/app/events/14-npc.md#điểm-năng-động: G1 cấp 31, J1 cấp 79, WT1 cấp 105), **[Suy luận]**,
**[Đoán]**; "project đặt" là luật riêng của server này. Các số project đặt đã chốt ngày 03/12/2026 (xem cuối trang).

Game gốc dùng điểm năng động để **Đổi Xu**: đủ 100 điểm thì mỗi tuần một lần đổi một loại tiền khoá riêng lấy Xu, hạn mức theo cấp, 500 suất mỗi tuần. Bản này đã bỏ loại tiền khoá đó nên bỏ luôn Đổi Xu (nút, hạn mức, suất, cột `activity_exchanged`); điểm chỉ còn dùng cho [Đổi vật phẩm](#đổi-vật-phẩm).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Mở | Hương Lão → dòng 3 "Điểm năng động": `s2c/57` với lời và 0 Đổi Xu, 1 Cách tính điểm, 2 Đóng [Đo] | NpcSay (dòng lá `label` của NPC `npc` trong `[activity]`); nút: một nút mỗi dòng `[[activity.items]]` ("Đổi 5 Đá cấp 5 (50 điểm)", mã dòng từ 0), rồi Cách tính điểm, Đóng (`activity::row`; không có nút Đổi Xu) |
| Lời | "Điểm năng động tuần này: 54/100\n…\nHết tuần lúc 00:00 thứ Hai." (dòng giữa là hạn mức và suất Đổi Xu) [Đo] | "Điểm năng động tuần này: 54/100\nHết tuần lúc 00:00 thứ Hai." (`activity.menu`); có dòng vật phẩm thì thêm dòng cuối "Điểm còn để đổi vật phẩm: 24" (`activity.menu_items`, project đặt) |
| Tuần | "bắt đầu 00:00 thứ Hai" [Đo] | tuần từ 00:00 thứ Hai giờ Việt Nam (`week_of`); tuần khác thì điểm và lần đổi vật phẩm coi như 0, không cần việc chạy lúc 0 giờ |
| Nhiệm vụ ngày | "Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày)" [Đo] | Hoàn thành nhiệm vụ ngày (DailyAction 1, [daily.md](daily.md)): `quest_points`, tối đa `quest_max` lần mỗi ngày |
| Trận thắng | "Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp so với con)" [Đo]. NP1: điểm 16 → 23 lúc trả nhiệm vụ sau 22 trận thắng, mốc 20 không thấy cộng [Suy luận] | đếm trận thắng trong ngày khi trận còn cho thưởng (không cao hơn quái quá `reward_max_gap` = 20 cấp, như EXP, Xu và đồ rơi; project chốt 03/12/2026); đủ mỗi mốc `win_steps` thì `win_points`. Thua, bỏ chạy, boss thế giới (thưởng theo sát thương) và boss bản đồ người khác hạ không đếm |
| Bạch Hổ | "Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày" [Đo] | vào trận một boss thế giới (`[[world_boss]]`, hiện chỉ Bạch Hổ Thống Lĩnh) từ cấp `boss_level`: `boss_points` một lần mỗi ngày, tính lúc vào trận (Challenge được nhận) |
| Bảo Điển | "Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / ngày)" [Đo] | chưa có: server chưa có Bảo Điển (câu vẫn giữ trong Cách tính điểm như game gốc) |
| Trần điểm | chưa đo có quá 100 không | điểm **đã kiếm** trong tuần không quá `need` (project đặt); điểm tiêu vào Đổi vật phẩm không làm điểm đã kiếm giảm, nên không kiếm lại được trong tuần |
| Ngày | | giờ Việt Nam; nhiệm vụ ngày, Bạch Hổ, menu và Đổi vật phẩm theo ngày của server (`Shared::today`), trận thắng theo giờ lúc trận kết thúc |
| Đổi vật phẩm | không có | [Đổi vật phẩm](#đổi-vật-phẩm) (project đặt 12/12/2026) |
| Cách tính điểm | `s2c/0` (hộp thông báo chung của server) với chữ ở bảng dưới [Đo] | NpcSay chữ đó (theo cấu hình), xuống dòng mỗi tối đa 56 ký tự (`npc_menu::wrap`, hộp thoại client không tự xuống dòng), một nút OK; OK đóng |
| Đóng | **server không trả gì**, client kẹt "Vui lòng chờ..." [Đo G1] | NpcClose (luật "mỗi NpcChoose một gói trả lời" của [npc-menu.md](npc-menu.md)) |
| Trong trận | | không được ("Đang trong trận"), như mọi nút menu NPC |

Chữ Cách tính điểm (mặc định của `activity::help`; phần cách kiếm điểm trùng từng chữ với G1): "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ
Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm
mỗi mốc (quái không quá thấp so với con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1
điểm (tối đa 4 / ngày). Mỗi tuần kiếm tối đa 100 điểm." (game gốc kết bằng câu về Đổi Xu và 500 suất). Các số trong chữ lấy
từ cấu hình (trừ câu Bảo Điển). Có dòng `[[activity.items]]` thì thêm câu (project đặt, `activity.help_items`): " Đổi vật
phẩm trừ vào điểm tuần này (điểm đã trừ không kiếm lại được trong tuần): 5 Đá cấp 5 giá 50
điểm (mỗi người 1 lần / tuần; cả server 500 suất / tuần)." (nhiều dòng nối bằng ", ").

## Đổi vật phẩm

Project đặt 12/12/2026 (chủ game chọn, game gốc không có): điểm năng động còn lại đổi được vật phẩm theo danh sách
`[[activity.items]]` mà quản trị viên sửa. Đổi vật phẩm **trừ điểm**, và trừ thêm Xu khi dòng có `xu`
(chủ game chọn 12/12/2026: "đổi tốn xu").

| Luật | Server |
|---|---|
| Điểm còn để đổi | `points − spent` của tuần: `points` là điểm đã kiếm (không quá `need`), `spent` là điểm đã tiêu vào Đổi vật phẩm |
| Nút | một nút mỗi dòng, đứng đầu menu: "Đổi %{qty} %{tên món} (%{giá})", giá là "50 điểm" hay, khi dòng có `xu`, "50 điểm + 10.000 Xu" (`activity.price`, `activity.price_xu`). Dòng giữ theo menu lúc gửi; quản trị sửa dòng đó (hay bỏ) xen giữa thì bấm báo "Danh sách đổi vừa thay đổi, con mở lại để xem." |
| Thiếu điểm | "Không đủ điểm để đổi (cần 50 điểm, còn 24 điểm)." |
| Hết lượt người | `weekly` lần mỗi nhân vật mỗi tuần cho dòng đó: "Tuần này con đã đổi món này đủ 1 lần rồi." |
| Hết suất | `slots` lần mỗi tuần cho dòng đó, cả server (tổng số lần mọi người đã đổi): "Tuần này Đá cấp 5 đã hết suất đổi." |
| Thiếu Xu | dòng có `xu` mà Xu ít hơn: câu chung "Không đủ Xu để thực hiện", không trừ gì |
| Túi đầy | "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (câu chung), không trừ gì |
| Được | trừ `points` điểm và `xu` Xu, cộng một lần đổi dòng đó, `qty` món vào túi (khoá giao dịch nếu `locked`); Notice "Bạn vừa đổi 50 điểm lấy 5 Đá cấp 5. Điểm còn để đổi: 50" (có Xu: "Bạn vừa đổi 50 điểm + 10.000 Xu lấy …") rồi BagSlots, có Xu thì gửi thêm ví mới. Lịch sử tiền ghi Xu đã trừ cùng nguồn. Lịch sử đồ ghi nguồn `activity` |
| Thứ tự kiểm | tắt → dòng đã đổi → thiếu điểm → hết lượt người → hết suất → thiếu Xu → túi đầy |
| Tuần mới | 00:00 thứ Hai giờ Việt Nam: điểm đã kiếm, đã tiêu, số lần từng dòng đều về 0 |
| Trong trận | không được ("Đang trong trận"), như mọi nút menu NPC |

Số lần đã đổi lưu theo **mã món** của dòng (không có hai dòng cùng món): sửa giá, số lượng của dòng giữ số lần đã đổi tuần
này; đổi sang món khác là dòng mới, đếm từ 0.

## Lưu và khoá

- Cộng điểm chạy trong transaction của nhân vật (`act`, `Store::update_player`, khoá dòng nhân vật), đi cùng việc gây ra nó
  (trả thưởng nhiệm vụ ngày, kết quả trận, vào trận boss). Từ chối thì không đổi gì.
- Đổi vật phẩm: điểm đã tiêu (`activity_spent`) và số lần từng dòng (`activity_items` mã món, `activity_item_counts` số lần,
  hai mảng cùng độ dài, migration 0067) nằm cùng dòng `character_welfare`, ghi trong cùng transaction của `update_player` với
  món vào túi. Suất đã dùng của một dòng = tổng số lần của món đó ở mọi nhân vật có `activity_week` của tuần đó
  (`ActivityStore::activity_items_used`, index một phần trên `activity_week` khi mảng không rỗng), đếm rồi đổi dưới một khoá chung của server
  (`Shared::activity`), nên hai người đổi cùng lúc không vượt `slots` và luôn khớp với số đã ghi. Một server game ([game-server: 1 máy
  chủ](../../README.md)); chạy nhiều tiến trình cùng database thì khoá này không đủ.
- Đổi vật phẩm đếm lại suất lúc bấm, không theo số lúc menu mở.

## Cấu hình

```toml
[activity]
npc = 102                    # 0 là tắt: dòng báo "chưa mở" như việc chưa có
label = "Điểm năng động"     # chữ của dòng lá của NPC đó mà server định tuyến
need = 100                   # trần điểm kiếm được mỗi tuần (1–10.000)
quest_points = 5             # mỗi lần nhận thưởng nhiệm vụ ngày
quest_max = 3                # tối đa mỗi ngày
win_steps = [10, 20, 30]     # mốc trận thắng trong ngày (tăng dần, tối đa 10 mốc, mỗi mốc 1–1.000)
win_points = 2
boss_points = 3              # vào trận boss thế giới, một lần mỗi ngày
boss_level = 30

[[activity.items]]           # Đổi vật phẩm (#đổi-vật-phẩm), tối đa 20 dòng, không trùng món; không khai thì không có nút nào
item = 415                   # Đá cấp 5 (món phải có trong [[item]], không phải tiền)
qty = 5                      # 1–chồng tối đa của món
locked = true                # khoá giao dịch (không ghi: true)
points = 50                  # giá, 1–need
xu = 0                       # Xu trừ thêm mỗi lần đổi (0–1.000.000.000.000; không ghi: 0, không tốn Xu)
weekly = 1                   # lần mỗi nhân vật mỗi tuần (1–1.000)
slots = 500                  # lần mỗi tuần cả server (1–1.000.000)
```

Lúc khởi động và khi sửa dữ liệu, server kiểm (`activity::problems`, trong `Catalog::problems`): NPC có thật, `label` không
trống, các số trong khoảng ở trên, điểm mỗi lần tối đa 1.000, các dòng `[[activity.items]]` như chú thích. Ba khoá `slots`, `xu_per_10_levels`, `cost_percent` của Đổi Xu đã bỏ: world.toml hay bản sửa còn ghi chúng thì báo trường lạ. Từ 08/12 sửa lúc chạy bằng khoá cấu hình `activity` (màn Năng động & tự động › Điểm năng động,
[admin.md](admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)); `npc`, `label` chỉ sửa trong world.toml. Từ 12/12
có thẻ "Đổi vật phẩm (trừ điểm)" sửa `items`; bản sửa đã lưu trước đó (không có `items`) chạy dòng của world.toml, lưu lại vẫn
không có khoá `items` cho tới khi quản trị viên sửa thẻ này. Trang người
chơi của quản trị chưa hiện điểm năng động.

## Số project chốt (03/12/2026)

Người dùng duyệt giữ nguyên các số project đặt dưới đây; không còn là số tạm. Đo được game gốc khác thì mới sửa.

- Trận thắng chỉ đếm khi không cao hơn quái quá 20 cấp (`reward_max_gap`): game gốc chỉ ghi "quái không quá thấp so với con".
- Điểm đã kiếm mỗi tuần không quá 100 (`need`).
- Cách tính điểm hiện trong hộp thoại NPC thay cho hộp `s2c/0` của game gốc.

## Số project đặt (12/12/2026)

Đổi vật phẩm là luật riêng của server này (chủ game chọn 12/12/2026), chủ game đổi được ở admin:

- Dòng mặc định của world.toml: 5 Đá cấp 5 (415) khoá giao dịch, 50 điểm, 1 lần mỗi người mỗi tuần, 500 suất mỗi tuần cả
  server.
- Đổi vật phẩm trừ điểm còn để đổi; điểm đã kiếm giữ nguyên.
- Tối đa 20 dòng, `weekly` 1–1.000, `slots` 1–1.000.000, giá không quá `need`.
- Giá Xu `xu` mỗi dòng (mặc định 0): chủ game muốn đổi tốn Xu, số Xu và giới hạn suất (ví dụ 100 mỗi tuần cả server) đặt ở
  admin.
- Các câu: nút, dòng "Điểm còn để đổi vật phẩm", câu thêm của Cách tính điểm, báo đổi được, thiếu điểm, hết lượt, hết suất,
  danh sách đã đổi.
