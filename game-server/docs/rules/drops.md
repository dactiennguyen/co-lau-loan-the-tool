# Đồ rơi

Thay mục "Đồ rơi" của README cũ. Luật thuần ở `crates/core/src/ground/` (bốc đồ, kho đồ trên đất, nhặt), gói ở `crates/server/src/packets/ground/`, nối với kết nối ở `crates/server/src/handlers/ground.rs`, đồng hồ dọn ở `crates/server/src/tasks/ground.rs`; cấu hình `[ground]` và `[[drop_band]]` trong `data/world.toml`.

Như game gốc ([13-drops-items](../../../docs/app/events/13-drops-items.md#đồ-trên-đất)): thắng quái thì đồ **rơi xuống đất**, không vào thẳng túi.

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Khi nào rơi | Chỉ trận thắng; 0/15 trận thua có đồ [Đo G1]. Quái thấp hơn mình quá 20 cấp không rơi gì (Cẩm nang: "thấp hơn bạn hơn 20 cấp thì không có kinh nghiệm, vàng và đồ rơi", đúng ở NP1). Boss thế giới không rơi (Cẩm nang) | thắng quái đứng trên bản đồ, không quá `reward_max_gap` (20) cấp dưới mình; không rơi khi thua, bỏ chạy, thoát giữa trận, tỷ thí (spawn 0), boss thế giới. Boss bản đồ (`boss = true`) rơi như quái thường [Đoán] |
| Chỗ rơi | Đúng chỗ nhân vật đứng, các món của một trận cách nhau 32 [Đo G1, P3] | (x, y) server giữ của người thắng, món sau cách `spacing` (32), không quá mép phải bản đồ |
| Ai thấy | Cả map: `s2c/1182` khi rơi, `s2c/1183` khi mất, `s2c/1184` lúc vào map [Đo] | GroundAdd, GroundRemove cho mọi người trên bản đồ; GroundList lúc vào game, qua cổng. Người làm rơi, người nhặt nhận thẳng trong lượt trả lời của mình, người khác qua kênh của `presence` |
| Giữ riêng | Người khác bị từ chối ở 5–7 s và 16 s, nhặt được từ 17 s [Đo K3] | `protect_secs` = 16: trong 16 s chỉ người làm rơi nhặt được, người khác nhận "Không thể nhặt vật phẩm của người khác" (câu game gốc, K3); bản ghi mang mã người làm rơi và số ms còn giữ để client tự biết |
| Hết hạn | Khoảng 600 s (mọi món ở P3 hết hạn sau 601 s) [Đo] | `expire_secs` = 600; đồng hồ dọn mỗi 0,5 s gửi GroundRemove lý do 1; món hết hạn mà chưa dọn cũng không nhặt được, không có trong GroundList |
| Nhặt | `c2s/1188` uuid; không cần đứng gần (nhặt được từ 1430 px) [Đo K3] | PickUp theo mã, chỉ cần cùng bản đồ; không trong trận |
| Tranh nhau | | món được lấy ra khỏi đất dưới khoá trước khi cộng: hai người cùng nhặt thì đúng một người được, người kia nhận "Không thể thực hiện" (câu của game gốc khi nhặt món đã mất hay mã không có, K3) |
| Xu khóa | Vào ví, `s2c/46`, "Bạn vừa nhận được 474 Xu khóa" [Đo P3, G2] | vào ví (CharacterInfo), Notice "Bạn vừa nhận được 1.639 Xu khóa" (số viết như game, `wallet::amount_text`); tính cho nhiệm vụ ngày Nhặt xu |
| Món | Vào ô trống, "Bạn vừa nhận được Áo Âu Lạc" [Đo K3, G2] | vào túi **đã khoá giao dịch**, giữ hệ và phẩm chất của món rơi (BagSlots); nhiều cái thì "Bạn vừa nhận được 2 Gỗ Bậc 1" [project đặt: chưa thấy câu của game cho món nhiều cái] |
| Túi đầy | [Chưa đo] | "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (câu của game ở chỗ khác), món nằm lại trên đất (giữ mã, lúc rơi); Xu khóa vẫn nhặt được |
| Lưu | Server gốc giữ, tắt server thì [Chưa rõ] | chỉ trong bộ nhớ (một `Mutex`, không giữ qua `.await`); tắt server là mất. Mỗi bản đồ tối đa `max_per_map` (200) món, quá thì món cũ nhất bị bỏ (GroundRemove lý do 2) [project đặt; P3: M10 khu 0 có 20 món] |

Món đã lấy ra khỏi đất mà không nhận được (túi đầy, lỗi database) thì trả về chỗ cũ, giữ mã và lúc rơi; đã hết hạn thì không trả và người nhặt được báo món đã mất.

## Bảng đồ rơi

`[[drop_band]]`, theo cấp quái. Mỗi lần bốc độc lập: với xác suất `chance` rơi một món bốc đều trong `items`, số lượng bốc đều trong `min..=max`. Trang bị rơi ra có hệ bốc đều (Hỏa, Lôi, Thủy; game gốc: cùng một món rơi ra đủ ba hệ) và phẩm chất `quality` (mặc định 1 Hiếm, như mọi trang bị rơi đã thấy); món khác không hệ, phẩm chất 0. `drops` riêng của `[[mob]]` (mỗi loại theo `chance`) vẫn rơi thêm, trước các lần bốc của bậc (cũng xuống đất). Quái không thuộc bậc nào thì chỉ rơi `drops` riêng.

Số đo G1 (93 trận thắng cấp 7–20; ở cấp 7–10: 59/93 trận có đồ, 71 món): 63% trận thắng có đồ, trung bình 0,76 món; Xu khóa ở 44% trận thắng, Đá 20%, trang bị 10%, Trứng Gà 2%; trung bình 63 Xu khóa trên đất mỗi trận thắng ở M1. Bốc độc lập theo đúng bốn tỉ lệ này cho 60% trận có đồ (trong khoảng tin cậy 53–73%) và trung bình đúng 0,76 món (test `the_builtin_table_drops_like_the_measured_battles`).

| Cấp quái | Xu khóa mỗi đống (44%) | Đá (20%) | Trang bị (10%) | Trứng Gà (2%) | Nguyên liệu (30%) |
|---|---|---|---|---|---|
| 1–10 | 121–148 [Đo M1, quái cấp 7–10] | cấp 1–2 [Đo] | Nón Lá, Khăn Vòng, Muôi Sắt, Nhẫn Trơn [3 món đã thấy ở M1] | có | không |
| 11–20 | 205–250 [Đo M2, cấp 11–13] | cấp 2–3 [Đo] | Khăn Vòng, Áo Hào Kiệt, Ngư Tinh Kiếm [đã thấy ở M2], Kiếm Hào Kiệt, Rìu Âu Lạc | có | không |
| 21–30 | 290–360 [Đoán: nội suy] | cấp 2–3 [Đoán] | mọi trang bị cấp 1 của file | có | không |
| 31–45 | 381–476 [Đo M10 cấp 40, P3, một lần] | cấp 3–4 [Đo] | như trên | có | Gỗ, Quặng, Da, Linh Thạch Bậc 1 ×2–6 [loại, số lượng Đo; tỉ lệ Đoán] |
| 46–59 | 490–615 [Đoán] | cấp 4–5 [Đoán] | như trên | có | Bậc 1 [Đoán] |
| 60–79 | 640–795 [Đoán] | cấp 5–6 [Đoán] | như trên | có | Bậc 2 [Đoán] |
| 80–99 | 1.300–1.620 [Đoán] | cấp 6–7 [Đoán] | như trên | có | Bậc 2 [Đoán] |
| 100–150 | 1.900–2.370 [Đoán] | cấp 7–8 [Đoán] | như trên | có | Bậc 3 [Đoán] |

- Đống Xu khóa từ cấp 46 là **đoán**: lấy đống đo ở cấp 40 nhân với tỉ số Xu khóa nhặt trung bình mỗi trận thắng của app theo cấp người chơi ([14-npc](../../../docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày): 133 ở cấp 30–49, 172 ở 50–59, 213–233 ở 60–79, 380–531 ở 80–99, 662 ở 100–109). Với bảng này Nhặt xu (500 + 50 × cấp Xu khóa) cần khoảng 12–16 trận thắng tới cấp 79, 6–8 trận từ cấp 80 (đánh quái cùng cấp), game gốc 9–22: các bậc từ 80 có lẽ đang cho nhiều Xu khóa quá.
- Đá tăng một cấp mỗi bậc, nguyên liệu Bậc 2 từ cấp 60, Bậc 3 từ cấp 100, tỉ lệ nguyên liệu 30%, và bốn tỉ lệ của cấp 7–20 cho mọi bậc: **đoán**. Ở M10 (P3) nguyên liệu là phần lớn đồ còn nằm trên đất (13/20 món), nhưng đó là đồ người chơi bỏ lại, không phải tỉ lệ rơi.
- Trang bị rơi là các món cấp 1 đã có trong `data/world.toml` (chỉ số cố định của món, game gốc mỗi món rơi ra có 2 chỉ số ngẫu nhiên). Game gốc ở cấp 40 rơi cả trang bị cấp 21 (Nhẫn Thái Cực, Nón Tiên Phong) mà file chưa có.
- Món mới (`data/world.toml`, cạnh Đá): Da, Quặng, Gỗ, Linh Thạch Bậc 1–3 (mã game 592–594, 598–600, 604–606, 610–612, chồng 999); **Trứng Gà mã 10003** (mã game 3 trùng Kiếm gỗ của bộ mẫu, nên 10000 + mã như Kim Đan Dược), chưa đập được.

## Cấu hình

```toml
[ground]                  # không khai thì đúng các số này
protect_secs = 16         # chỉ người làm rơi nhặt được trong 16 s
expire_secs = 600         # món mất sau 600 s
max_per_map = 200         # tối đa mỗi bản đồ, quá thì bỏ món cũ nhất
spacing = 32              # khoảng cách giữa các món của một trận

[[drop_band]]
min_level = 1
max_level = 10
rolls = [
  { chance = 0.44, items = [41], min = 121, max = 148 },   # 41: Xu khóa, vào ví lúc nhặt
  { chance = 0.20, items = [411, 412] },                   # Đá cấp 1–2
  { chance = 0.10, items = [48, 99, 264, 306] },           # trang bị: hệ ngẫu nhiên, quality mặc định 1 (Hiếm)
  { chance = 0.02, items = [10003] },                      # Trứng Gà
]
```

Lúc khởi động server kiểm: các bậc không chồng nhau, `1 ≤ min_level ≤ max_level`, `chance` trong 0..1, vật phẩm có thật (hoặc là tiền 40–42), `quality` 0–3, `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền), tối đa 20 lần bốc mỗi bậc, `expire_secs` 1–86.400 và không nhỏ hơn `protect_secs`, `max_per_map` 1–1.000, `spacing` tối đa 1.000.

## Thứ tự gói

Thắng: BattleEnd (liệt kê món rơi), GroundAdd, rồi Notice, CharacterInfo, Quests, Durability, Mobs; người cùng bản đồ nhận GroundAdd. Nhặt được: GroundRemove, Notice, CharacterInfo hoặc BagSlots và Durability, DailyQuest; người cùng bản đồ nhận GroundRemove. Mỗi gói GroundList/GroundAdd có số bản ghi tối đa để gói vẫn dưới 64 KB với tên dài nhất 100 ký tự. Test tua đồng hồ của kho bằng `Ground::advance` thay vì chờ 16 s, 600 s.
