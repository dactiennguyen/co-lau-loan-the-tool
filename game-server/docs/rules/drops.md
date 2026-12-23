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
| Xu | Vào ví, `s2c/46`, "Bạn vừa nhận được 474 …" [Đo P3, G2; game gốc rơi một loại tiền khoá riêng, bản này đã bỏ và rơi Xu] | vào ví (CharacterInfo), Notice "Bạn vừa nhận được 1.639 Xu" (số viết như game, `wallet::amount_text`); tính cho nhiệm vụ ngày Nhặt xu (`GameEvent::XuPicked`) |
| Món | Vào ô trống, "Bạn vừa nhận được Áo Âu Lạc" [Đo K3, G2] | vào túi **đã khoá giao dịch**, trừ phần không khóa của dòng rơi ([Không khóa](#không-khóa)); giữ hệ và phẩm chất của món rơi (BagSlots); nhiều cái thì "Bạn vừa nhận được 2 Gỗ Bậc 1" [project đặt: chưa thấy câu của game cho món nhiều cái] |
| Túi đầy | "Rương đồ không đủ ô trống" [Đo: 373 lần trong log app] | cùng câu, món nằm lại trên đất (giữ mã, lúc rơi); Xu vẫn nhặt được |
| Lưu | Server gốc giữ, tắt server thì [Chưa rõ] | chỉ trong bộ nhớ (một `Mutex`, không giữ qua `.await`); tắt server là mất. Mỗi khu của bản đồ ([Khu](zones.md)) có danh sách riêng, tối đa `max_per_map` (200) món, quá thì món cũ nhất bị bỏ (GroundRemove lý do 2) [project đặt; P3: M10 khu 0 có 20 món] |

Món đã lấy ra khỏi đất mà không nhận được (túi đầy, lỗi database) thì trả về chỗ cũ, giữ mã và lúc rơi; đã hết hạn thì không trả và người nhặt được báo món đã mất.

## Bảng đồ rơi

`[[drop_band]]`, theo cấp quái, sinh bằng `tools/items-from-data.py --drops` (đừng sửa tay). Từ 09/12 world.toml dùng **kiểu rương** ([Rương rơi](#rương-rơi)): mỗi bậc có Rương đồ và Rương tiền, một trận thắng rơi tối đa 2 món theo bảng cấp. Kiểu cũ (`rolls`, mỗi dòng bốc độc lập: với xác suất `chance` rơi một món bốc đều trong `items`, mã lặp lại để ra đúng tỉ lệ đo, số lượng bốc đều trong `min..=max`) vẫn đọc được và vẫn dùng được trong bản sửa của admin. Trang bị rơi ra có hệ bốc đều (Hỏa, Lôi, Thủy) và phẩm chất `quality` (mặc định 1 Hiếm); món khác không hệ, phẩm chất 0. `drops` riêng của `[[mob]]` vẫn rơi thêm; quái Luyện Ngục nhân tỉ lệ bảng cấp theo `band_drop_percent` (0 = không bốc, [luyen-nguc.md](luyen-nguc.md#đồ-rơi)) và chỉ bốc bảng riêng `luyen_nguc.drop_bands`, không bao giờ bốc `[[drop_band]]` ([luyen-nguc.md](luyen-nguc.md#bảng-rơi-riêng)); quái `drop_one = true` thì chỉ rớt đúng một món của `drops` (bốc theo trọng số `chance`), hay không gì nếu có `drop_none` ([Không rơi gì](#không-rơi-gì)), không bốc bậc ([boss.md](boss.md#boss-lang-thang)). `drops` được có tiền (Xu 40, Kim 42) dù không có trong bảng vật phẩm. Mã 41 (loại tiền khoá của game gốc, đã bỏ) không còn là tiền và không khai làm vật phẩm được: dòng dùng 41 báo "vật phẩm 41 không có".

Bảng dưới là **số đo** của game gốc (các món bốc độc lập). Game gốc rơi đống tiền bằng một loại tiền khoá riêng; bản này đã bỏ loại tiền đó nên mọi đống tiền nay là Xu, và các số đo dưới đây ghi là Xu. world.toml đổi các số đo này sang rương như mục [Rương rơi](#rương-rơi) ghi.

Hai nguồn đo:

- **G1** (93 trận thắng cấp 7–20, đếm tay): 63% trận thắng có đồ, trung bình 0,76 món; Xu 44%, Đá 20%, trang bị 10%, Trứng Gà 2%. Dùng cho bậc 1–10 và 11–20 (test `the_builtin_table_drops_like_the_measured_battles`).
- **Log app** (`cllt.db` của app desktop, 01–27/11, khoảng 120.000 trận thắng quái thường của 19+ nick; F3 `captures/f3-2026-11-23` là phần đầu của log này). Bỏ các trận thấp hơn mình quá 20 cấp (3.925 trận, chỉ 2 trận có đồ: luật không rơi đúng) và cộng các lần nhặt bot ghi nhầm là "Không nhặt được … đã hỏng" (15.666 lần, món thật đã vào túi). Tỉ lệ là phần trận thắng có món đó; các lần bốc độc lập (ở 101–150: tính 86,3% có đồ, đo 86,6%). [Đo]

| Cấp quái | Xu (đống thường) | Đá | Trang bị | Trứng Gà / Linh Điểu | Nguyên liệu ×2–6 | Bình Huyết Linh (Rỗng) |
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

- **Từ cấp 21 tỉ lệ gần như không đổi theo cấp**: Xu 38,7–40,5%, Đá 19–21%, nguyên liệu 69–71%. Ở cấp 1–20 log app cho Xu 40–42%, Đá 19–20%, trang bị 6–9% (10,4% khi cộng đồ bot bỏ qua vì sai giới tính, hệ): server giữ số G1.
- **Trang bị đúng bậc**: quái 1–20 chỉ rơi đồ cấp 1, 21–50 đồ cấp 21, 51–100 đồ cấp 51; quái từ 101 không rơi trang bị (3 món trong 37.094 trận). Bộ mã thấy được trùng đúng bảng rơi: 30/30 món cấp 1, 30/30 cấp 21, 57/57 cấp 51 (trừ Băng Kiếm, nhẫn Luyện Ngục). Tỉ lệ trang bị là cận dưới (bot bỏ đồ sai giới tính, hệ khi bật lọc).
- **Đá tối đa cấp 5**; từ 61 chỉ Đá cấp 5.
- **Nguyên liệu** (Da, Quặng, Gỗ, Linh Thạch đều nhau, số lượng 2–6 đều nhau) từ quái cấp 21: Bậc 1 tới 50, Bậc 2 tới 100, Bậc 3 từ 101.
- **Trứng Linh Điểu và Bình Huyết Linh (Rỗng)** từ quái cấp 31; Linh Điểu khoảng 9% số trứng.
- **Đống Xu**: đống thường bắt đầu ở 121, 204, 292, 379, 467, 554, 642, 729, 817, 904, 992, 1.079 (mỗi 10 cấp min thêm 87–88, max thêm 107; max/min ≈ 1,22).
- **Đống gấp đôi là của cả server, theo thời gian**: trước 22/11 09:02 không có đống nào gấp đôi (0/14.000+); từ lần server khởi động lại 22/11 09:02–09:22, 100% đống ở mọi nick, mọi bậc nằm trong khoảng [2·min, 2·max] (27.972/27.972 đống của 21 nick; chẵn, lẻ ngang nhau, nên server bốc trong khoảng đã nhân đôi). Có lẽ là sự kiện nhân đôi tiền rơi [Suy luận]. Server: `xu_percent` của `[ground]` nhân mỗi đống (mặc định 100, đặt 200 để chạy sự kiện như game; số bốc rồi mới nhân, nên chỉ ra số chẵn khi 200, khác game ở chỗ đó).
- **VIP**: nick có VIP nhận thêm ⌊3%⌋ mỗi lần nhặt tiền, "Bạn vừa nhận được 1.805 … (VIP +52)" (284/284 dòng của 2 nick). Server chưa có VIP.
- Bảng trước 30/11: đoán từ cấp 46 (Xu cấp 80–99 đoán 1.300–1.620, Đá tới cấp 8, nguyên liệu 30% từ 31, trang bị cấp 1 mọi bậc), rồi bảng theo F3 (thấp hơn thật vì thiếu các lần nhặt bị ghi nhầm và lẫn trận chênh > 20 cấp): đều đã thay.
- Món rơi: Da, Quặng, Gỗ, Linh Thạch Bậc 1–3 (mã 592–594, 598–600, 604–606, 610–612), Trứng Gà (10003), Trứng Linh Điểu (10004; mã game 3, 4 trùng mã bộ mẫu nên 10000 + mã), Bình Huyết Linh (Rỗng) (16). Trứng đập được ([open.md](open.md)); Bình Huyết Linh chưa dùng được (Bạch Hổ thật), nguyên liệu chưa có Chế tạo: xem [item-catalog.md](item-catalog.md).

## Rương rơi

Kiểu rương (09/12, [project đặt]: chủ game thấy bảng cũ khó hiểu và một trận rơi tới 5 đống). Một bậc `[[drop_band]]` có `chests` thay cho `rolls`:

- Mỗi trận thắng, mỗi rương bốc `chance` **một lần** (phần còn lại là Tạch). Ra thì bốc **đúng một nhóm** trong `groups` theo `weight` (phần của nhóm so với tổng `weight` các nhóm, không cần cộng thành 100), rồi một món đều trong nhóm, số lượng đều trong `min..=max`, như một dòng `rolls`. Món của nhóm: `items` (mã lặp lại là nhiều phần hơn), `gear_level` ([Trang bị theo cấp](#trang-bị-theo-cấp)) hay `item_group` ([Nhóm vật phẩm](#nhóm-vật-phẩm)), dùng một trong ba; hoặc `entries`.
- `entries` (09/12): danh sách món của nhóm, mỗi món `{ item, weight, min, max, unlocked }`: bốc một món theo `weight` của nó (so với tổng phần các món), số lượng đều trong `min..=max` và phần không khóa của **món đó**; nhóm có `entries` thì không dùng `items`, `gear_level`, `item_group`, và `unlocked` của nhóm phải là 0 (`min`, `max` của nhóm bỏ qua). Tối đa 100 món mỗi nhóm. Tiền (Xu, mã 40) không có khóa hay không khóa. Một món chỉ ghi một lần trong `entries`, nên hai khoảng số Xu khác nhau là hai nhóm. Trang quản trị lưu nhóm danh sách món sang `entries` khi sửa thanh kéo, số lượng hay % không khóa của một món; nhóm cũ (`items` lặp mã) đọc như `entries` mỗi mã một phần.
- Các rương bốc độc lập, nên **một trận rơi tối đa bằng số rương** (world.toml: 2). Thứ tự số ngẫu nhiên mỗi rương: một số có ra không, ra thì một số chọn nhóm, một số chọn món, số lượng, rồi hệ, phẩm chất, không khóa như dòng.
- `name` của rương và nhóm chỉ để hiện ở trang quản trị.
- <a id="phẩm-chất-riêng-của-nhóm"></a>**Phẩm chất riêng của nhóm** (18/12, [project đặt]: chủ game muốn đặt % Sử Thi, Hiếm và % khóa ngay trong từng nhóm): `qualities = [Thường, Hiếm, Quý, Sử Thi]` là phần (trọng số, tổng > 0) phẩm chất của trang bị nhóm ra. Có thì **thay** bảng phẩm chất theo cấp quái (`[[gear.drop_quality]]`, khoá admin `drop_quality`) và `quality` của nhóm; không có (mặc định) thì như trước: bảng theo cấp nếu có, không thì `quality`. Món không phải trang bị vẫn phẩm chất 0. Vẫn một số ngẫu nhiên ở đúng chỗ của phẩm chất, nên nhóm không đặt `qualities` bốc y như trước. Chỉ có ở nhóm trong rương (cả `luyen_nguc.drop_bands`); dòng `rolls` và đồ rơi riêng của quái chưa có. `gear::drop_quality`, `ground::quality_odds` (xem trước, "Trang bị theo phẩm chất").
- % tỉ lệ rơi của sự kiện (`dropPercent`) và `band_drop_percent` của Luyện Ngục nhân **tỉ lệ ra của rương** (chặn 100%), phần các nhóm giữ nguyên; rương chỉ có Xu không nhân % sự kiện (như dòng chỉ có Xu, vì Xu đã có `xu_percent` riêng). Rương có cả nhóm chỉ Xu và nhóm khác: % sự kiện chỉ nhân phần trận ra các nhóm khác, nhóm Xu giữ xác suất mỗi trận, nên phần các nhóm đổi theo (ví dụ Xu 80 / Đá 20, ra 50%, sự kiện 200%: rương 60%, Xu vẫn 40% số trận, Đá 20%); chạm 100% thì các nhóm khác nhường. Sự kiện không làm rương ra thêm món: mỗi rương vẫn tối đa một món, nên x2 chỉ đưa rương lên tối đa 100% (chủ game chọn giữ như vậy). `xu_percent` vẫn nhân số Xu mỗi đống.
- Rương tiền của world.toml: mỗi bậc hai nhóm **"Xu đống lớn"** và **"Xu đống nhỏ"**, mỗi nhóm nửa phần của rương (đống lớn gấp đôi đống nhỏ, ví dụ cấp 1–20: 200–400 và 100–200). Trước khi bỏ loại tiền khoá đó là một nhóm hai dòng (tiền khoá và Xu); tách hai nhóm để giữ nguyên xác suất và số lượng.
- Quyền lợi giữ châu "Đá rơi ít nhất 25%" ([clan.md](clan.md#12-châu)): nếu tỉ lệ ra × phần các nhóm toàn đá của một rương thấp hơn mức đó, phần đá tăng tới đúng mức (tính trước % sự kiện và % Luyện Ngục, như dòng: `max(tỉ lệ, 25%)` rồi mới nhân), các nhóm khác giữ xác suất mỗi trận (tỉ lệ ra của rương tăng theo; chạm 100% thì các nhóm khác giảm đều). `ground::chest_odds`.
- Kỳ vọng (`ground::expect`, Xem trước, Thống kê rơi): mỗi nhóm một dòng (nhóm `entries`: mỗi món một dòng, tỉ lệ = tỉ lệ rương × phần nhóm × phần món) với tỉ lệ = tỉ lệ rương × phần nhóm và `chest` = số thứ tự rương; các dòng cùng rương loại trừ nhau khi tính "có ít nhất một món" và "không rơi gì".
- Kiểm: `rolls` và `chests` không dùng cùng lúc; tối đa 5 rương, mỗi rương 1–20 nhóm; `chance` trong 0..1; `weight` ≥ 0 và tổng > 0; món, số lượng, phẩm chất, `unlocked` như dòng; `item_group` phải có trong `[[item_group]]`; `qualities` tổng phần > 0; `entries`: phần mỗi món ≥ 0 và tổng > 0, món phải có, số lượng như dòng, `unlocked` như dòng theo từng món.
- JSON, TOML: bậc kiểu dòng không ghi `chests`, nên bản sửa đã lưu, dấu mặc định và Xuất TOML của bảng cũ không đổi; bậc kiểu rương vẫn ghi `rolls = []`, đọc được cả khi thiếu `rolls`.

**Đổi từ bảng đo sang rương** (world.toml qua `tools/items-from-data.py --drops`, admin qua nút "Chuyển sang rương", cùng luật `toChests` trong `admin/src/lib/dropChests.ts`): các dòng có món không phải tiền vào Rương đồ, dòng chỉ ra tiền vào Rương tiền. `chance` của rương = 1 − tích (1 − tỉ lệ) các dòng gộp vào, `weight` của mỗi nhóm = tỉ lệ cũ (%). Vì vậy phần trận rương không ra gì giữ y như cũ, nhóm hay ra hơn vẫn ra nhiều hơn, nhưng trận trước ra nhiều dòng cùng lúc nay chỉ còn một món mỗi rương: tổng món mỗi trận giảm. Dòng đúng một nhóm vật phẩm (Nguyên liệu Bậc N) thành `item_group`.

| Bậc (world.toml) | Rương đồ | Rương tiền (Xu) | Món mỗi trận: đo → rương |
|---|---|---|---|
| 1–10, 11–20 | 29,4%: Đá 62,5%, Trang bị cấp 1 31,2%, Trứng Gà 6,2% | 44% | 0,76 → 0,73 |
| 21–30 | 77,2%: Nguyên liệu Bậc 1 71,2%, Đá 21,7%, Trang bị cấp 21 4%, Trứng Gà 3,1% | 40% | 1,37 → 1,17 |
| 51–60 | 76,3%: Nguyên liệu Bậc 2 73,6%, Đá 20,3%, Trứng Gà 3,1%, Trang bị cấp 51 1,8%, … | 39% | 1,33 → 1,15 |

Bảng của production (bản sửa trong database) không tự đổi: bấm "Chuyển mọi nhóm sang rương" ở tab Bảng rơi theo cấp, xem lại rồi Lưu. Test: `crates/core/src/ground/tests_chest.rs` (mỗi rương tối đa một món và tần suất đúng tỉ lệ, kỳ vọng loại trừ trong rương, % sự kiện và % Luyện Ngục, quyền lợi đá, nhóm vật phẩm, kiểm lỗi, JSON/TOML, world.toml tối đa 2 món); `admin/src/lib/dropChests.test.ts`.

**Hạ server về bản trước 09/12:** bản cũ có `deny_unknown_fields` trên bậc và catalog, nên world.toml mới (`[[item_group]]`, `chests`) không đọc được, và bản sửa `drop_bands` có rương bị báo lỗi. Hạ server phải hạ cả world.toml, và quay `drop_bands` về một phiên bản không có rương (Lịch sử) hay về mặc định.

### Nhóm vật phẩm

`[[item_group]]` (09/12): nhóm món đặt tên để nhóm trong rương trỏ tới bằng `item_group = "mã"`. Sửa danh sách là mọi rương trỏ tới đổi theo (như `gear_level` cho trang bị). Trang quản trị đọc danh sách qua `GET /items/groups` (ô "Nhóm vật phẩm…" của nhóm trong rương) và sửa lúc chạy qua khoá `item_groups` (tab Quái & đồ rơi › Đồ rơi › Nhóm vật phẩm, [admin.md](admin.md#nhóm-vật-phẩm)): thêm, sửa, bỏ nhóm; nhóm mà rương của bảng rơi chung (`drop_bands`) hay bảng riêng Luyện Ngục (`luyen_nguc.drop_bands`) đang trỏ tới thì không bỏ, không đổi mã được.

```toml
[[item_group]]
key = "nguyen_lieu_1"          # mã, không trùng
name = "Nguyên liệu Bậc 1"
items = [592, 598, 604, 610]   # mã lặp lại là món đó nhiều phần hơn
```

Có sẵn: `nguyen_lieu_1` … `nguyen_lieu_6` (Da, Quặng, Gỗ, Linh Thạch mỗi bậc), `trung_thu` (Trứng Gà, Linh Điểu, Thần Ưng, Phượng Hoàng, Thần Long), `thuoc` (Hoàn Linh Dược, Kim Đan Dược), `bua_bao_ve`, `chuyen_hoa`, `linh_chau`, `bao_ruong`, `tien` (Xu). Kiểm: mã 1–40 ký tự chữ thường không dấu, số, `_`, không trùng; tên không rỗng (tối đa 100 ký tự); 1–100 món (kể cả mã lặp lại), món có thật (hay là tiền); tối đa 200 nhóm. Rương trỏ tới nhóm không có thì `Catalog::problems` báo (`không có nhóm vật phẩm <mã>`).

## Không rơi gì

Quái `drop_one = true` (boss lang thang) mặc định luôn rớt đúng một món. `drop_none` của `[[mob]]` là trọng số của dòng "không rơi gì", cùng đơn vị với `chance` của `drops`: bốc một số trong `[0, tổng chance + drop_none)`, rơi vào phần của món nào thì ra món đó, rơi vào phần cuối thì trận không rơi gì. Ví dụ ba món trọng số 1 và `drop_none = 1`: mỗi món 25%, không rơi gì 25%. [project đặt: chủ game cần để boss có lúc không rơi]

- Một trường riêng của quái, không phải một dòng `drops` với mã món đặc biệt: mã món luôn là món thật, mọi chỗ đọc `drops` (kiểm dữ liệu, admin, lịch sử) không phải bỏ qua mã nào.
- Mặc định 0: tổng và món bốc ra y như trước, không bốc thêm số ngẫu nhiên (test `a_zero_unlocked_share_or_none_weight_takes_no_extra_random_number`). Số lẻ làm tròn làm số bốc vượt món cuối thì chỉ khi `drop_none` = 0 mới lấy món cuối.
- Kiểm: `drop_none` trong 0..1, khác 0 chỉ khi `drop_one = true`.
- Admin sửa ở tab Đồ rơi riêng (dòng "Không rơi gì" cuối bảng chọn, tính % cùng các món, ghim được), lưu trong `mob_drops` dạng `{"drops": [...], "none": 0.2}` ([admin.md](admin.md#cấu-hình)).

## Không khóa

Mỗi dòng rơi (`drops` của `[[mob]]`, `rolls` và nhóm trong rương `chests[].groups` của `[[drop_band]]`) có `unlocked` 0..1, mặc định 0: khi dòng đó ra một món, bốc thêm một số, dưới `unlocked` thì món nằm trên đất với cờ không khóa và nhặt lên vào túi **không khóa giao dịch** (bán được ở Chợ trời, `items::Grant::new` thay cho `Grant::locked`). [project đặt]

- `unlocked` = 0 thì không bốc thêm số nào: mọi chuỗi ngẫu nhiên cũ giữ nguyên. 1 là luôn không khóa.
- Tiền (40 Xu, 42 Kim) không có khóa hay không khóa: chính loại tiền đã là cờ khóa. Món ra là tiền thì không bốc, không đổi gì. Kiểm dữ liệu từ chối `unlocked` khác 0 ở dòng chỉ ra được tiền (dòng `drops` là tiền, dòng `rolls` mà mọi món là tiền); dòng `rolls` trộn tiền và món thì chỉ món mới bốc.
- Cờ nằm ở `ground::Drop` và `GroundItem` (bộ nhớ của server), không có trong gói đồ trên đất (GroundList, GroundAdd) hay BattleEnd: client không cần đổi gì. Sau khi nhặt, BagSlots gửi cờ khoá của ô như mọi món khác. Món chung loại mà khác cờ khoá thì không chung ô (items.md).
- Admin: cột "% không khóa" ở Đồ rơi riêng, Bảng rơi theo cấp và bảng rơi riêng của Luyện Ngục (tab Luyện Ngục), mỗi dòng riêng, không tính vào % của bảng chọn; mỗi nhóm trong rương có vòng tròn Khóa / Không khóa cho cả nhóm (nhóm danh sách: đặt cùng tỉ lệ cho mọi món, vẫn sửa riêng từng món được) và, nếu nhóm ra trang bị, "Phẩm chất trang bị ra": một phẩm chất hay vòng tròn % 4 phẩm chất (`qualities`, [trên](#phẩm-chất-riêng-của-nhóm)); xem trước có "Món không khóa" (số món không khóa trung bình mỗi trận).

## Cấu hình

```toml
[ground]                  # không khai thì đúng các số này
protect_secs = 16         # chỉ người làm rơi nhặt được trong 16 s
expire_secs = 600         # món mất sau 600 s
max_per_map = 200         # tối đa mỗi bản đồ, quá thì bỏ món cũ nhất
spacing = 32              # khoảng cách giữa các món của một trận

[[drop_band]]               # kiểu rương (Rương rơi)
min_level = 1
max_level = 10

[[drop_band.chests]]
name = "Rương đồ"
chance = 0.2944             # mỗi trận bốc một lần
groups = [
  { name = "Đá", weight = 20, items = [411, 411, 412] },    # Đá cấp 1 : cấp 2 = 2 : 1 (mã lặp lại)
  { name = "Trang bị cấp 1", weight = 10, items = [48, 99, 264, 306] },  # hay gear_level = 1
  { name = "Trứng Gà", weight = 2, items = [10003] },       # unlocked = 0.1: 10% số lần ra là món không khóa
  # { name = "Nguyên liệu", weight = 70, item_group = "nguyen_lieu_1", min = 2, max = 6 }
  # { name = "Đá", weight = 20, entries = [{ item = 411, weight = 70, min = 1, max = 3, unlocked = 0.1 }, { item = 412, weight = 30 }] }
]

[[drop_band.chests]]
name = "Rương tiền"
chance = 0.44
groups = [
  { name = "Xu", weight = 44, items = [40], min = 121, max = 148 },   # 40: Xu, vào ví lúc nhặt
]

# Kiểu dòng cũ (vẫn đọc được): mỗi dòng bốc độc lập
# [[drop_band]]
# min_level = 1
# max_level = 10
# rolls = [
#   { chance = 0.44, items = [40], min = 121, max = 148 },
#   { chance = 0.10, gear_level = 1 },   # mọi trang bị thường cấp 1, tự cập nhật (Trang bị theo cấp)
# ]
```

Lúc khởi động server kiểm: các bậc không chồng nhau, `1 ≤ min_level ≤ max_level`, `chance` trong 0..1, vật phẩm có thật (hoặc là tiền 40, 42), `quality` 0–3, `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền), `unlocked` trong 0..1 và 0 ở dòng chỉ ra tiền, `drop_none` trong 0..1 và chỉ với `drop_one`, tối đa 20 lần bốc mỗi bậc, `expire_secs` 1–86.400 và không nhỏ hơn `protect_secs`, `max_per_map` 1–1.000, `spacing` tối đa 1.000. Dòng có `gear_level`: không kèm `items` (câu `items và gear_level không dùng cùng lúc`), cấp đó phải có ít nhất một trang bị thường (`gear_level 7: không có trang bị thường nào cấp 7`), `1 ≤ min ≤ max ≤ 999`, `quality` và `unlocked` như dòng món.

Quản trị viên sửa được `[[drop_band]]`, `drops` của từng quái và phẩm chất đồ rơi lúc server đang chạy (màn Quái & đồ rơi, tab Đồ rơi riêng của quái, Bảng rơi theo cấp, Phẩm chất đồ rơi; `PUT /config/drop_bands`, `mob_drops`, `drop_quality`). world.toml là mặc định, bản sửa lưu trong database và có hiệu lực từ trận sau; cùng các phép kiểm trên. Sự kiện cả server nhân Xu rơi (`xuPercent`) và tỉ lệ rơi (`dropPercent`, chặn ở 100%, trừ dòng chỉ có Xu) thay cho `xu_percent` cố định: xem [admin.md](admin.md#cấu-hình) và [Sự kiện](admin.md#sự-kiện).

`[ground]` cũng sửa được lúc chạy (08/12, khoá `ground`, tab Trên đất; [admin.md](admin.md#đồ-rơi-trên-đất)): `protect_secs`, `expire_secs`, `max_per_map`, `spacing` có tác dụng ngay, không cần khởi động lại. Trước 08/12 kho đồ trên đất (`Ground`) đọc `[ground]` một lần lúc dựng và không bao giờ nhận bản sửa; nay `Ground` giữ luật trong một `RwLock`, mỗi lần rơi, nhặt, dọn đọc bản đang chạy (`Ground::rules`), admin lưu hay server khởi động lại với bản sửa thì gọi `Ground::set_rules`. Hạn và thời gian giữ tính từ lúc món rơi theo số mới, nên đồ đang nằm trên đất cũng theo số mới; hạ `max_per_map` thì khu đang nhiều hơn bỏ bớt món cũ nhất ở lần rơi kế tiếp. `xu_percent` chỉ là mức gốc của sự kiện (trang Sự kiện sửa mức đang chạy), nên bản sửa `ground` luôn giữ số của world.toml (`tuning/pinned.rs`).

### Trang bị theo cấp

`gear_level = L` (08/12) thay cho danh sách `items` của dòng trang bị: dòng bốc đều trong **mọi trang bị thường cấp L**, gồm món mới thêm vào bảng vật phẩm sau này, không phải sửa lại bảng rơi. Trang bị thường (`ground::gear_of_level`, cùng luật với `gearOfLevel` của trang quản trị): có `equip`, ô là Nón, Áo, Vũ khí, Nhẫn, Giày hay Dây chuyền (không cánh, thú), đúng cấp L, và bốc được chỉ số (`gear::rollable`: không phải món chỉ số cố định như nhẫn Luyện Ngục, loại và bậc có trong `[gear]`); xếp theo mã tăng dần.

- Danh sách mở rộng tính sẵn một lần (`Catalog::gear_pools`, theo cấp) lúc nạp catalog và sau mỗi lần áp dụng bản sửa (`Patch::apply` gọi `Catalog::refresh_gear_pools`), không tính lại mỗi lần bốc. Trận dùng `DropRoll::pool`: dòng `items` trả chính danh sách, dòng `gear_level` trả danh sách tính sẵn.
- Cùng thứ tự bốc với dòng `items` có đúng danh sách đó (một số cho tỉ lệ, một số chọn món, rồi số lượng, hệ, không khóa), nên đổi một dòng đủ món sang `gear_level` thì rơi y hệt (test `gear_level_rolls_exactly_like_the_full_list`, 200 lần bốc cùng hạt giống).
- Kỳ vọng (`ground::expect`, Xem trước, Mỗi 100 trận, [Thống kê rơi](admin.md#thống-kê-rơi)) tính trên danh sách đã mở rộng; dòng kỳ vọng có thêm `gear_level`.
- JSON, TOML: dòng cũ không ghi `gear_level` (`skip_serializing_if`), nên bản sửa đã lưu, dấu mặc định và Xuất TOML của dòng cũ không đổi. Dòng `gear_level` vẫn ghi `items = []`; đọc được cả khi thiếu `items`.
- Bảng đo được (sinh bằng `tools/items-from-data.py`) chưa dùng `gear_level` (giữ danh sách đo được; từ 09/12 là nhóm "Trang bị cấp L" trong Rương đồ). Bảng của chủ game trong world.toml (admin production) có dùng: Rương đồ cấp 1–20 bỏ nhóm 30 món đồ cấp 1, thay bằng nhóm `gear_level = 21` phần 20 (13/12), cấp 101–150 nhóm `gear_level = 101`. So với danh sách mở rộng (test `world_gear_rows_against_gear_level`, 10 nhóm trang bị): cấp 21 (bậc 21–30, 31–40, 41–50) khớp đúng; cấp 1 (bậc 1–10, 11–20) thiếu Kiếm gỗ (3), Áo vải (4), đồ mẫu mua ở cửa hàng; cấp 51 (bậc 51–60 tới 91–100) thiếu Băng Kiếm (292), món chế ở Pháp sư. Không dòng nào có món thừa. Đổi dòng cấp 1 hay 51 sang `gear_level` sẽ cho rơi thêm các món đó, nên trang quản trị chỉ đề nghị đổi dòng đủ món.
- `tools/items-catalog.py` (`drop_levels`) đọc `items` của dòng và nhóm trong rương (kể cả `item_group`) của world.toml để biết cấp rơi của món; chưa hiểu `gear_level`, cần sửa khi world.toml bắt đầu dùng.
- **Hạ server về bản trước 08/12:** bản cũ có `deny_unknown_fields` trên dòng rơi, nên bản sửa `drop_bands` có dòng `gear_level` bị báo lỗi và server chạy `[[drop_band]]` của world.toml (cả bảng). Trước khi hạ, quay `drop_bands` về một phiên bản không có `gear_level` (Lịch sử) hay về mặc định; xem [admin.md](admin.md#đồ-rơi-trên-đất).

## Thứ tự gói

Thắng: BattleEnd (liệt kê món rơi), GroundAdd, rồi Notice, CharacterInfo, Quests, Durability, Mobs; người cùng bản đồ nhận GroundAdd. Nhặt được: GroundRemove, Notice, CharacterInfo hoặc BagSlots và Durability, DailyQuest; người cùng bản đồ nhận GroundRemove. Nhặt món không còn ở khu đang đứng (người khác nhặt trước, hết hạn, client còn giữ danh sách cũ): Notice "Không thể thực hiện" và GroundRemove lý do 1 cho riêng người nhặt, để hòm client đang vẽ mất đi (09/12). Mỗi gói GroundList/GroundAdd có số bản ghi tối đa để gói vẫn dưới 64 KB với tên dài nhất 100 ký tự. Test tua đồng hồ của kho bằng `Ground::advance` thay vì chờ 16 s, 600 s.
