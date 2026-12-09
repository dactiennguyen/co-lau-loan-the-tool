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
| Món | Vào ô trống, "Bạn vừa nhận được Áo Âu Lạc" [Đo K3, G2] | vào túi **đã khoá giao dịch**, trừ phần không khóa của dòng rơi ([Không khóa](#không-khóa)); giữ hệ và phẩm chất của món rơi (BagSlots); nhiều cái thì "Bạn vừa nhận được 2 Gỗ Bậc 1" [project đặt: chưa thấy câu của game cho món nhiều cái] |
| Túi đầy | "Rương đồ không đủ ô trống" [Đo: 373 lần trong log app] | cùng câu, món nằm lại trên đất (giữ mã, lúc rơi); Xu khóa vẫn nhặt được |
| Lưu | Server gốc giữ, tắt server thì [Chưa rõ] | chỉ trong bộ nhớ (một `Mutex`, không giữ qua `.await`); tắt server là mất. Mỗi khu của bản đồ ([Khu](zones.md)) có danh sách riêng, tối đa `max_per_map` (200) món, quá thì món cũ nhất bị bỏ (GroundRemove lý do 2) [project đặt; P3: M10 khu 0 có 20 món] |

Món đã lấy ra khỏi đất mà không nhận được (túi đầy, lỗi database) thì trả về chỗ cũ, giữ mã và lúc rơi; đã hết hạn thì không trả và người nhặt được báo món đã mất.

## Bảng đồ rơi

`[[drop_band]]`, theo cấp quái, sinh bằng `tools/items-from-data.py` (đừng sửa tay). Mỗi lần bốc độc lập: với xác suất `chance` rơi một món bốc đều trong `items` (mã lặp lại để ra đúng tỉ lệ đo), số lượng bốc đều trong `min..=max`. Trang bị rơi ra có hệ bốc đều (Hỏa, Lôi, Thủy) và phẩm chất `quality` (mặc định 1 Hiếm); món khác không hệ, phẩm chất 0. `drops` riêng của `[[mob]]` vẫn rơi thêm; quái Luyện Ngục nhân tỉ lệ bảng cấp theo `band_drop_percent` (0 = không bốc, [luyen-nguc.md](luyen-nguc.md#đồ-rơi)) và bốc bảng riêng `luyen_nguc.drop_bands` thay cho `[[drop_band]]` khi bảng đó có bậc ([luyen-nguc.md](luyen-nguc.md#bảng-rơi-riêng)); quái `drop_one = true` thì chỉ rớt đúng một món của `drops` (bốc theo trọng số `chance`), hay không gì nếu có `drop_none` ([Không rơi gì](#không-rơi-gì)), không bốc bậc ([boss.md](boss.md#boss-lang-thang)). `drops` được có tiền (Xu 40, Xu khóa 41, Ken 42) dù không có trong bảng vật phẩm.

Hai nguồn đo:

- **G1** (93 trận thắng cấp 7–20, đếm tay): 63% trận thắng có đồ, trung bình 0,76 món; Xu khóa 44%, Đá 20%, trang bị 10%, Trứng Gà 2%. Dùng cho bậc 1–10 và 11–20 (test `the_builtin_table_drops_like_the_measured_battles`).
- **Log app** (`cllt.db` của app desktop, 01–27/11, khoảng 120.000 trận thắng quái thường của 19+ nick; F3 `captures/f3-2026-11-23` là phần đầu của log này). Bỏ các trận thấp hơn mình quá 20 cấp (3.925 trận, chỉ 2 trận có đồ: luật không rơi đúng) và cộng các lần nhặt bot ghi nhầm là "Không nhặt được … đã hỏng" (15.666 lần, món thật đã vào túi). Tỉ lệ là phần trận thắng có món đó; các lần bốc độc lập (ở 101–150: tính 86,3% có đồ, đo 86,6%). [Đo]

| Cấp quái | Xu khóa (đống thường) | Đá | Trang bị | Trứng Gà / Linh Điểu | Nguyên liệu ×2–6 | Bình Huyết Linh (Rỗng) |
|---|---|---|---|---|---|---|
| 1–10 | 44%, 121–148 | 20%, cấp 1 : cấp 2 = 2 : 1 | 10%, cấp 1 | 2% / – | – | – |
| 11–20 | 44%, 204–250 | 20%, cấp 2 : 3 = 3 : 1 | 10%, cấp 1 | 2% / – | – | – |
| 21–30 | 40%, 292–357 | 21%, cấp 3 : 4 = 5 : 2 | 3,9%, cấp 21 | 3,0% / – | 69%, Bậc 1 | – |
| 31–40 | 40%, 379–464 | 21%, cấp 4 : 3 = 2 : 1 | 4,6%, cấp 21 | 3,3% / 0,3% | 70%, Bậc 1 | 1,6% |
| 41–50 | 40%, 467–571 | 20%, cấp 4 : 5 = 1 : 1 | 3,8%, cấp 21 | 3,1% / 0,3% | 71%, Bậc 1 | 1,4% |
| 51–60 | 39%, 554–678 | 19%, cấp 5 : 4 = 4 : 1 | 1,7%, cấp 51 | 2,9% / 0,2% | 69%, Bậc 2 | 1,0% |
| 61–70 | 40%, 642–785 | 20%, cấp 5 | 1,6%, cấp 51 | 2,8% / 0,3% | 70%, Bậc 2 | 1,2% |
| 71–80 | 40%, 729–891 | 20%, cấp 5 | 1,8%, cấp 51 | 2,7% / 0,3% | 71%, Bậc 2 | 1,4% |
| 81–90 | 40%, 817–998 | 19%, cấp 5 | 1,0%, cấp 51 | 3,1% / 0,3% | 70%, Bậc 2 | 1,7% |
| 91–100 | 40%, 904–1.105 | 20%, cấp 5 | 1,1%, cấp 51 | 2,9% / 0,3% | 70%, Bậc 2 | 1,4% |
| 101–110 | 40%, 992–1.212 | 20%, cấp 5 | không có | 2,9% / 0,3% | 70%, Bậc 3 | 1,5% |
| 111–120 | 40%, 1.079–1.319 | 20%, cấp 5 | không có | như trên | 70%, Bậc 3 | 1,5% |
| 121–150 | 40%, 1.166–1.426 [Đoán: theo bước] | 20%, cấp 5 | không có | như trên | 70%, Bậc 3 | 1,5% |

- **Từ cấp 21 tỉ lệ gần như không đổi theo cấp**: Xu khóa 38,7–40,5%, Đá 19–21%, nguyên liệu 69–71%. Ở cấp 1–20 log app cho Xu khóa 40–42%, Đá 19–20%, trang bị 6–9% (10,4% khi cộng đồ bot bỏ qua vì sai giới tính, hệ): server giữ số G1.
- **Trang bị đúng bậc**: quái 1–20 chỉ rơi đồ cấp 1, 21–50 đồ cấp 21, 51–100 đồ cấp 51; quái từ 101 không rơi trang bị (3 món trong 37.094 trận). Bộ mã thấy được trùng đúng bảng rơi: 30/30 món cấp 1, 30/30 cấp 21, 57/57 cấp 51 (trừ Băng Kiếm, nhẫn Luyện Ngục). Tỉ lệ trang bị là cận dưới (bot bỏ đồ sai giới tính, hệ khi bật lọc).
- **Đá tối đa cấp 5**; từ 61 chỉ Đá cấp 5.
- **Nguyên liệu** (Da, Quặng, Gỗ, Linh Thạch đều nhau, số lượng 2–6 đều nhau) từ quái cấp 21: Bậc 1 tới 50, Bậc 2 tới 100, Bậc 3 từ 101.
- **Trứng Linh Điểu và Bình Huyết Linh (Rỗng)** từ quái cấp 31; Linh Điểu khoảng 9% số trứng.
- **Đống Xu khóa**: đống thường bắt đầu ở 121, 204, 292, 379, 467, 554, 642, 729, 817, 904, 992, 1.079 (mỗi 10 cấp min thêm 87–88, max thêm 107; max/min ≈ 1,22).
- **Đống gấp đôi là của cả server, theo thời gian**: trước 22/11 09:02 không có đống nào gấp đôi (0/14.000+); từ lần server khởi động lại 22/11 09:02–09:22, 100% đống ở mọi nick, mọi bậc nằm trong khoảng [2·min, 2·max] (27.972/27.972 đống của 21 nick; chẵn, lẻ ngang nhau, nên server bốc trong khoảng đã nhân đôi). Có lẽ là sự kiện nhân đôi Xu khóa [Suy luận]. Server: `xu_khoa_percent` của `[ground]` nhân mỗi đống (mặc định 100, đặt 200 để chạy sự kiện như game; số bốc rồi mới nhân, nên chỉ ra số chẵn khi 200, khác game ở chỗ đó).
- **VIP**: nick có VIP nhận thêm ⌊3%⌋ mỗi lần nhặt Xu khóa, "Bạn vừa nhận được 1.805 Xu khóa (VIP +52)" (284/284 dòng của 2 nick). Server chưa có VIP.
- Bảng trước 30/11: đoán từ cấp 46 (Xu khóa cấp 80–99 đoán 1.300–1.620, Đá tới cấp 8, nguyên liệu 30% từ 31, trang bị cấp 1 mọi bậc), rồi bảng theo F3 (thấp hơn thật vì thiếu các lần nhặt bị ghi nhầm và lẫn trận chênh > 20 cấp): đều đã thay.
- Món rơi: Da, Quặng, Gỗ, Linh Thạch Bậc 1–3 (mã 592–594, 598–600, 604–606, 610–612), Trứng Gà (10003), Trứng Linh Điểu (10004; mã game 3, 4 trùng mã bộ mẫu nên 10000 + mã), Bình Huyết Linh (Rỗng) (16). Trứng đập được ([open.md](open.md)); Bình Huyết Linh chưa dùng được (Bạch Hổ thật), nguyên liệu chưa có Chế tạo: xem [item-catalog.md](item-catalog.md).

## Không rơi gì

Quái `drop_one = true` (boss lang thang) mặc định luôn rớt đúng một món. `drop_none` của `[[mob]]` là trọng số của dòng "không rơi gì", cùng đơn vị với `chance` của `drops`: bốc một số trong `[0, tổng chance + drop_none)`, rơi vào phần của món nào thì ra món đó, rơi vào phần cuối thì trận không rơi gì. Ví dụ ba món trọng số 1 và `drop_none = 1`: mỗi món 25%, không rơi gì 25%. [project đặt: chủ game cần để boss có lúc không rơi]

- Một trường riêng của quái, không phải một dòng `drops` với mã món đặc biệt: mã món luôn là món thật, mọi chỗ đọc `drops` (kiểm dữ liệu, admin, lịch sử) không phải bỏ qua mã nào.
- Mặc định 0: tổng và món bốc ra y như trước, không bốc thêm số ngẫu nhiên (test `a_zero_unlocked_share_or_none_weight_takes_no_extra_random_number`). Số lẻ làm tròn làm số bốc vượt món cuối thì chỉ khi `drop_none` = 0 mới lấy món cuối.
- Kiểm: `drop_none` trong 0..1, khác 0 chỉ khi `drop_one = true`.
- Admin sửa ở tab Đồ rơi riêng (dòng "Không rơi gì" cuối bảng chọn, tính % cùng các món, ghim được), lưu trong `mob_drops` dạng `{"drops": [...], "none": 0.2}` ([admin.md](admin.md#cấu-hình)).

## Không khóa

Mỗi dòng rơi (`drops` của `[[mob]]`, `rolls` của `[[drop_band]]`) có `unlocked` 0..1, mặc định 0: khi dòng đó ra một món, bốc thêm một số, dưới `unlocked` thì món nằm trên đất với cờ không khóa và nhặt lên vào túi **không khóa giao dịch** (bán được ở Chợ trời, `items::Grant::new` thay cho `Grant::locked`). [project đặt]

- `unlocked` = 0 thì không bốc thêm số nào: mọi chuỗi ngẫu nhiên cũ giữ nguyên. 1 là luôn không khóa.
- Tiền (40 Xu, 41 Xu khóa, 42 Ken) không có khóa hay không khóa: chính loại tiền đã là cờ khóa. Món ra là tiền thì không bốc, không đổi gì. Kiểm dữ liệu từ chối `unlocked` khác 0 ở dòng chỉ ra được tiền (dòng `drops` là tiền, dòng `rolls` mà mọi món là tiền); dòng `rolls` trộn tiền và món thì chỉ món mới bốc.
- Cờ nằm ở `ground::Drop` và `GroundItem` (bộ nhớ của server), không có trong gói đồ trên đất (GroundList, GroundAdd) hay BattleEnd: client không cần đổi gì. Sau khi nhặt, BagSlots gửi cờ khoá của ô như mọi món khác. Món chung loại mà khác cờ khoá thì không chung ô (items.md).
- Admin: cột "% không khóa" ở Đồ rơi riêng, Bảng rơi theo cấp và bảng rơi riêng của Luyện Ngục (tab Luyện Ngục), mỗi dòng riêng, không tính vào % của bảng chọn; xem trước có "Món không khóa" (số món không khóa trung bình mỗi trận).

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
  { chance = 0.20, items = [411, 411, 412] },              # Đá cấp 1 : cấp 2 = 2 : 1 (mã lặp lại)
  { chance = 0.10, items = [48, 99, 264, 306] },           # trang bị: hệ ngẫu nhiên, quality mặc định 1 (Hiếm)
  # unlocked = 0.1 thì 10% số lần dòng ra là món không khóa (mặc định 0, luôn khóa)
  { chance = 0.02, items = [10003] },                      # Trứng Gà
  # { chance = 0.10, gear_level = 1 } thì bốc trong mọi trang bị thường cấp 1, tự cập nhật (xem Trang bị theo cấp)
]
```

Lúc khởi động server kiểm: các bậc không chồng nhau, `1 ≤ min_level ≤ max_level`, `chance` trong 0..1, vật phẩm có thật (hoặc là tiền 40–42), `quality` 0–3, `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền), `unlocked` trong 0..1 và 0 ở dòng chỉ ra tiền, `drop_none` trong 0..1 và chỉ với `drop_one`, tối đa 20 lần bốc mỗi bậc, `expire_secs` 1–86.400 và không nhỏ hơn `protect_secs`, `max_per_map` 1–1.000, `spacing` tối đa 1.000. Dòng có `gear_level`: không kèm `items` (câu `items và gear_level không dùng cùng lúc`), cấp đó phải có ít nhất một trang bị thường (`gear_level 7: không có trang bị thường nào cấp 7`), `1 ≤ min ≤ max ≤ 999`, `quality` và `unlocked` như dòng món.

Quản trị viên sửa được `[[drop_band]]`, `drops` của từng quái và phẩm chất đồ rơi lúc server đang chạy (màn Quái & đồ rơi, tab Đồ rơi riêng của quái, Bảng rơi theo cấp, Phẩm chất đồ rơi; `PUT /config/drop_bands`, `mob_drops`, `drop_quality`). world.toml là mặc định, bản sửa lưu trong database và có hiệu lực từ trận sau; cùng các phép kiểm trên. Sự kiện cả server nhân Xu khóa (`xuKhoaPercent`) và tỉ lệ rơi (`dropPercent`, chặn ở 100%, trừ dòng chỉ có Xu khóa) thay cho `xu_khoa_percent` cố định: xem [admin.md](admin.md#cấu-hình) và [Sự kiện](admin.md#sự-kiện).

`[ground]` cũng sửa được lúc chạy (08/12, khoá `ground`, tab Trên đất; [admin.md](admin.md#đồ-rơi-trên-đất)): `protect_secs`, `expire_secs`, `max_per_map`, `spacing` có tác dụng ngay, không cần khởi động lại. Trước 08/12 kho đồ trên đất (`Ground`) đọc `[ground]` một lần lúc dựng và không bao giờ nhận bản sửa; nay `Ground` giữ luật trong một `RwLock`, mỗi lần rơi, nhặt, dọn đọc bản đang chạy (`Ground::rules`), admin lưu hay server khởi động lại với bản sửa thì gọi `Ground::set_rules`. Hạn và thời gian giữ tính từ lúc món rơi theo số mới, nên đồ đang nằm trên đất cũng theo số mới; hạ `max_per_map` thì khu đang nhiều hơn bỏ bớt món cũ nhất ở lần rơi kế tiếp. `xu_khoa_percent` chỉ là mức gốc của sự kiện (trang Sự kiện sửa mức đang chạy), nên bản sửa `ground` luôn giữ số của world.toml (`tuning/pinned.rs`).

### Trang bị theo cấp

`gear_level = L` (08/12) thay cho danh sách `items` của dòng trang bị: dòng bốc đều trong **mọi trang bị thường cấp L**, gồm món mới thêm vào bảng vật phẩm sau này, không phải sửa lại bảng rơi. Trang bị thường (`ground::gear_of_level`, cùng luật với `gearOfLevel` của trang quản trị): có `equip`, ô là Nón, Áo, Vũ khí, Nhẫn, Giày hay Dây chuyền (không cánh, thú), đúng cấp L, và bốc được chỉ số (`gear::rollable`: không phải món chỉ số cố định như nhẫn Luyện Ngục, loại và bậc có trong `[gear]`); xếp theo mã tăng dần.

- Danh sách mở rộng tính sẵn một lần (`Catalog::gear_pools`, theo cấp) lúc nạp catalog và sau mỗi lần áp dụng bản sửa (`Patch::apply` gọi `Catalog::refresh_gear_pools`), không tính lại mỗi lần bốc. Trận dùng `DropRoll::pool`: dòng `items` trả chính danh sách, dòng `gear_level` trả danh sách tính sẵn.
- Cùng thứ tự bốc với dòng `items` có đúng danh sách đó (một số cho tỉ lệ, một số chọn món, rồi số lượng, hệ, không khóa), nên đổi một dòng đủ món sang `gear_level` thì rơi y hệt (test `gear_level_rolls_exactly_like_the_full_list`, 200 lần bốc cùng hạt giống).
- Kỳ vọng (`ground::expect`, Xem trước, Mỗi 100 trận, [Thống kê rơi](admin.md#thống-kê-rơi)) tính trên danh sách đã mở rộng; dòng kỳ vọng có thêm `gear_level`.
- JSON, TOML: dòng cũ không ghi `gear_level` (`skip_serializing_if`), nên bản sửa đã lưu, dấu mặc định và Xuất TOML của dòng cũ không đổi. Dòng `gear_level` vẫn ghi `items = []`; đọc được cả khi thiếu `items`.
- world.toml chưa dùng `gear_level` (sinh bằng `tools/items-from-data.py`, giữ danh sách đo được). So với danh sách mở rộng (test `world_gear_rows_against_gear_level`, 10 dòng trang bị): cấp 21 (bậc 21–30, 31–40, 41–50) khớp đúng; cấp 1 (bậc 1–10, 11–20) thiếu Kiếm gỗ (3), Áo vải (4), đồ mẫu mua ở cửa hàng; cấp 51 (bậc 51–60 tới 91–100) thiếu Băng Kiếm (292), món chế ở Pháp sư. Không dòng nào có món thừa. Đổi dòng cấp 1 hay 51 sang `gear_level` sẽ cho rơi thêm các món đó, nên trang quản trị chỉ đề nghị đổi dòng đủ món.
- `tools/items-catalog.py` (`drop_levels`) đọc `items` của world.toml để biết cấp rơi của món; chưa hiểu `gear_level`, cần sửa khi world.toml bắt đầu dùng.
- **Hạ server về bản trước 08/12:** bản cũ có `deny_unknown_fields` trên dòng rơi, nên bản sửa `drop_bands` có dòng `gear_level` bị báo lỗi và server chạy `[[drop_band]]` của world.toml (cả bảng). Trước khi hạ, quay `drop_bands` về một phiên bản không có `gear_level` (Lịch sử) hay về mặc định; xem [admin.md](admin.md#đồ-rơi-trên-đất).

## Thứ tự gói

Thắng: BattleEnd (liệt kê món rơi), GroundAdd, rồi Notice, CharacterInfo, Quests, Durability, Mobs; người cùng bản đồ nhận GroundAdd. Nhặt được: GroundRemove, Notice, CharacterInfo hoặc BagSlots và Durability, DailyQuest; người cùng bản đồ nhận GroundRemove. Nhặt món không còn ở khu đang đứng (người khác nhặt trước, hết hạn, client còn giữ danh sách cũ): Notice "Không thể thực hiện" và GroundRemove lý do 1 cho riêng người nhặt, để hòm client đang vẽ mất đi (09/12). Mỗi gói GroundList/GroundAdd có số bản ghi tối đa để gói vẫn dưới 64 KB với tên dài nhất 100 ký tự. Test tua đồng hồ của kho bằng `Ground::advance` thay vì chờ 16 s, 600 s.
