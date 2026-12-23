# Boss nhiều người

Thay mục "Boss nhiều người" của README cũ. Luật thuần ở `crates/core/src/boss/` (thời gian truyền vào bằng ms Unix để test được), đồng hồ ở `crates/server/src/tasks/boss.rs`, trận ở `crates/server/src/handlers/fight/boss.rs`, gói ở `crates/server/src/packets/boss/`.

Mẫu là **Bạch Hổ Thống Lĩnh** của game gốc ([17-bach-ho](../../../docs/app/events/17-bach-ho.md)): mỗi tối một phiên, mọi người cùng đánh vào **một thanh máu**, mỗi người vẫn đánh trận match-3 một mình với boss. Boss `boss = true` không khai `[[map_boss]]` vẫn một người một con; có khai thì là [boss bản đồ máu chung](#boss-bản-đồ).

Nhãn: [Đo] đo trên game gốc, [Cẩm nang] theo Cẩm nang trong game, [Suy luận], [Đoán] chưa đo, [Chưa rõ].

## Cấu hình

Bảng `[[world_boss]]` trỏ vào một `[[spawn]]`. Sửa lúc chạy: khoá cấu hình `world_bosses` của trang quản trị ([admin.md](admin.md#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)): chỉ sửa số của boss đã có (không thêm, bớt, đổi spawn); boss đang mở phiên thì bị từ chối tới khi phiên hết.

```toml
[[world_boss]]
spawn = 6                 # con quái [[spawn]] là boss; hp của [[mob]] không dùng
hp = 300                  # máu chung (game gốc giấu máu thật: s2c/21 gửi -1, s2c/1275 gửi phần nghìn)
daily = "21:00"           # giờ Việt Nam; không khai thì luôn mở, chết thì xuất hiện lại sau respawn_secs của spawn
open_mins = 60            # mở bao lâu mỗi ngày; hết giờ mà chưa chết thì boss tẩu thoát, không ai có quà
top = 5                   # số người đứng đầu mỗi bậc nhận quà top
top_reward = { xu = 100 }  # quà của các hạng trong top không có dòng riêng ở rank_rewards
rank_rewards = [{ xu = 500 }, { xu = 300 }]   # quà riêng hạng 1, 2…, thay top_reward (không cộng); không khai: mọi hạng như nhau
killer_reward = { items = [[2, 1]] }      # quà: xu, xu_khoa, items = [[mã, số lượng]] (vào thư, khoá; [mã, số lượng, false] không khoá)
                                          # thêm random = [{ picks = [...] }]: xem Ô ngẫu nhiên (dưới)

[[world_boss.tier]]       # không khai thì 4 bậc của Bạch Hổ (dưới)
min_level = 1             # max_level không khai: không giới hạn trên
threshold = 20            # sát thương tối thiểu để có quà
reward = { xu = 50, items = [[1, 1]] }   # quà tham gia (mặc định 5.000 Xu khóa + 1 Đá cấp 5, mã 415)
attack = 250              # Tấn công, P.Thủ của boss trong trận người bậc này (thay của [[mob]]);
defense = 100             # không khai: theo min_level (bảng ở dòng Sức đánh)
vial_damage = 20          # sát thương làm đầy một Bình Huyết Linh; không khai: bằng threshold; 0: bậc này không làm đầy
```

`vial_max` (của `[[world_boss]]`, mặc định 3): số Bình Huyết Linh tối đa một người làm đầy mỗi lần boss xuất hiện; 0 là tắt
([Bình Huyết Linh](#bình-huyết-linh)).

Lúc khởi động server kiểm: spawn có thật và không khai hai lần, `hp` > 0, `daily` đúng dạng `HH:MM`, `open_mins` 1–1440, 1–255 bậc tăng dần không chồng nhau (`1 ≤ min_level ≤ max_level`), quà không quá `XU_MAX`, vật phẩm có thật, số lượng khác 0, ô ngẫu nhiên đúng luật (dưới).

### Ô ngẫu nhiên

[project đặt 23/12, chủ game xin] Mọi quà của boss thế giới (quà tham gia của bậc, `top_reward`, từng dòng `rank_rewards`, `killer_reward`) có thể thêm các **ô ngẫu nhiên** bên cạnh phần cố định. Mỗi ô cho người nhận **đúng một món** trong danh sách của ô:

```toml
[world_boss.top_reward]
xu_khoa = 15000
items = [[415, 3]]
random = [
  { picks = [
    { item = 40, min = 10000, max = 30000, weight = 60 },    # Xu, số lượng bốc đều 10.000–30.000
    { item = 417, min = 1, max = 2, weight = 30, locked = false },
    { item = 828, weight = 10, lock_rate = 5000 },           # khoá 50%
  ] },
]
```

| Ô của món | Nghĩa | Không khai |
|---|---|---|
| `item` | mã vật phẩm, hay tiền: 40 Xu, 41 Xu khóa (vào tiền của thư). Kim (42) không nhận | bắt buộc |
| `min`, `max` | số lượng bốc đều trong khoảng, kể cả hai đầu: vật phẩm tới 65.535, tiền tới `XU_MAX` | 1 |
| `weight` | trọng số của món trong ô (tỉ lệ = `weight` / tổng `weight` của ô) | 1 |
| `locked` | vật phẩm vào thư đã khoá giao dịch; tiền bỏ qua | khoá |
| `lock_rate` | tỉ lệ khoá phần vạn (10.000 luôn khoá, 0 không khoá), thay `locked`. Lưng chừng thì bốc một lần cho cả chồng món của người đó. Tiền không được đặt | theo `locked` |

- Bốc **riêng từng người, từng thư**, lúc boss chết (`boss::awards` gọi `Prize::rolled`). Kết quả nằm trong quà chờ gửi, nên thư gửi lại sau lỗi database vẫn đúng món đã bốc. BossReward và thư hiện món đã bốc, không hiện danh sách của ô: bản game nào cũng đọc được.
- Quà chỉ có ô ngẫu nhiên (không Xu, không món cố định) vẫn là quà và vẫn gửi thư.
- Server kiểm: mỗi ô 1–20 món, có món `weight` khác 0, món có thật, `1 ≤ min ≤ max ≤` trần, `lock_rate` 0–10.000; số món cố định cộng số ô không quá 20; Xu (Xu khóa) cố định cộng món tiền lớn nhất của từng ô không quá `XU_MAX`.
- Không dùng ô nào thì `random` không ghi ra, bản khai cũ giữ nguyên dạng. Server trước 23/12 từ chối trường `random`: đã lưu ô ngẫu nhiên ở trang quản trị thì không lùi server về bản cũ khi chưa bỏ các ô đó.

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Lịch | 21:00 mỗi ngày; người dùng xác nhận 21:00, giờ hết 21:59 là [Suy luận] | `daily`, `open_mins` (mặc định 60). Khung giờ có thể vắt qua nửa đêm |
| Một trận | Một mình đấu boss trên bàn cờ như đánh quái (`c2s/15`, `s2c/22`), 30 s mỗi lượt [Đo BH2] | trận tính giờ ([battle.md](battle.md#trận-tính-giờ), từ 04/12): người chơi đi liên tục, boss đánh mỗi 25–31 s một đòn 3 kiếm (game gốc ~30–31 s, `s2c/21`); bàn và bộ sinh số riêng mỗi người, CRC như cũ; không ai giữ riêng con boss (`Mobs` không dùng): ai đứng gần cũng thách đấu được khi boss đang mở |
| Kiểu trận | Byte thứ hai của `s2c/22` (`sqmb.g`) là 1 ở cả 6 trận Bạch Hổ đã bắt; quái thường, boss bản đồ (`c2s/1178`) và tỷ thí (`c2s/1181`) là 0 [Đo BH2, hb1, b6, q17]. Với 1, client không khoá chạm khi hết giờ lượt, không hiện biển lượt ([hết giờ lượt](../../../docs/app/battle-screen.md#hết-giờ-lượt)) | BattleStart mang `u8 kiểu trận` = 1 (trận tính giờ) cho boss thế giới và quái Luyện Ngục; boss bản đồ, quái thường, tỷ thí 0 |
| Sát thương | Mọi người cùng đánh vào một thanh máu [Cẩm nang] | mỗi nước (kiếm, kỹ năng) trừ phần sát thương vừa gây vào máu chung dưới `Mutex` của boss (không giữ qua `.await`); quá máu còn lại thì chỉ tính phần còn lại; trước mỗi lượt máu boss trong trận đặt lại bằng máu chung, nên khối chỉ số của quái trong BattleTurn/BattleCast là máu chung; boss hồi máu (tim, kỹ năng) không hồi máu chung [Đoán] |
| Sức đánh | Nhân vật cấp 68 mỗi nước khoảng 130 sát thương, boss đánh mất 239 máu (một đòn mỗi ~30 s) [Đo BH2] | `Battle::world_boss`: boss đánh **như cùng cấp với người chơi** (không hệ số chênh cấp hai chiều), vì người cấp 30–155 cùng đánh một con cấp 155. Tấn công, P.Thủ **theo bậc** của người chơi (`attack`, `defense` của `[[world_boss.tier]]`, thay chỉ số của `[[mob]]`; chủ game 08/12: boss "như bao cát", cho đánh đau theo cấp). Không khai thì theo `min_level` của bậc (`tier_stats`, project đặt, gần Tấn công của boss bản đồ cùng khung cấp): ≤ 50 → 250, 51–100 → 550, 101–150 → 1.200, 151+ → 2.000; P.Thủ 100 như 05/12 nên tốc độ gây sát thương vào máu chung không đổi. Máu chung giữ 5.400.000. Ví dụ cấp 68 (Tấn công 350, P.Thủ 40): 3 kiếm ≈ 233 sát thương, boss đánh ≈ 458 (05/12–08/12: Tấn công 200 cho mọi bậc, ≈ 167; gốc 239). Bản sửa của quản trị viên lưu trước 08/12 (không có `attack`, `defense`) cũng lấy số mặc định này |
| Máu về 0 | Trận đang đánh kết thúc ngay, `won`, 0 EXP [Đo BH2] | đúng một lần chết mỗi phiên, lần trừ đó là người kết liễu; trận của mọi người đang đánh boss kết thúc thắng (BattleEnd 1, 0 EXP, 0 Xu, không đồ rơi); nước đi đến sau lúc đó không được tính |
| Thua | Hồi đầy máu, không mất EXP, vào lại ngay [Đo BH2] | như thua boss: hồi đầy HP, không mất EXP; chỉ mình ra, sát thương đã gây vẫn giữ, vào lại ngay được |
| Thoát, mất kết nối, bị đẩy ra | [Chưa rõ] | tính là bỏ chạy như trận thường; sát thương đã gây vẫn giữ (đã trừ từng nước) |
| Hao đồ | Khoảng 1 độ bền mỗi món mỗi trận [Đo BH2] | như trận thường |
| Bậc | Theo cấp: 30–50 ngưỡng 3.000; 51–100 ngưỡng 12.000; 101–150 và 151+ ngưỡng 30.000 [Đo BH2, `s2c/1275`] | mặc định đúng như vậy (`bach_ho_tiers`); bậc tính theo cấp lúc vào đánh lần đầu trong phiên; dưới bậc đầu thì không vào được ("Cần đạt cấp 30 …") |
| Quà tham gia | Ai đủ ngưỡng bậc mình nhận thư "Quà tham gia Bạch Hổ" của Hệ Thống lúc boss chết: "Bạn đã đánh Bạch Hổ Thống Lĩnh ngày 21/11/2026 đủ ngưỡng tham gia của bậc 51-100", bậc 2 là 5.000 **Xu khóa** + 1 Đá cấp 5 (đã khoá) [Đo BH2] | đủ ngưỡng thì nhận thư `reward` của bậc, mặc định 5.000 Xu khóa + 1 Đá cấp 5 (mã 415), cùng chữ (tiêu đề dùng cả tên boss: "Quà tham gia Bạch Hổ Thống Lĩnh") [Đoán cho bậc 1, 3, 4]. Thế giới không có vật phẩm 415 thì phải khai `reward` cho từng bậc |
| Top, kết liễu | Top 5 sát thương và người kết liễu (phải đủ sát thương tối thiểu) có quà qua Hòm thư [Cẩm nang]. Log app (21–27/11) [Đo]: "Thưởng Bạch Hổ bậc 51-100 hạng 1" 400 Xu, Đá cấp 6, 3 Kim Thạch, 3 Huyết Thạch, Trứng Thần Ưng; "hạng 3" 250 Xu, Đá cấp 6, 2 Kim Thạch…; quà tham gia 5.000 Xu khóa + Đá cấp 5 (có lần thêm Trứng Linh Điểu), bậc cao hơn 7.500 Xu khóa + Đá cấp 6 + Trứng Linh Điểu | `top` người đầu mỗi bậc (đủ ngưỡng) thêm thư "Quà hạng N …": quà là dòng thứ N của `rank_rewards`, không có dòng đó thì `top_reward` (chủ game 20/12: hạng 1, 2, 3 quà riêng; tới 19/12 năm hạng như nhau); người kết liễu (đủ ngưỡng bậc mình) thêm thư `killer_reward` ("Quà kết liễu …"); mặc định không có gì [Đoán: top theo từng bậc, ngưỡng của người kết liễu là ngưỡng bậc, chữ hai thư này] |
| Xếp hạng | "Bạn - chưa gây sát thương" | sát thương giảm dần, bằng nhau thì ai vào trước đứng trên; người chưa gây sát thương không có hạng. Bảng công trạng tối đa 64 dòng mỗi bậc (`BOARD_ROWS`, game gốc đọc tối đa 64 dòng của `s2c/1252`) |
| Hết giờ | Không ai nhận [Cẩm nang] | tẩu thoát: trận đang đánh kết thúc như bỏ chạy, báo "… đã tẩu thoát", không quà |
| Nhận quà | Hòm thư: `s2c/1222` (thư mới), `s2c/1256` "Quà tham gia Bạch Hổ đã gửi vào hộp thư" ngay lúc boss chết [Đo BH2] | [Hòm thư](mail.md): mỗi phần quà (tham gia, top, kết liễu) một thư, gửi ở nhịp sau của đồng hồ boss cho mọi người có quà, đang đánh, đã ra trận hay đã thoát. Người đang online nhận BossReward (tóm tắt), MailNew mỗi thư, MailUnread, Notice. Quà nằm trong thư tới khi nhận, nên túi đầy không mất gì |
| Tin của server | `s2c/45`: "… đã phá vỡ Phong Ấn, đang ẩn náu tại …", "… vừa bị tiêu diệt bởi @…, công lớn thuộc về @… (51-100) và @… (30-50)" [Đo BH2] | cùng câu (kênh 2): người đứng đầu mỗi bậc, bậc cao trước [Đo một lần BH2: (51-100) rồi (30-50); có thể gốc xếp theo sát thương], nhãn bậc như gốc "(51-100)", bậc cuối "(151+)" [Đoán: gốc chỉ thấy hai bậc dưới], cuối câu "Xem kết quả ở mục Bạch Hổ" (05/12). Câu "Sứ quân … dẫn đầu Bạch Hổ hôm nay" [Đo BH2] là tin riêng sau thưởng sứ quân (chỉ khung chat, khi boss bị tiêu diệt; [clan.md](clan.md#thưởng-bạch-hổ)). Câu tẩu thoát là [Đoán] |
| Nhiệm vụ | | bước "Gây N sát thương" cộng phần sát thương thật sự trừ vào máu chung (thắng, thua hay thoát); nhiệm vụ ngày "Tiêu diệt Boss" đếm khi trận thắng (boss chết) và quái có `boss = true` |

## Bình Huyết Linh

Game gốc [Đo, lời vật phẩm và `s2c/1256` BH2]: mặc Băng Kiếm (292) và mang Bình Huyết Linh (Rỗng) (16) trong túi khi đánh
Bạch Hổ; gây đủ sát thương thì bình rỗng thành Bình Huyết Linh (Đầy) (17), tối đa 3 bình mỗi lần boss xuất hiện; không mặc
Băng Kiếm thì "Cần mặc Băng Kiếm để làm đầy Bình Huyết Linh". Ngưỡng sát thương chưa đo (RQ7).

Server (`boss::vial`, gọi ở cuối mỗi trận đánh boss thế giới, thắng, thua hay hết trận vì boss chết; trận bỏ dở vì rớt mạng
không tính):

- Không có bình rỗng trong túi: không tính, không báo. Có bình mà không mặc Băng Kiếm: báo câu trên, sát thương trận đó
  không dồn.
- Sát thương thật sự trừ vào máu chung của trận dồn vào tiến độ của người đó trong phiên; mỗi `vial_damage` của bậc làm
  đầy một bình [project đặt: mặc định bằng ngưỡng tham gia của bậc, 12.000 ở bậc 51–100; sửa ở trang admin Boss thế
  giới]. Một trận đủ nhiều thì đầy nhiều bình cùng lúc, không quá số bình rỗng đang mang và `vial_max`.
- Bình khoá dùng trước; bình đầy giữ khoá của bình rỗng. Túi không còn chỗ (bình rỗng còn nhiều hơn 1 trong chồng) thì
  báo "Hành trang đầy, chưa làm đầy được …", sát thương vẫn giữ cho trận sau.
- Đủ `vial_max` bình thì thôi dồn và báo "Lần này đã làm đầy đủ 3 …"; chưa đủ một bình thì báo phần trăm của bình kế tiếp.
  Các câu này [project đặt]. Tiến độ chỉ ở bộ nhớ của phiên (server khởi động lại giữa phiên thì mất phần dồn dở).
- Bình đầy mở bằng Dùng ([open.md](open.md)): Kim Thạch, Huyết Thạch, Lông Vũ, Vuốt Quỷ.

## Thư quà

- Ngày trong thư theo giờ Việt Nam của lúc mở phiên. Vật phẩm trong thư khoá giao dịch như game gốc, trừ món admin đặt Không khóa ([items.md](items.md#quà-cấu-hình-khoá-từng-món)).
- Mỗi thư có khoá chống trùng `boss:<spawn>:<lúc mở phiên>:<join|top|kill>` (người nhận nằm sẵn trong khoá duy nhất của bảng thư). Gửi lỗi database thì phần quà đó trả lại vào bể và thử lại sau 5 giây (`PAYOUT_RETRY_MS`), không thử mỗi nhịp; thư đã gửi không gửi lại.
- Phần quà chưa gửi chỉ nằm trong bộ nhớ (bể quà của phiên, đống đồ của boss lang thang). Lúc dừng server (README.md, mục "Dừng server") `serve` gửi ngay mọi phần còn trong bể, kể cả phần đang chờ thử lại (`tasks::boss::flush`; phiên vừa hết mà đồng hồ boss chưa kịp lấy sự kiện thì lịch sử phiên và thưởng sứ quân của nó cũng được giao ở đây), lấy nốt đống đồ boss lang thang (`tasks::map_boss::flush`) và chờ các việc gửi dở, lịch sử phiên, thưởng sứ quân (`Shared::spawn_job`) tối đa 10 giây; bước này chạy cùng lúc với lần ghi sổ sứ quân cuối, không chờ nó. Phần vẫn không gửi được (database lỗi) ghi `error!` kèm spawn, phiên, nhân vật để quản trị gửi tay; khoá chống trùng giữ cho không ai nhận hai lần. Server bị tắt ngang (SIGKILL, mất điện) thì các phần này mất như trước.

## Máu chung tới người chơi

Người vừa vào trận nhận một BossHp ngay sau BattleStart (client dựa vào đó để hiện nút Bảng công trạng trong trận). Ai đã vào đánh trong phiên (kể cả đã thua, đang chờ) nhận BossHp qua kênh của `presence`, tối đa một gói mỗi 300 ms (`HP_EVERY_MS`); các lần trừ ở giữa gộp lại, máu cuối luôn được gửi (đồng hồ của boss, nhịp 100 ms); lúc boss chết gửi ngay máu 0. Lúc phiên hết mỗi người nhận BossBoard của mình (như "Kết quả Bạch Hổ", `s2c/1275`), người ở bản đồ của boss nhận lại Mobs. Client hỏi bảng bất cứ lúc nào bằng c2s BossBoard (spawn 0: boss thế giới đầu tiên). Trong gói Mobs, boss thế giới có trạng thái 0 khi đang mở (ai cũng thách đấu được), 2 khi chưa xuất hiện, đã chết, đã tẩu thoát.

## Đồng hồ và bộ nhớ

Đồng hồ mở phiên đúng giờ, tẩu thoát khi hết giờ, phát máu đang chờ, gửi thư quà. Trạng thái boss (phiên, máu, sát thương từng người) chỉ ở bộ nhớ: tắt server giữa phiên thì phiên đó mất (game gốc cũng chỉ có một phiên mỗi tối); có lịch thì chạy lại trong giờ là mở phiên mới đầy máu tới hết giờ. Quà chỉ ở bộ nhớ từ lúc boss chết tới nhịp đồng hồ sau (≤ 100 ms) và trong lúc chờ thử lại khi database lỗi: tắt server đúng lúc đó thì mất quà của phiên đó; thư đã gửi thì nằm trong database.

Kết nối giữ phiên boss đã vào đánh (kênh `watch` của boss): vòng chính chờ cả kênh này, nên boss chết thì trận đang đánh kết thúc ngay dù người đó đang chờ tới lượt. Khoá của boss có thể giữ khi đẩy gói vào kênh của người khác (để máu đi đúng thứ tự); `presence` không lấy khoá của boss.

## Lịch sử phiên

**Khác game gốc, chủ game chọn 08/12.** Game gốc (`s2c/1275`, BossBoard 71 của bản làm lại) chỉ có phiên gần nhất. Bản làm
lại giữ mọi phiên đã hết, cả bảng, mãi mãi ([17-bach-ho.md](../../../docs/app/events/17-bach-ho.md#bản-làm-lại-lịch-sử-phiên-khác-game-gốc-chủ-game-chọn-0812)).

- Lúc phiên hết (bị tiêu diệt hay tẩu thoát), `Pool::end` dựng `boss::Record` (spawn, số phiên của lần chạy server, lúc mở,
  lúc hết, kết quả, máu còn và máu tối đa, số người đã vào đánh kể cả 0 sát thương, người kết liễu với bậc và sát thương, mỗi
  bậc: khung cấp, ngưỡng, số người, **mọi dòng** đã xếp hạng, không cắt ở `BOARD_ROWS`) và gửi kèm `Event::Ended`.
- Việc chạy nền boss (`tasks/boss.rs`) lấy sự kiện khi đã nhả khoá boss rồi `tokio::spawn` một lần ghi
  (`BossStore::boss_session_insert`, một transaction). Lỗi database: thử lại mỗi `PAYOUT_RETRY_MS` (5 giây), tối đa 120 lần
  (chừng 10 phút), ghi log lần đầu và lần cuối. Khoá `UNIQUE (spawn, started_at)`: ghi lại một phiên đã ghi trả mã cũ,
  không thành hai dòng.
- Phiên **còn mở** lúc server dừng thì mất (trạng thái boss chỉ ở bộ nhớ, [Đồng hồ và bộ nhớ](#đồng-hồ-và-bộ-nhớ)); phiên đã
  hết mà chưa kịp ghi (dừng trong lúc ghi hay đang chờ thử lại) cũng mất.
- Bảng (migration 0056): `boss_sessions` (một dòng mỗi phiên; `outcome` 1 bị tiêu diệt, 2 tẩu thoát; `killer_*` NULL khi
  tẩu thoát), `boss_session_tiers` (mỗi bậc), `boss_session_rows` (mỗi dòng: hạng, mã nhân vật, tên và cấp như lúc vào
  đánh, sát thương, đủ ngưỡng). Tên lưu theo lúc đánh, nên đổi tên sau đó không đổi lịch sử.
- Trong game (dùng được cả trong trận): c2s BossHistory `u32 spawn (0: boss thế giới đầu tiên), u16 trang` → s2c
  BossHistory, 20 phiên một trang (`HISTORY_PAGE`), mới trước (lúc mở giảm dần), mỗi phiên kèm người đứng đầu mỗi bậc có
  người đánh; spawn không phải boss thế giới: Notice như BossBoard; trang quá trang cuối: danh sách trống. c2s BossSession
  `u64 mã` → s2c BossSession: mã, lúc hết rồi đúng bố cục BossBoard (trạng thái 1 hay 2, giờ mở tới 0). Mỗi bậc tối đa
  255 dòng (`HISTORY_ROWS`, số dòng vẫn là `u8`), và các dòng của cả gói không quá `HISTORY_ROW_BYTES` (56.000 byte, chia đều
  cho các bậc) để vừa một khung 64 KiB; `count` vẫn là số người của cả bậc. Dòng "của mình" tìm trên cả bảng. Mã không có:
  Notice "Không tìm thấy phiên boss N" (khoá `boss.no_such_session`). Lỗi database khi đọc: như Bảng xếp hạng, gửi lỗi máy
  chủ và đóng kết nối.
- Trang quản trị: `GET /bosses/history`, `GET /bosses/history/{id}` (mọi dòng, không cắt), [admin.md](admin.md).

## Boss bản đồ

Boss `boss = true` có khai trong `[[map_boss]]` (luật ở `crates/core/src/boss/map.rs`, đồng hồ `crates/server/src/tasks/map_boss.rs`) là **boss máu chung**: mỗi con đứng ở một khu, ai ở khu đó cũng đánh vào cùng một thanh máu. Boss không khai thì vẫn như quái thường (một người một con, mỗi trận đầy máu).

Game gốc: máu boss giữ lại giữa các trận (Thủ Lĩnh Sơn Tặc 5.000 → 4.637 → 4.453 qua hai trận) và server báo "BOSS … đang ở <map>: khu 0, 1, …, 9" [Đo 10-quests B4, 08-server-map-zone]. Máu chung giữa nhiều người, máu riêng từng khu hay chung cả bản đồ, thời gian xuất hiện lại: [Chưa đo].

```toml
[[map_boss]]
spawn = 34            # [[spawn]] của con boss (quái boss = true, không phải world_boss)
enabled = true        # false: mọi con biến mất, không đánh được; bật lại thì ra đủ con
zones = [0, 1, 2]     # khu được xuất hiện; không khai: khu 0–9
count = 2             # số con sống cùng lúc, mỗi con một khu khác nhau; 0 / không khai: mọi khu của zones
hp = 5000             # máu chung mỗi con; không khai: hp của quái
respawn_secs = 600    # một con chết thì bao lâu sau con mới ra; không khai: respawn_secs của spawn
spots = [[1280, 672], [3232, 224]]  # chỗ đứng (x, y) bốc mỗi lần một con ra; không khai: x, y của spawn
```

Lúc khởi động server kiểm: spawn có thật, quái là boss, không trùng `[[world_boss]]`, không khai hai lần, `zones` không trống, khu < 100 và không trùng, `count` ≤ số khu, `hp` > 0, `respawn_secs` 1–604.800, mọi chỗ của `spots` nằm trong bản đồ.

| Luật | Server [project, trừ chỗ ghi Đo] |
|---|---|
| Xuất hiện | Bật lên (hay khởi động) thì ra ngay `count` con, mỗi con một khu ngẫu nhiên còn trống trong `zones`. Một con chết thì sau `respawn_secs` một con mới ra ở một khu còn trống. Lời báo kênh hệ thống "BOSS <tên> đang ở <map>: khu a, b" (câu như `s2c/45` của game gốc, ở đây báo lúc xuất hiện); lúc khởi động server thì không báo (chưa ai vào game). Chỉ vào khung chat, không lên thanh tin chạy (`Presence::announce_chat_only`, tên người gửi `chat`; chủ game chọn 05/12, gốc có lên thanh) |
| Chỗ đứng | Mỗi con mới ra đứng ở một chỗ bốc ngẫu nhiên trong `spots` (giữ tới khi chết); gói Mobs và tầm thách đấu dùng chỗ đó. Game gốc cho boss ra lại ở ô khác sau mỗi lần bị hạ, mọi ô đều trên làn của quái, trải khắp bản đồ [Đo: `docs/app/mob-paths.md#boss`]; luật chọn ô của server gốc chưa biết, `spots` = các ô đã thấy (`data/maps.json` `bosses[].cells`) |
| Gói Mobs | Boss có con ở khu đó: trạng thái 0 (đánh được, nhiều người cùng lúc); không có: 2 (như chưa hồi sinh) |
| Thách đấu | Không ai giữ riêng con boss. Khu không có con: "<tên> chưa xuất hiện ở khu này" |
| Máu | Máu trong trận đặt bằng máu chung trước mỗi lượt; mỗi nước trừ phần sát thương vừa gây vào máu chung (quá máu còn lại thì chỉ tính phần còn lại). Tim, kỹ năng hồi máu của boss không hồi máu chung |
| Hạ boss | Người kết liễu thắng với thưởng thường của quái (EXP, Xu, đồ rơi), kể cả khi mất kết nối ngay sau nước kết liễu. Người khác đang đánh con đó thắng ở lượt kế tiếp (hay khi hết giờ lượt, hay khi bị quái đánh gục trong lúc con boss đã chết), **không thưởng**, vẫn tính nhiệm vụ "Đánh bại", nhiệm vụ ngày "Tiêu diệt Boss" và bước "Gây N sát thương". Con boss biến mất khỏi khu (gói Mobs mới cho người trong khu) |
| Thua, bỏ chạy, mất kết nối | Như đánh boss: không mất EXP; sát thương đã trừ vẫn giữ |
| Đổi cấu hình lúc chạy | Đồng hồ đồng bộ mỗi 0,5 s với dữ liệu đang chạy: bớt `count` thì bỏ con không ai đánh trước; bỏ khu khỏi `zones` thì con ở khu đó biến mất; `hp` mới áp cho con xuất hiện sau; `enabled = false` thì mọi con biến mất (người đang đánh thắng không thưởng ở lượt kế tiếp), quái vẫn coi là boss bản đồ nên trạng thái 2 và không đánh được; bỏ hẳn khỏi bảng thì mọi con biến mất và spawn đó thành quái thường đánh riêng như trước khi có `[[map_boss]]` |
| Bộ nhớ | Máu, con nào ở khu nào chỉ ở bộ nhớ: khởi động lại thì ra lại đủ con đầy máu |

`data/world.toml` khai cả 15 boss bản đồ (Thủ Lĩnh Sơn Tặc … Nguyễn Bá Dực, Vệ Xích của M3 từ 02/12) với mặc định và `spots`, do `tools/world-from-data.py` sinh. Trang quản trị: màn **Boss bản đồ** sửa bảng lúc chạy, xem khu đang có con, máu, người đánh, cho con đang chờ ra ngay ([admin.md](admin.md#boss-bản-đồ)).

## Boss lang thang

Boss thế giới lang thang theo mô tả của chủ game (02/12): **Chằn Tinh** (cấp 75, 4.000.000 máu) ở Bạch Nham, Phong Nguyên, Tiên Cốc, Tam Khê; **Hà Bá Tướng** (cấp 110, 10.000.000 máu) ở Nguyệt Đàm, Tân Trạch. Tới 18/12 hai con này là Hổ Tinh (hình 100180) và Tam Đầu Ma Cẩu (101030) như server gốc; 18/12 chủ game cho vẽ lại thành hai boss mới, giữ cấp, máu, chỗ ra (tấm 102410, 102420, [mob-art](../../../docs/remake/mob-art.md#boss-lang-thang-vẽ-lại-1812)). Cả server một con mỗi loại; con xuất hiện thì toàn server được báo; bị hạ thì 30 phút sau ra lại ở nơi khác; kết liễu rớt ngẫu nhiên 1 món (Đá cấp 6, Xu không khóa, Trứng Linh Điểu / Thần Ưng, Nhẫn Luyện Ngục, trang bị cấp 51 / 101, Rương Đá Nâng Cấp). Server gốc báo bằng `s2c/45`: "Hổ Tinh đã xuất hiện tại Tam Khê khu 52", "Tam Đầu Ma Cẩu vẫn đang ở Nguyệt Đàm khu 11" [Đo: captures/hb1-2026-12-02, tq-2026-12-02]; chưa đánh trận nào.

Chủ game đổi ngày 18/12: người kết liễu không còn nhận đồ rơi của quái; đánh như Bạch Hổ (trận tính giờ, đòn theo % máu, có đòn đấm chết luôn) và quà là các phần quà admin đặt, chia cho người đủ sát thương, cùng quà kết liễu nếu admin đặt (bảng dưới).

Chủ game đổi ngày 19/12: nhóm này tên là **Yêu Ma Loạn Thế** (tên trên trang quản trị và trong tin báo; code và tài liệu vẫn gọi là boss lang thang, khoá `roam`). Cách đánh chọn được từng con trong admin, mặc định **theo lượt** (`fight`), mỗi cách có số đòn riêng.

Server làm bằng boss bản đồ: mỗi bản đồ một `[[spawn]]` + `[[map_boss]]`, cùng tên `roam`:

```toml
[[map_boss]]
spawn = 622           # Chằn Tinh, Bạch Nham
roam = "Chằn Tinh"    # mọi [[map_boss]] cùng roam là một con của cả server
hp = 4000000
zones = [0, 1, …, 99] # khu được ra (server gốc báo khu 79, 52, 11)
respawn_secs = 1800   # chết thì 30 phút sau con mới ra
spots = [[4224, 480], …]  # chỗ đứng: các ô boss bản đồ của bản đồ đó
fight = "turns"       # "turns" theo lượt (không khai) hay "timed" tính giờ như Bạch Hổ
turn_blow_pct = [10, 15]  # theo lượt: mỗi đòn trừ 10–15% máu tối đa của người chơi (không khai: [10, 15])
turn_kill_pct = 3     # theo lượt: 3% đòn đấm chết luôn (không khai: 3)
blow_pct = [30, 50]   # tính giờ: mỗi đòn trừ 30–50% máu tối đa (không khai: [30, 50])
kill_pct = 10         # tính giờ: 10% đòn đấm chết luôn (không khai: 10)
remind_secs = 600     # còn sống thì 10 phút nhắc cả server một lần; 0 không nhắc, hay 60–86.400 (không khai: 600)
loot_min = 10000      # phải gây từ chừng này sát thương mới được chia quà (không khai: 10.000)
prizes = [            # các loại phần quà; trống thì boss chết không ai được gì
  { count = 18, picks = [{ item = 606, qty = 2, weight = 70 }, { item = 40, qty = 50000, weight = 30 }] },
  { count = 2, picks = [{ item = 748, weight = 1, locked = false }] },
]
last_hit = [          # quà kết liễu: thêm một món cho người hạ boss; trống thì không có
  { item = 42, qty = 50, weight = 80 }, { item = 748, weight = 20 },
]
```

`fight`, `turn_blow_pct`, `turn_kill_pct`, `blow_pct`, `kill_pct`, `remind_secs`, `loot_min`, `prizes`, `last_hit` đặt chung cho cả con (admin sửa một ô cho mọi bản đồ của nhóm); server đọc theo spawn con boss đang đứng.

| Luật | Server [project] |
|---|---|
| Một con | Cả nhóm `roam` lúc nào cũng đúng một con sống, ở một khu bốc trong `zones` của một spawn; `count` bỏ qua. Đổi cấu hình để lại hơn một con thì giữ con đầu, bỏ phần còn lại |
| Ra lại | Bị hạ thì sau `respawn_secs` của spawn vừa chết con mới ra ở **spawn khác** lần trước (nhóm chỉ một spawn thì chỗ cũ), khu và chỗ đứng ngẫu nhiên. Khởi động server thì ra ngay (nhịp đầu báo "vẫn đang ở"); đổi cấu hình làm mất con đang sống cũng ra ngay ở spawn khác, người đang đánh con bị bỏ thắng không thưởng |
| Báo | Ra: cả server "Yêu Ma loạn thế! <tên> đang tác oai tác quái tại <bản đồ> khu N". Còn sống: cứ `remind_secs` (10 phút [Đoán: nhịp gốc chưa đo]) báo "<tên> vẫn đang tác oai tác quái tại <bản đồ> khu N"; 0 thì không nhắc (khởi động server vẫn báo một lần). Câu của chủ game 19/12, khác câu gốc ở trên. Cả hai chỉ vào khung chat, không lên thanh tin chạy (như boss bản đồ máu chung) |
| Trận | `fight` chốt lúc vào trận (admin đổi giữa chừng thì trận đang đánh giữ cách cũ). **Theo lượt** (mặc định, chủ game 19/12): như boss bản đồ thường, boss đi viên sau nước của người chơi; nước nào của nó ăn kiếm hay ra kỹ năng gây sát thương thì trừ `turn_blow_pct` %, `turn_kill_pct` % đòn trừ hết máu. Mô phỏng (số trận nhỏ, người chơi chỉ hồi bằng viên tim): boss gây sát thương ở khoảng 1/5 nước của nó, 10–15% và 3% thì người chơi trụ khoảng 45 nước; 20–30% và 5% khoảng 20 nước. **Tính giờ** (như Bạch Hổ, chủ game 18/12): người chơi đi liên tục, boss đánh một đòn mỗi `timed_blow_secs` (25–31 giây), trừ `blow_pct` % **máu tối đa** của người chơi (bốc đều, làm tròn lên), `kill_pct` % đòn trừ hết máu (client thấy như chí mạng). Cả hai cách: đòn không hụt, không bị cản, không bị hấp thụ, không theo P.Thủ: người chơi mạnh đồ tốt vẫn chỉ đứng được vài đòn. Hồi sinh của người chơi vẫn chạy |
| Máu chung | Như boss bản đồ: mọi người ở khu con boss đang đứng đánh vào một thanh máu; mỗi phần sát thương trừ được ghi cho người gây ra (giữ qua nhiều trận, mất khi server khởi động lại cùng thanh máu) |
| Thua, thoát | Như Bạch Hổ: hồi đầy máu (`lose_hp_percent`), không mất EXP, sát thương đã gây vẫn tính, vào lại ngay |
| Thưởng trận | Không EXP, Xu, đồ rơi, kể cả người kết liễu (như Bạch Hổ); nhiệm vụ vẫn tính như thắng không thưởng |
| Chia quà | Admin đặt `prizes`: mỗi loại có `count` phần giống nhau, mỗi phần là một danh sách món (`item`, `qty`, `weight`, `locked` mặc định khoá; mã 40–42 là Xu, Xu khóa, Kim). Boss chết: người gây từ `loot_min` sát thương, mỗi người **tối đa một phần**. Số người không quá số phần thì ai cũng được; đông hơn thì bốc người theo trọng số sát thương, không lặp (gây gấp đôi thì cơ hội gấp đôi), người không trúng nhận Notice "không nhận được phần quà nào". Mỗi người trúng được bốc một phần trong các phần còn lại (bốc đều theo phần: loại có nhiều phần dễ ra hơn), rồi một món trong phần đó theo `weight`. Ví dụ 20 phần mà 2 người đủ sát thương: bốc 2 phần trong 20 cho 2 người. Quà đi qua thư "Quà chia <boss>" ghi hạng sát thương; tiền vào tiền của thư, vật phẩm vào món của thư (như quà boss thế giới). Thư có khoá chống trùng (spawn, lần xuất hiện, lúc chết, người); database lỗi thì thử lại mỗi 5 giây, tối đa 120 lần. Cả server được báo (khung chat) "<boss> đã bị hạ tại <bản đồ>: N phần quà chia cho M người gây từ X sát thương". Trần: 50 loại, tổng 500 phần, 20 món mỗi phần |
| Quà kết liễu | Chủ game 18/12: admin đặt `last_hit` (danh sách món như một phần quà, 1–20 món). Người chém nhát hạ boss, nếu đã gây từ `loot_min` sát thương, được **thêm** một món bốc theo `weight`, ngoài phần quà chia (trúng hay không). Thư riêng "Quà kết liễu <boss>" (chữ như thư kết liễu Bạch Hổ), khoá chống trùng riêng (`…:last`), thử lại như thư quà chia. Người kết liễu có quà này mà không trúng phần chia thì không nhận Notice "không nhận được phần quà nào". Trống: không có quà kết liễu |
| Rớt | Bảng rơi của quái (`drops`, `drop_one`) không dùng cho boss lang thang nữa: trận không rơi gì, quà chỉ đến từ `prizes` |
| Admin | "Ra ngay" trên một spawn của nhóm cho con kế tiếp ra ngay, có thể ở spawn khác trong nhóm (trả spawn và khu nơi nó ra); giờ ra kế tiếp và số chờ là của cả nhóm; số con muốn có luôn 1. Phần quà đặt ở Boss › Boss bản đồ › Boss lang thang |
| Chỗ đứng | Các ô boss bản đồ của bản đồ đó, nên có thể trùng chỗ với boss bản đồ thường cùng khu [Đoán: chỗ gốc chưa đo] |

Số đoán (`ROAMING` của `tools/world-from-data.py`): Tấn công, P.Thủ (ước theo cấp như boss), hình (vẽ mới 18/12: Chằn Tinh 102410, Hà Bá Tướng 102420; trước đó 100180, 101030 chọn theo hình vẽ trong các tấm chưa loại nào dùng), Xu mỗi lần (30.000 / 60.000), nhẫn (Chằn Tinh: Luyện Ngục Tầng 2, 3; Hà Bá Tướng: Tầng 4), trang bị (Chằn Tinh cấp 51, Hà Bá Tướng cấp 101; 12 món mỗi cấp), trọng số các nhóm.

## Cờ boss gửi client

Gói Mobs không có cờ boss. Server gửi riêng **MobBosses** (s2c 32, `u16 n, n × u32 mã quái`): mã các loại quái
`boss = true` trong các con của khu, ngay trước Mobs khi vào bản đồ, đổi khu, và gửi lại (trước Mobs) khi quản trị viên sửa
quái (`resend_mobs`). Client Unity tô tên đỏ và bỏ các con này khỏi danh sách Tự động theo gói, kể cả boss không có trong
`MapEntities.json` của client (Chằn Tinh, Lôi Tướng, Hà Bá Tướng, Vệ Xích Hóa Ma, Bạch Hổ Thống Lĩnh, Hàn Băng Long,
Hắc Viêm Ma). Không tăng số giao thức: client cũ bỏ qua gói lạ; server cũ không gửi thì client mới đoán theo
`MapEntities.json` như trước. Đổi cờ boss lúc đang chạy: con đã đứng trên bản đồ giữ màu tên và chỗ trong danh sách Tự
động cũ tới khi người chơi vào lại bản đồ hay đổi khu.

## Chưa có

Bạch Hổ thật đã vào `data/world.toml` (tối 02/12: Hang Bạch Hổ M24, ô (17, 10), `daily = "21:00"`, 4 bậc mặc định); còn thiếu: máu thật (5,4 triệu là ước lượng, `BACH_HO` của `tools/world-from-data.py`); Tấn công, P.Thủ thật của boss (chủ game chỉnh tay theo bậc 08/12, bỏ chênh cấp: xem dòng Sức đánh ở [Luật](#luật)); ngưỡng thật của Bình Huyết Linh; +3 Điểm năng động; bảng `c2s/1252` riêng (BossBoard đã gồm cả hai bảng của game gốc).
