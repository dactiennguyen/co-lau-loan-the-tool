# Pháp sư

Thay mục "Pháp sư" của README cũ. Luật thuần ở `crates/core/src/smith/` (test với mọi số đo ở `smith/tests.rs`), gói ở `crates/server/src/handlers/smith.rs` và `crates/server/src/packets/smith.rs`.

Pháp sư (`[smith] npc = 161`, Làng Thanh Khê) làm bốn việc của game gốc ([16-upgrade](../../../docs/app/events/16-upgrade.md)): **Nâng cấp** [Thường] / [Cẩn thận], **Luyện đá**, **Tách đá**, **Chuyển hoá**, và trong Chế tạo hai việc 2 ô **Đổi hệ trang bị**, **Ghép Nhẫn Luyện Ngục**. Project thêm **Ghép bùa** (21/12, [Ghép bùa](#ghép-bùa)). Phần còn lại của Chế tạo (trang bị, cánh, Băng Kiếm) ở [craft.md](craft.md).

Nhãn: [Đo] đo trên game gốc (mã lần chụp J1, J2, J3, O1, LD1, LD2, ST1 ở 16-upgrade.md; O1 là một chiếc nhẫn bậc 21), [Cẩm nang], [Suy luận], [Đoán] chưa đo.

## Chung

- **Không giữ cửa sổ**: game gốc đặt từng món vào một cửa sổ (`c2s/97`) rồi bấm Bắt đầu (`c2s/91`); ở đây mỗi gói (110–113, 116–119, 124, 125) mang đủ món (ô túi, số viên). `việc` 0 **hỏi giá**: trả SmithQuote (tỉ lệ, phí, Kim, món sẽ ra, sẵn sàng chưa và vì sao), không đổi gì. `việc` 1 **bắt đầu** với cùng tham số: server tính lại từ đầu, không tin số client gửi; trả SmithResult rồi CharacterInfo, BagSlots…; không làm được thì chỉ Notice. Mã việc: 0 Nâng cấp, 1 Luyện đá, 2 Tách đá, 3 Chuyển hoá, 4 Đổi hệ trang bị, 5 Ghép Nhẫn Luyện Ngục, 6–8 Linh thú, 9 Ghép bùa, 10 Tẩy cánh / cải trang, 11–16 [Bảo thạch](#bảo-thạch).
- **Nhẫn Luyện Ngục** (mọi tầng của `ring_tiers`) không cường hoá: Nâng cấp và đích Chuyển hoá trả "Vật phẩm không phù hợp" (`smith::upgradable`, chủ game đặt 16/12). Nhẫn lỡ có +N từ trước vẫn Tách đá và làm nguồn Chuyển hoá được, để lấy lại phần đã nâng.
- Thú cưng không nhận ("Vật phẩm không phù hợp", `smith::SMITH_REFUSES`). Cánh nâng và Tách đá **như Áo** khi chưa đặt số riêng (`need_wing`, `fee_wing` của từng lần nâng 0, `split.wing` trống thì theo `need_armor`/R áo, `fee_armor`, `split.armor`; admin › Pháp sư chọn loại "Cánh" để đặt riêng; project đặt, game gốc không có cánh), trần theo cấp nhân vật ([Cánh](items.md#cánh): ≤ 100 +8, ≤ 150 +12, từ 151 +16); mỗi cấp thêm % vào một trong 3 dòng ([Cánh](items.md#cánh)). Đổi hệ không nhận cánh (cánh không có hệ).
- Món lấy từ **túi** (game gốc cũng chỉ có tab Hành trang; đồ đang mặc phải cởi ra). Riêng cánh, cải trang **đang mặc** được Nâng cấp, Tự chọn đá và Tẩy không phải cởi ra (từ 29/12, [Đồ đang mặc](#đồ-đang-mặc)). Phải **đứng gần** Pháp sư (game gốc làm được ở mọi chỗ trong M1).
- Cùng một ô đá chọn nhiều lần thì cộng dồn số viên, như game gốc [Đo ST1].
- **May rủi**: thành công khi số 0..100 rút từ bộ sinh số của kết nối nhỏ hơn tỉ lệ (100% luôn thành công). Server có seed cố định (test) thì kết nối mã k dùng `Rng::new(seed ^ k)`, test đoán trước được bằng `smith::roll`.
- Chữ của SmithResult ("Nâng cấp thành công! Nhẫn Trơn +1", "Luyện đá thất bại! Mất 2 viên đá"…) là của project: gói kết quả của game gốc không có chữ.
- Tên bậc như chữ của game: số La Mã đếm từ 0 theo cấp mặc 1, 21, 51, 101, 151, 201 ("Nhẫn Trơn (bậc 0)", "Giáp Đại Tướng +1 (bậc II)").
- Câu từ chối của game gốc dùng ở đây: "Cần chọn trang bị và đá (có thể thêm bùa bảo vệ)", "Vật phẩm không phù hợp", "Cần chọn đá số lượng 2 đến 24", "Tỉ lệ trên 40% mới có thể thực hiện", "Cần chọn trang bị đã nâng cấp", "Rương đồ không đủ ô trống", "Trang bị đích phải cùng loại với trang bị nguồn".

## Đá

Đá cấp k (mã 411–422, chồng 999) có giá trị 4^(k−1) Đá cấp 1; đá khác cấp cộng dồn được. V là tổng giá trị đá đã đặt. Cao nhất Đá cấp 12.

## Nâng cấp

Tỉ lệ [Thường] = min(trần, ⌊100 × V / R⌋); [Cẩn thận] = min(100, ⌊1,5 × tỉ lệ Thường⌋), làm tròn xuống như game, và tốn thêm Kim [Đo J2, O1: Đá 1 ở +0 16% → 24%, hai viên 33% → 49%; trần Cẩn thận 97, 90, 82, 75 (= ⌊1,5 × 65, 60, 55, 50⌋)]. Phí trả bằng Xu, dòng báo giá "Cần: N Xu" (Kim thì "Cần: N Kim", không ghi dòng này khi Kim là 0), sau dòng tỉ lệ là một dòng báo trước khi thất bại: "Thất bại: tụt về +4, mất đá", có bùa giữ được cấp thì "Thất bại: giữ +6 nhờ bùa bảo vệ, mất đá và bùa", dưới +4 hay đúng mốc (không tụt) thì "Thất bại: giữ +2, mất đá", có bùa mà cấp đó không tụt thì "Thất bại: giữ +8, mất đá và bùa
(cấp này không cần bùa)" (bùa vẫn bị dùng), tỉ lệ 100% thì không có dòng này (project đặt); cải trang vừa quá hạn mà vòng quét chưa ghi thì hỏi giá, Tự chọn đá và Bắt đầu ghi hết hạn trước rồi mới xét; thiếu thì "Không đủ Xu để thực hiện" (game gốc trả phí Pháp sư bằng một loại tiền khoá riêng, thiếu thì lấy cả Xu; bản này đã bỏ loại tiền đó). Bảng `STEPS` (ô không ghi [Đo] là đoán):

Phí từ 21/11 (open beta) chỉ theo loại món, mọi bậc cùng phí [Đo log app 21–27/11, 1.010 lần nâng]. +6→+7 đo 30/11 trên
6 món bậc 51 [Đo MN1, [16-upgrade](../../../docs/app/events/16-upgrade.md#kết-quả-mn1)]: nhẫn, dây chuyền 1.625; nón, áo,
giày 1.300; vũ khí 4.300 (đã áp dụng). Từ +7→+8 là đoán: phí +6→+7 nhân theo bước của bảng phí bản alpha (22.400 /
9.440, …).

**R khác nhau theo loại món** [Đo MN1, +6→+7; Đo log app ở +3→+4 … +5→+6]: nón, áo, giày R trong (654, 670] ở +6;
nhẫn, dây chuyền 1.024; vũ khí trong (2.779, 2.854]. Server (`need_for`): cột R là của nhẫn, dây chuyền; cột "R nón, áo,
giày" và "R vũ khí" khi có số thì dùng số đó (`need_armor`, `need_weapon`), không có thì từ +6→+7 nón, áo, giày lấy R × 16/25
(655 ở +6), vũ khí R × 11/4 (2.816 ở +6), khớp mọi tỉ lệ đo ở MN1; từ +7→+8 cùng tỉ lệ là [Đoán]. Ô trống dưới +6 theo R của
nhẫn [Đoán].

R theo loại ở +3→+4 … +5→+6 lấy từ log app desktop (02–27/11): khi đặt đủ 18 ô mà chưa tới tỉ lệ muốn đạt, app ghi "18 viên
Đá cấp k chỉ được X%" (X là tỉ lệ Thường game gốc trả trong `s2c/90`), món bậc 51. Mỗi dòng cho R trong (100·V/(X+1),
100·V/X] với V = 18 · 4^(k−1); số chọn nằm trong mọi khoảng của cùng loại và cấp (test `upgrade_rates_by_kind_match_app_log`):

| Lần nâng | Nhẫn, dây chuyền | Nón, áo | Vũ khí |
|---|---|---|---|
| +2→+3 | 18 Đá 1 → 36% (nhẫn): R > 48,6 (khớp 50 của O1) | chưa đo | chưa đo |
| +3→+4 | 18 Đá 1 → 7%, 18 Đá 2 → 28%: (248, 257] → **256** | 18 Đá 1 → 13%, 18 Đá 2 → 54% (7 lần): (130, 133] → **132** | 18 Đá 1 → 2%, Đá 2 → 11%, Đá 3 → 45% (9 lần, 4 món): (626, 640] → **640** |
| +4→+5 | 18 Đá 1 → 5%, 18 Đá 2 → 22%: (313, 327] → **320** | 18 Đá 1 → 10%, 18 Đá 2 → 40%: (175, 180] → **180** | 18 Đá 3 → 33% (3 lần): (847, 872] → **864** |
| +5→+6 | 512 (O1) | chưa đo | 18 Đá 3 → 21%: (1.309, 1.371] → **1.344** |

Vài dòng log khác cao hơn khoảng trên (dây chuyền 18 Đá 1 → 42% ở +2, 8% ở +3; áo 18 Đá 2 → 60% ở +4): app ghi "18 viên Đá
cấp k" theo viên rẻ nhất trong cửa sổ, nên ở các lần đó cửa sổ có cả đá cấp cao hơn; chúng chỉ cho cận dưới và đều khớp.
Trước 03/12 server để R +3→+4 là 128, +4→+5 là 256 cho mọi loại (đoán), nên dễ hơn game gốc gấp đôi ở +3→+4.

| Lần nâng | R (nhẫn, dây chuyền) | R nón, áo, giày | R vũ khí | Trần Thường | Phí nhẫn, dây chuyền | Phí nón, áo, giày | Phí vũ khí | Kim (Cẩn thận) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| +0→+1 | 6 [Đo] | như nhẫn | như nhẫn | 80% [Đo] | 10 [Đo] | 8 [Đo] | 30 [Đo] | 5 [Đo] |
| +1→+2 | 9 [Đo] | như nhẫn [Đo J2] | như nhẫn | 75% [Đo] | 23 [Đo] | 18 [Đo] | 70 [Đo] | 5 [Đo] |
| +2→+3 | 50 [Đo: Đá 3 32%] | như nhẫn | như nhẫn | 70% | 83 [Đo] | 50 [Đo] | 205 [Đo] | 5 [Đo] |
| +3→+4 | 256 [Đo log] | 132 [Đo log] | 640 [Đo log] | 65% [Đo] | 395 [Đo] | 210 [Đo] | 975 [Đo] | 5 [Đo] |
| +4→+5 | 320 [Đo log] | 180 [Đo log] | 864 [Đo log] | 60% [Đo] | 500 [Đo] | 290 [Đo] | 1.350 [Đo] | 5 [Đo] |
| +5→+6 | 512 [Đo: Đá 5 50%] | như nhẫn | 1.344 [Đo log] | 55% [Đo] | 800 [Đo] | 405 [Đo] | 2.100 [Đo] | 10 [Đo] |
| +6→+7 | 1.024 [Đo: Đá 5 25%] | R × 16/25 (655) [Đo MN1] | R × 11/4 (2.816) [Đo MN1] | 50% [Đo] | 1.625 [Đo] | 1.300 [Đo] | 4.300 [Đo] | 15 [Đo] |
| +7→+8 | 5.120 [Đo: Đá 5 5%, Đá 6 20%] | R × 16/25 | R × 11/4 | 45% | 3.856 | 3.085 | 10.204 | 20 |
| +8→+9 … +15→+16 | 10.240, gấp đôi mỗi cấp tới 1.310.720 | R × 16/25 | R × 11/4 | 40, 35, … 10, 10% | 8.608 … 258.228 | 6.885 … 206.539 | 22.776 … 683.300 | 25 … 60 |

"Như nhẫn" là [Đoán] trừ chỗ ghi [Đo]; "[Đo log]" là số chọn trong khoảng đo được ở bảng log bên trên.

Bản alpha (31/10–02/11) thu phí khác: nhẫn 19, 49, 121, 280, 769, 2.910, 9.440, 22.400 [Đo], món khác ≈ 2/3 (giáp 12, 33).

R đo từ tỉ lệ một viên (O1: Đá 3 ở +2 32%, Đá 5 ở +5 50%, ở +6 25%, ở +7 5%, Đá 6 ở +7 20%) và từ log app (+3, +4, bảng trên). Đoán: trần giảm 5 mỗi cấp tới 10%; từ +8 R gấp đôi, Kim +5 mỗi cấp.

- **Trần cường hoá** theo cấp mặc [Cẩm nang]: bậc 1 tới +4, bậc 21 tới +8, bậc 51 tới +12, từ 101 tới +16; trang bị cấp 151 tới +20 ([dưới đây](#vũ-khí-17-20)). Cánh theo cấp nhân vật (`[gear.wing] plus_cap`), cải trang tới +8 (`[gear.costume] plus_cap`).
- **Mọi viên đá đã đặt đều mất**, cả khi thừa [Đo J3]. Tối đa 18 viên một lần (`UPGRADE_STONES_MAX`: cửa sổ có 18 ô; mỗi ô một viên là đoán).
- **Thành công**: +1 và món bị khoá giao dịch [Đo J1, J3]; nhiệm vụ ngày "Nâng cấp trang bị" cộng 1. **Thất bại**: mất đá, phí, Kim; cấp về mốc gần nhất bên dưới trong +4, +8, +12, +14 (trang bị cấp 151: thêm +16, +18), dưới +4 giữ nguyên (+7 → +4) [Đo O1, Cẩm nang]; món không bị khoá thêm.
- **Bùa bảo vệ** (`charm` của vật phẩm): sơ, trung, cao, siêu cấp (35–38) cho lần nâng tới +8, +12, +14, +16; có bùa thì thất bại **giữ cấp**; bùa mất cả khi thành công lẫn thất bại [Đo O1]. Bùa cấp cao dùng cho lần nâng thấp hơn được [Đoán].
- Chỉ số món theo cấp cường hoá: cộng số cố định theo bậc ([items.md](items.md#chỉ-số-riêng-từng-món)). Hỏi giá
  nâng cấp thì server gửi thêm UpgradePreview: chỉ số món ở cấp sau (như `s2c/1258`).

### Tự chọn đá

Không có trong game gốc. Chủ game chọn 29/12 (`smith::auto_stones`, `crates/core/src/smith/auto.rs`).

- Client gửi c2s SmithAutoStones `u8 ô món, u8 cẩn thận`. Server trả s2c SmithAutoStones: `u8 ô món, u8 tỉ lệ, u8 đạt
  tỉ lệ cao nhất, u8 n, n × {u8 ô, u16 số}`. Server chỉ chọn, không lấy gì khỏi túi. Client đặt các viên đó vào cửa sổ
  rồi hỏi giá như khi người chơi tự đặt.
- **Mục tiêu** là tỉ lệ cao nhất món đó có thể đạt: trần Thường, hay min(100, ⌊1,5 × trần⌋) khi Cẩn thận.
- Server tìm giá trị V nhỏ nhất mà tỉ lệ(V) ≥ mục tiêu. Sau đó chọn đá trong túi có tổng 4^(k−1) nhỏ nhất mà vẫn ≥ V,
  tối đa `upgrade_stones` viên. Hai cách cùng tổng thì lấy cách nhiều viên hơn, để giữ đá cấp cao.
  `choose_levels` tìm theo chiều sâu từ đá cấp cao xuống. Tìm quá 200.000 bước thì dừng và lấy cách tốt nhất đã thấy.
- **Đá khoá dùng trước**: cùng cấp thì lấy từ chồng khoá trước, rồi tới ô nhỏ hơn.
- Không đủ đá để đạt mục tiêu thì lấy các viên giá trị cao nhất (`đạt` = 0). App báo "Không đủ đá để đạt tỉ lệ cao
  nhất, đã chọn mức cao nhất có thể (X%)".
- Từ chối bằng Notice + Refused(126), không gửi SmithAutoStones:
  - không ở gần Pháp sư;
  - món không nâng được (lỗi như khi hỏi giá Nâng cấp);
  - túi không có đá: "Hành trang không có đá để nâng cấp".
- Gói mới, không tăng giao thức. Server cũ cắt kết nối khi gặp mã c2s lạ, nên lúc vào game server gửi s2c
  SmithFeatures (`u8 cờ`, bit 0 = có Tự chọn đá, bit 1 = nhận c2s UseMany: [items.md](items.md#dùng-nhiều), bit 2 = nhận
  [đồ đang mặc](#đồ-đang-mặc)). App chỉ hiện nút "Tự chọn đá" sau khi nhận bit 0.

**Đặt lại sau mỗi lần (app).** Sau mỗi lần Nâng cấp (thành công hay thất bại), app đặt lại đúng số đá cùng loại và bùa
của lần trước, rồi hỏi giá mới. Dòng báo giá hiện dưới dòng kết quả.

- Đá khoá được lấy trước.
- Thiếu bất kỳ loại đá nào thì không đặt gì, app báo "Không còn đủ đá như lần trước, hãy chọn lại".
- Hết bùa thì vẫn đặt đá, app báo "Đã hết {bùa}, lần này không có bùa bảo vệ".
- App đặt lại khi túi đã trừ đá của lần vừa nâng: lúc nhận kết quả (Offline trừ túi trước khi báo kết quả) hay lúc gói túi
  tới sau kết quả, tuỳ cái nào tới sau.
- Câu trả lời Tự chọn đá chỉ áp cho đúng cửa sổ và món đã hỏi. Đổi Thường ↔ Cẩn thận lúc đang chờ thì câu trả lời cũ bị bỏ
  qua, vì nó chọn cho tỉ lệ của chế độ kia.
- Logic ở `SmithBench.RefillUpgrade` (`games/Assets/Games/Core/Smith/SmithBench.cs`).

<a id="hiệu-ứng-nâng-cấp-app"></a>**Hiệu ứng nâng cấp (app, chủ game 29/12; mọi việc 30/12).** Server không đổi gì. Các kiểu:

| Kiểu | Việc | Lúc chờ | Kết quả |
|---|---|---|---|
| Có tỉ lệ thất bại | Nâng cấp, Ghép Nhẫn, Ghép bùa, Dung hợp bảo thạch | búa đập hai nhát | thành công (có băng giữa màn) hoặc thất bại |
| Luôn thành công | Tách đá, Chuyển hoá, Đổi hệ, Khai Linh, Tẩy Linh, Phóng sinh, Tẩy cánh / cải trang, Đục lỗ, Nâng sao, Khảm, Tháo, Chế Tạo đá | hộp chờ như trước | loé sáng ngắn |
| Không hiệu ứng | Luyện đá (việc đơn giản, làm liên tục) | hộp chờ như trước | chữ và đá vừa nhận |

Chế tạo trang bị (`CraftWindow`): chế được thì loé sáng ở ảnh món trong bảng vừa chế, phẩm chất Quý trở lên có thêm
[băng phẩm chất](craft.md#băng-phẩm-chất-client); hỏng (khi công thức có tỉ lệ dưới 100%) thì hiệu ứng thất bại ở ô nguyên liệu đầu. Ghép nhiều và Ghép nhanh không có hiệu ứng, vì ghép liên tục nhiều lần. Việc nào
thuộc kiểu nào nằm ở `SmithFxTimeline.Strikes`; thêm việc có tỉ lệ thất bại thì thêm vào đó.

Từng hiệu ứng (số dưới đây là của Nâng cấp, việc khác dùng lại):

- **Đập**: bấm Bắt đầu thì hộp "Đang nâng cấp" (búa đập đe của game gốc) mở như trước. Ô món lún xuống đúng hai nhát búa
  (0,24 s và 0,40 s), mỗi nhát có chớp sáng và chùm tia lửa vàng cam, kèm tiếng "keng". Kết quả tới sớm thì app giữ lại tới
  0,56 s mới hiện, để thấy đủ hai nhát. Kết quả tới muộn hơn thì hiện ngay khi tới.
- **Thành công**: ô nảy nhẹ; tia sáng vàng xoay sau món; vệt lóe quét chéo qua món; 8 sao vàng toả ra. Có tiếng "ting".
  Hiệu ứng ở ô dài 1 s.
- **Băng giữa màn** (chủ game 29/12: "+N Thành công" phải ra giữa màn, cộng càng cao càng đẹp): mỗi lần thành công, giữa màn
  hiện một băng tối có hai chỉ sáng trên dưới, tia sáng xoay, số cấp mới to (chữ số của trận) và một câu khen. Băng bật to rồi
  thu về, cuối thì bay lên và mờ dần. Cộng càng cao thì số và chữ càng to, tia sáng càng to và rõ, sao càng nhiều, băng càng
  dài, ở lâu hơn (1,4 s ở hạng 1, 2,1 s ở hạng 7). Màu theo màu viền ô của bậc:

  | Cấp mới | Hạng | Màu | Câu | Thêm |
  |---|---|---|---|---|
  | +1…+4 | 1 | lục | Thành công! | |
  | +5…+8 | 2 | lam | Tuyệt vời! | |
  | +9…+12 | 3 | tím | Xuất sắc! | vòng sóng |
  | +13, +14 | 4 | cam | Phi thường! | lớp tia thứ hai quay ngược |
  | +15, +16 | 5 | đỏ | Huyền thoại! | |
  | +17, +18 | 6 | vàng (viền lửa) | Thần binh! | tia vàng |
  | +19, +20 | 7 | vàng (lửa vàng) | Vô song! | |

  Việc ghép (Ghép Nhẫn, Ghép bùa, Dung hợp) không có "+N": băng hiện ảnh món ghép ra. Hạng trải đều theo bậc của món
  trên bậc cao nhất của loại đó (Nhẫn LN6, bùa thần cấp: hạng 7), xem `SmithFxTimeline.ItemGrade`.

  Băng không chặn bấm. Bấm Bắt đầu lần nữa hay đóng cửa sổ thì băng tắt ngay.
- **Lên mốc** (đổi kiểu viền: +1, +5, +9, +13, +15, +17…+20): như thành công, thêm vòng sóng sáng loang ra ở ô, tia sáng to
  hơn, 12 sao, thêm tiếng thứ hai. Hiệu ứng ở ô dài 1,4 s.
- **Thất bại**: ô rung ngang, chớp đỏ, chữ "Thất bại" rơi xuống trên ô. Bị tụt cấp thì thêm dòng "Tụt về +N". Có tiếng báo
  hỏng. Dài 0,9 s.
- **Loé sáng** (việc luôn thành công): như thành công nhưng nhỏ, nhạt và ngắn hơn (0,7 s, 6 sao), có tiếng "ting", không có búa
  và băng giữa màn. Kết quả hiện ngay khi tới.
- **Chỗ hiện**: lúc đập thì mọi ô món đã đặt cùng nảy. Có kết quả thì ở món vừa nhận (Ghép bùa đã tự đặt
  lại bùa cho lần sau thì chỉ có băng giữa màn); Tẩy và Khai Linh ở món còn trong lưới;
  Chuyển hoá ở món nhận cấp; Khảm ở lỗ vừa nhận đá; Tháo ở viên vừa tháo. Đặt hay bỏ món thì hiệu ứng đang chạy ở lưới tắt.
  Trong lưới và danh sách bùa, chữ "Thất bại" nằm ngay trên món, vì phía trên ô là nhãn hay mép khung.
- Quầng lên cấp của game gốc (`SmithFlashFx`) vẫn chạy cùng lúc.
- Tiếng theo mức "Âm thanh" trong Cài đặt. Khoá tiếng là `smith_strike`, `smith_success`, `smith_tier`, `smith_fail` trong
  `Resources/MapExtraArt.asset`. Hiện dùng tiếng có sẵn: chặn đòn, sao, vàng của bàn cờ, đổi chỗ hỏng.
- Ảnh `ui/smith_fx_rays`, `smith_fx_ring`, `smith_fx_shine`, `smith_fx_rays_white`, `smith_fx_ring_white`, `smith_fx_band` vẽ
  bằng code (bản trắng để tô màu bậc). `ui/smith_fx_star` là sao `i-star` của game đổi sang
  vàng. Tia lửa dùng `slotfx_glint` tô màu.
- Mock và test không giữ kết quả, vì không có khung hình nào để nhả (`SmithWindow.HoldsResult`).
- Chụp từng khung: cảnh UiMock `smith-fx:<strike|success|tier|fail|drop|upN>@<giây>` (`upN`: vừa lên +N). Việc khác: cảnh của việc đó cộng
  `@<giây>`, `@strike:<giây>` hay `@fail:<giây>`, ví dụ `smith-ring@strike:0.27`, `gem-inlay@0.25`, `craft-ready@fail:0.3`.
- Code: `Core/Smith/SmithFx.cs` (thời điểm, tiếng, loại hiệu ứng, `Grade`), `SmithFxView.cs` (hình ở ô), `SmithFxBanner.cs`
  (băng giữa màn), số đo ở `HudSmithSpec.Fx` và `HudSmithSpec.Fx.Banner`, câu khen `smith.fx.grade_1…7` trong `vi.json`.

### Đồ đang mặc

Chủ game chọn 29/12 cho cánh, cải trang, 30/12 thêm vũ khí, áo, nón, giày, nhẫn, dây chuyền (game gốc phải cởi ra;
`crates/core/src/smith/worn.rs`). Món **đang mặc** có icon áo giáp lam ở góc dưới trái ô (`ui/smith_worn_mark`). Nâng cấp
[Thường], [Cẩn thận] nhận mọi món trừ thú cưng, chọn ở bảng "Chọn trang bị" của ô trang bị (dưới); Tẩy cánh, cải trang nhận cánh, cải trang,
hiện ở đầu bảng chọn của lưới.

- **Gói tin không đổi.** Ô món vẫn là `u8`. Ô túi luôn dưới `items::BAG_MAX` (90), nên món đang mặc lấy mã
  `200 + chỉ số ô trang bị` (`smith::worn_code`): vũ khí 200, áo 201, nón 202, giày 203, nhẫn 204, dây chuyền 205, cánh 207,
  cải trang 208. App cũ không gửi các mã này, nên vẫn chạy như trước
  (cởi ra rồi nâng).
- Mã dùng được ở c2s SmithUpgrade (ô món), SmithAutoStones (ô món), SmithGearWash (một trong hai ô). SmithResult, s2c
  SmithAutoStones và UpgradePreview trả lại đúng mã đó (UpgradePreview vẫn ghi chỗ là túi).
- Nhận mọi ô trừ thú cưng (`smith::WORN_TAKES`); mã 206 (thú cưng) trả "Vật phẩm không phù hợp", ô trống trả lời như ô túi
  trống. Tẩy vẫn chỉ nhận cánh, cải trang; nhẫn Luyện Ngục vẫn không nâng. Tách đá, Chuyển hoá, Đổi hệ, Bảo thạch vẫn chỉ nhận món trong túi.
- Luật như món trong túi: cùng phí, Kim, tỉ lệ, trần theo cấp nhân vật; cải trang hết hạn không nâng, không tẩy; đá, bùa, phù
  vẫn lấy từ túi.
- Làm xong server ghi cấp +, mã bốc vào ô trang bị (món đang mặc luôn khoá), tính lại chỉ số nhân vật (máu đang có không vượt
  mức mới), gửi lại CharacterInfo, Equipment, Costume và BagSlots. Người chơi xung quanh thấy hình mới như sau khi mặc đồ.
- Lịch sử thao tác ghi ô là mã 200–208; admin hiện "đang mặc" thay cho "ô N".
- App chỉ hiện cánh, cải trang đang mặc khi SmithFeatures có bit 2, và sáu ô còn lại khi có thêm bit 3 (`FEATURE_WORN_GEAR`,
  cờ 8). Server 29/12 có bit 2 mà không có bit 3 (trả "Vật phẩm không phù hợp" cho mã 200–205); server cũ hơn coi mọi mã này
  là ô túi trống. Nhờ hai bit, app mới nối server nào cũng chỉ hiện món server đó nhận.
- Cửa sổ Nâng cấp [Thường], [Cẩn thận] (chủ game chọn 30/12) **không có tab** Nâng cấp / Hành trang. Ô trống có dấu "+" mảnh màu
  lam; trên ô trang bị và ô bùa có chữ "Chọn trang bị" / "Chọn bùa bảo vệ" (mất khi đã đặt món), lưới đá không có nền khung, chỉ một viền mảnh bo góc vẽ bằng code, chữ "Chọn đá" nằm trên viền trên
  kiểu fieldset. Chạm "+" thì mở bảng chọn của ô đó, ô trống lấp kín khung; món đã đặt không hiện lại:
  - **Ô trang bị:** có trang bị đang mặc thì bảng chia hai phần có tiêu đề "Đang mặc" (theo thứ tự ô trang bị) và "Hành trang"; không
    có thì một lưới. Chạm một món là đặt vào ô.
  - **Lưới đá:** chỉ đá (bùa không nằm trong lưới). Ô trống đầu tiên có "+". Chạm một viên thì hỏi số viên, mặc định lấp hết chỗ trống.
  - **Ô bùa** ở hàng trên, bên phải: bùa bảo vệ trong túi.
  - Chạm món đã đặt: trang bị và bùa có "Đổi" (mở lại bảng), "Bỏ ra" và nút làm việc; đá có "Bỏ ra" và nút làm việc.
  - Nút làm việc (cả nút dưới cửa sổ) ghi đúng việc, không ghi "Bắt đầu" (project đặt): Nâng cấp, Chuyển hoá, Tách đá, Luyện, Đổi hệ,
    Ghép (Ghép nhẫn, Ghép bùa), Khai Linh, Tẩy Linh, Phóng sinh, Tẩy, Đục lỗ, Nâng sao (`SmithSpec.StartFor`); Chế tạo ghi "Chế tạo".
  - Lời báo giá có dòng thất bại (server ghi, xem trên): người chơi biết trước tụt về đâu, giữ cấp nhờ bùa, hay mất bùa vô ích.
  - Cẩn thận chưa đặt gì: lời "Cẩn thận: tỉ lệ thành công gấp 1,5 lần, tốn thêm Kim" và "Chạm dấu + để chọn trang bị, đá và bùa bảo vệ".
  - Bảng đang mở mà cửa sổ vẽ lại (báo giá về, túi đổi) thì bảng vẽ lại theo số mới. Bảng không liệt kê thẻ danh hiệu (server không coi là trang bị).
  - Nút "Cẩn thận" của công tắc Thường / Cẩn thận có icon Kim sau chữ (kiểu này tốn thêm Kim). Màn dọc: hai nút nằm ngay trên Stack, nên
    hàng ô hạ xuống bằng chiều cao chữ "Chọn …" cho chữ khỏi đè nút. Cửa sổ không có hai nút đó (mọi cửa sổ khác, Nâng cấp mở riêng một
    kiểu) thì Stack lên 16 (nửa hàng nút, `HudSmithSpec.Portrait.StackNoRow`): chữ trên hàng ô vẫn nằm dưới bảng tên cửa sổ.
  - Code: `SmithWindow.Picker.cs`, `SmithBench.UsesPickers` / `Pickable`, số đo `HudSmithSpec.Picker`.
- **Mọi cửa sổ khác** (chủ game 30/12: bỏ các tab nhỏ Kết hợp / Khảm / Đục lỗ… | Hành trang) cũng không có tab, chọn món như Nâng cấp:
  - Ô trang bị (Chuyển hoá "Đồ nguồn", "Đồ đích"; Tách đá, Đục lỗ, Nâng sao, Khảm, Gỡ "Chọn trang bị") trống thì "+" và chữ ở trên, mở bảng
    "Chọn trang bị". Chuyển hoá: bảng của "Đồ nguồn" chỉ có món +N, bảng của "Đồ đích" chỉ có món +0 không lỗ, không sao, và khi đã
    đặt nguồn thì chỉ món cùng chỗ mặc, cấp mặc bằng hoặc cao hơn (`SmithPick.Source`, `Target`, `SmithBench.FitsSource`); đổi nguồn mà
    đích không còn hợp thì đích bị bỏ ra. Ô bảo thạch của Khảm ("Chọn bảo thạch") mở bảng chỉ có vật phẩm không phải trang bị; chưa đặt
    trang bị thì "+" của ô này mở bảng trang bị trước (đá chỉ đặt được sau trang bị).
  - Lưới (kiểu fieldset như lưới đá): chữ trên viền nói đúng món cần đặt, cũng là tiêu đề bảng chọn (`SmithSpec.Picker.Grid`): Luyện đá
    "Chọn đá", Chuyển hoá "Chọn vật phẩm Chuyển hoá", Đổi hệ "Chọn trang bị, Linh Châu", Ghép nhẫn "Chọn nhẫn Luyện Ngục", Khai Linh
    "Chọn thú cưng, Khai Linh Đan", Đục lỗ "Chọn Búa Đục Lỗ", Nâng sao "Chọn Đá Tăng Sao"… Ô trống đầu tiên có "+".
  - Tách đá không đặt gì vào lưới: có báo giá thì chỗ đó vẽ sẵn từng loại đá sẽ nhận kèm số lượng ("Đá nhận được", lấy từ `preview` của
    SmithQuote), dưới là lời "trang bị về +0, đá đã đập được trả về túi và bị khoá giao dịch. Không tốn tiền."; chưa có thì chỉ có lời đó.
  - Chuyển hoá chỉ có 1 ô vật phẩm giữa khung. Cửa sổ từ 3 ô trở xuống (Đổi hệ, Ghép nhẫn, Linh thú, Tẩy) cũng xếp ô giữa khung; báo giá
    có đúng một món sẽ ra thì vẽ thêm mũi tên và món đó. Dọc: số cột chia đều các hàng (12 ô 6 + 6, 18 ô 3 hàng 6; `Cells.EvenColumns`).
  - Đục lỗ, Nâng sao: lưới một hàng 6 ô, đặt đầy mới mở hàng thứ hai (tối đa 12). Bảng lỗ: lỗ chưa đục là mặt đá nứt, lỗ đục lần này có mũi
    đục, dưới ghi "Đang có 3 lỗ, đục thêm thành 4 lỗ"; hai ô món có số lỗ trước và sau ở góc dưới trái. Bảng sao: hai hàng sao vàng,
    sao chưa có là khuôn trống, sao kế tiếp nhấp nháy trong khuôn, dưới ghi % chỉ số bây giờ và của sao kế tiếp (`HudGemSpec.Step`).
  - Dấu sao trên ô trang bị (mọi nơi): ngôi sao ở góc trên phải, số sao trong lòng, cứ 2 sao đổi màu: lục, lam, tím, cam, đỏ
    (`HudGemSpec.Badge`; bảng Nâng sao và dòng sao ở chi tiết món thì luôn vàng); đồ hỏng thì
    sao nhỏ lại nằm dưới dấu hỏng.
  - Bảo thạch (Đục lỗ, Nâng sao, Khảm, Gỡ) chưa đặt trang bị: chỗ hàng lỗ / sao ghi "Chọn trang bị để xem các lỗ" ("…các sao"), không vẽ
    6 lỗ "Chưa đục". Cửa sổ có ô trang bị
    riêng (Chuyển hoá, Đục lỗ, Nâng sao) chỉ hiện vật phẩm không phải trang bị; Luyện đá, Đổi hệ, Ghép nhẫn, Linh thú, Tẩy cánh / cải trang
    hiện mọi món cửa sổ nhận (`SmithBench.GridPick`). Dung hợp bảo thạch: ô trống đầu trong 4 ô.
  - Ghép bùa: dòng cuối danh sách là ô "+" với lời "Chạm để chọn bùa", tới khi đặt đủ số bùa nhiều nhất.
  - Món đặt từng viên (đá, bùa của Ghép bùa) đặt được hơn 1 viên thì hỏi số viên, mặc định hết chỗ trống; món khác đặt luôn.
  - Chạm món ở ô trang bị, ô đích, ô bảo thạch có thêm nút "Đổi" (mở lại bảng của ô đó). Túi đổi lúc bảng đang mở thì bảng vẽ lại
    với số mới, giữ chỗ đang cuộn.
  - Chế tạo trang bị / cánh / Băng Kiếm (`CraftWindow`) cũng vậy: lưới "Chọn nguyên liệu", "+" mở bảng nguyên liệu, chạm thì đặt cả chồng.
    Mở cửa sổ thì nguyên liệu [tự vào lưới](craft.md#tự-điền-nguyên-liệu-client).

<a id="vũ-khí-17-20"></a>

### Trang bị cấp 151 +17…+20

Của bản làm lại, game gốc dừng ở +16. Chủ game đặt 17/12 cho vũ khí cấp 151 (738–743), 20/12 cho mọi trang bị cấp 151 (thêm 48 món
750–797) và thêm mốc +18. Trần theo `plus_cap` (vũ khí theo `weapon_plus_cap` khi có), mặc định hai bảng như nhau. Cánh, cải
trang không bao giờ quá +16 (`GEAR_PLUS_MAX`, `slot_plus_max`), nhẫn Luyện Ngục không cường hoá.

| Lần nâng | R vũ khí (gấp đôi dòng trước; áo, nón, giày 1.677.721 … 13.421.772) | Trần Thường / Cẩn thận | Đá ít nhất để chạm trần (vũ khí) | Phí vũ khí | Kim (Cẩn thận) |
|---|---:|---:|---|---:|---:|
| +16→+17 | 7.208.960 | 8 / 12% | 1 Đá 11 | 1.025.000 | 65 |
| +17→+18 | 14.417.920 | 6 / 9% | 1 Đá 11 | 1.537.000 | 70 |
| +18→+19 | 28.835.840 | 5 / 7% | 2 Đá 11 | 2.306.000 | 75 |
| +19→+20 | 57.671.680 | 4 / 6% | 3 Đá 11 | 3.459.000 | 80 |

- Mốc **+16** và **+18** (`fail_level`): thất bại không bùa ở +17 về +16, ở +19 về +18; ở +16 và +18 không tụt nên không cần bùa.
- **Bùa bảo vệ thần cấp** (816, `charm = 20`) giữ cấp ở +17→+18 và +19→+20; bùa cũ chỉ tới +16. Lấy từ [Ghép bùa](#ghép-bùa)
  (21/12); Cửa hàng và quà thì chủ game thêm trong admin. Bùa thánh cấp (829, tới +18) đã bỏ ngày 20/12: có mốc +18 thì một loại bùa là đủ, mã 829 để trống.
- Phí áo, nón, giày: 309.800, 464.700, 697.000, 1.045.600 Xu; một viên Đá cấp 12 chạm trần ở mọi bước.
- Production đã lưu khoá `smith` với `plus_cap` tới +16: sau khi deploy server phải sửa dòng cuối thành cấp 150 → +16 và cấp cao hơn →
  +20, không thì áo, nón, giày vẫn dừng ở +16 (vũ khí không cần vì khoá đó chưa có `weapon_plus_cap`).
- Chỉ số: bảng `gear.plus` bậc 151 có 16 số, +17…+20 tự cộng tiếp bước +15→+16 (tấn công +39 mỗi cấp, thuộc tính +26, sinh lực +250, chí
  mạng +2, trước khi nhân phẩm chất). Muốn khác thì thêm số thứ 17…20 vào `add` trong admin.
- Tách đá cộng ⌈R/2⌉ mỗi cấp như từ +8. Chuyển hoá món +17 trở lên cần **Chuyển hoá trang bị siêu cấp** (830, `transmute = 20`; 618 chỉ
  tới +16), cũng lấy từ Ghép bùa.
- Bản sửa `smith` lưu trước 17/12 có 16 dòng `steps`, không có `weapon_plus_cap`: lúc đọc tự nối 4 dòng mặc định (trần không cao hơn dòng cuối
  đã lưu) và lấy bảng trần mặc định (`steps_to_max`).
- Hiệu ứng trên người: [character-sprites.md › Vũ khí +17…+20](../../../docs/app/character-sprites.md#vũ-khí-17-20).

## Luyện đá

2–24 viên, khác cấp được [Đo + Suy luận J2, J3, LD1, LD2]:

- Đá ra là cấp T nhỏ nhất có 4^(T−1) ≥ V; không quá Đá cấp 12.
- Tỉ lệ ⌊100 × V / 4^(T−1)⌋, phải **trên 40%** ("Tỉ lệ trên 40% mới có thể thực hiện").
- Phí ⌈0,4 × 4^(T−1)⌉ [Đo T = 2, 4, 5, 6, 7] (Đá 2: 2, Đá 3: 7, Đá 6: 410, Đá 7: 1.639).
- Một kiểu Luyện đá duy nhất, phí luôn là Xu. Đá ra **chưa khoá** khi mọi viên đặt vào chưa khoá [Đo J3]; có viên khoá thì đá ra khoá. Ví dụ: 4 Đá 5 khoá ra Đá 6 khoá, phí 410 Xu [Đo J2]. Game gốc có hai cửa sổ ([Xu] và một cửa sổ trả bằng tiền khoá); bản này gộp thành kiểu [Xu], gói SmithFuse không còn byte cửa sổ (giao thức 20) và dòng "Luyện đá" của menu Pháp sư là dòng lá.
- Thành công: mọi viên mất, một viên mới vào túi. **Thất bại**: mất phí và mọi viên, trừ **1 viên cấp cao nhất** đã đặt
  được trả lại, ở lại ô cũ, giữ cờ khoá [Đo MN1: 2 Đá 5 mất 1; 3 Đá 5 mất 2; 2 Đá 6 + 2 Đá 5 mất 2 Đá 5 và 1 Đá 6, trả
  1 Đá 6]. SmithResult kèm bản ghi ô đó, chữ "Luyện đá thất bại! Mất N viên đá, còn lại 1 Đá cấp K" (của project).
- Thiếu viên: "Cần chọn đá số lượng 2 đến 24".
- Đá ra không có chỗ (đã tính ô trống ra khi mất hết đá đặt): "Rương đồ không đủ ô trống", báo ngay lúc hỏi giá và từ chối **trước khi bốc**,
  nên thắng hay thua đều không mất gì. Ghép bùa cùng cách (`smith::room_after`).

### Ghép nhiều (client)

Project đặt (chủ game chọn 10/12; game gốc không có), **chỉ ở client** Unity (`Core/Smith/FuseBatch.cs`); server không đổi gì,
không có gói mới. Cửa sổ Luyện đá có nút **Ghép nhiều** ở góc dưới phải bảng chữ: hộp chọn "Ghép đá … lên tới" một Đá cấp (2–12,
mặc định cấp cao nhất ghép tới được), tính trước số lần, phí, đá nhận và đá dùng; bấm **Ghép** thì client tự gửi lần lượt các gói
Luyện đá thường (`việc` 1), mỗi lần chờ gói túi sau kết quả rồi mới tính lần sau, và hai lần gửi cách nhau ít nhất **0,07 giây**
(`SmithSpec.Batch.StepSeconds`): mạng nhanh thì trả lời về sau chưa tới 20 ms, gửi liền tay sẽ vượt
[30 gói mỗi giây](limits.md#tần-suất-gói) và bị server đóng kết nối. Không có giới hạn số lần.

- Chỉ ghép phần **chắc chắn thành công**: các viên dưới cấp T có tổng giá trị đúng 4^(T−1) (tỉ lệ 100%), tối đa 24 viên một lần.
  Mỗi lần chọn T cao nhất không quá cấp đã chọn, lấy viên cấp cao trước (ít viên nhất); hết phần nào như vậy thì xong. Ví dụ 64 Đá 1
  lên Đá 4: 3 lần 16 viên ra Đá 3, rồi 3 Đá 3 + 16 Đá 1 ra Đá 4 (4 lần, phí 3 × 7 + 26).
- Phí, đá ra, log, kiểm tra: y như bấm tay (server tính lại từng lần); không đổi kinh tế, chỉ đỡ bấm.
- Mỗi lần ghép chỉ dùng đá cùng loại khoá (toàn đá không khoá, ra đá không khoá; hay toàn đá khoá), để đá không khoá không bị
  ghép thành đá khoá. Cửa sổ Luyện đá chỉ còn một (từ giao thức 20), nên hộp Ghép nhiều có hai nút **Đá không khóa** / **Đá khóa**
  để chọn loại, mở sẵn ở loại ghép được; không loại nào ghép được thì báo không đủ đá. Không có đá đúng loại: "Không đủ đá khóa để ghép (cần 4 viên cùng cấp)…".
- Đang chạy: nút thành **Dừng** (lần đang chờ vẫn xong rồi mới dừng; bấm lần hai thì thôi chờ), nút Luyện và đặt món bị khoá, bảng
  chữ hiện "Đang ghép đá... n/tổng". Server từ chối (thiếu tiền, túi đổi…) hay mất kết nối thì dừng;
  chờ kết quả và gói túi quá **10 giây** (`SmithSpec.Batch.ReplyTimeoutSeconds`, 13/12) cũng coi như mất kết nối (rớt mạng làm client
  bỏ yêu cầu đang chờ mà không báo), kết quả tới muộn trong 5 giây sau đó bị bỏ qua. Xong hay dừng: "Ghép xong n lần,
  phí …", "Nhận được: …", "Đã dùng: …" (so số đá lúc bắt đầu).
- Đóng cửa sổ giữa chừng thì thôi gửi; các lần đã ghép giữ nguyên.

## Ghép bùa

Project đặt (chủ game chọn 21/12; game gốc không có). Pháp sư → Chế tạo → **Ghép bùa**: đặt từ 2 bùa **cùng loại,
cùng cấp**, tới số nhiều nhất của bậc (mặc định 5), thành công ra **1 bùa cấp kế**. Code: `core/src/smith/charm.rs`.

| Loại | Các bậc |
|---|---|
| Bùa bảo vệ | sơ cấp 35 → trung cấp 36 → cao cấp 37 → siêu cấp 38 → thần cấp 816 |
| Chuyển hoá trang bị | sơ cấp 616 → trung cấp 617 → cao cấp 618 → siêu cấp 830 |

| Số bùa | Tỉ lệ (mặc định) | Thất bại mất | Bùa tốn trung bình cho 1 bùa cấp kế |
|---|---|---|---|
| 2 | 40% | 1 | 3,5 |
| 3 | 60% | 2 | 4,33 |
| 4 | 80% | 3 | 4,75 |
| 5 | 100% | – | 5 |

- **Admin sửa từng bậc** (`charm_steps`, Pháp sư › Ghép bùa): mở / tắt, % khi đặt 2, 3, 4… bùa, số bùa **trả lại khi thất bại** (mặc định
  1, ít hơn số bùa nhiều nhất, luôn mất ít nhất 1), phí
  bằng Xu hay Kim (`fee_currency` 0 hay 2; mặc định 0 Xu, phí 0; mất cả khi thất bại; Kim tính vào Mốc tiêu như
  Kim của Cẩn thận).
- **Số bùa nhiều nhất** của mỗi bậc = số dòng `rates` + 1, từ 2 tới 20 (`CHARM_LIMIT`), và dừng ở tỉ lệ 100% đầu tiên: đủ 100% rồi thì đặt
  thêm chỉ phí bùa nên server từ chối "Tối đa n bùa mỗi lần ghép". Admin: ô "Mỗi bùa" điền cả dãy (20% → 40 / 60 / 80 / 100%, tối đa 5
  bùa; 5% → tới 20 bùa), ô "Tối đa" bớt hay thêm số bùa, bấm vào các thẻ % để chỉnh riêng từng số bùa.
- **Khoá**: có một bùa khoá trong lần ghép thì bùa ra khoá giao dịch (lời báo trước khi bấm). Trừ bùa khoá trước, cả khi thất bại.
  Admin đổi được từng bậc (`lock_rate`, phần vạn, cột "Bùa ra khóa"): không đặt là theo bùa đặt vào như trên, 10 000 luôn khoá, 0 không
  khoá, ở giữa thì mỗi lần ghép bốc theo tỉ lệ (khi đó không xét bùa đặt vào, lời báo ghi "30% khoá giao dịch"). Dưới 10 000 thì bùa khoá
  mua ở Cửa hàng ghép ra được bùa bán được; admin cảnh báo.
- Từ chối: chưa đủ 2 "cần thêm bùa cùng loại" kèm bảng %, quá số bùa nhiều nhất, khác loại hay khác cấp, bùa cấp cao nhất, bậc đang tắt, túi không còn chỗ cho bùa ra (xét trước khi bốc nên thua cũng không mất bùa).
- Gói `c2s/119` SmithCharm: `u8 việc (0 hỏi giá, 1 bắt đầu), u8 n, n × {u8 ô, u16 số bùa}`; trả SmithQuote / SmithResult việc 9.
  0 ô là hỏi lời lúc trống: server gửi kèm `s2c/112` SmithCharmLimits (`u8 n, n × {u32 mã bùa, u8 số bùa nhiều nhất}`) trước SmithQuote.
  Gói riêng, bản game cũ bỏ qua nên không tăng giao thức; bản cũ (tới 0.1.156) có 4 ô, vẫn ghép được tới 4 bùa (mặc định 80%). Nhật ký loại `charm_merge`.
- **Client**: cửa sổ là danh sách, mỗi dòng một loại bùa, bùa khoá và không khoá tách dòng (ảnh, tên, khoá, tổng số đã đặt của các
  chồng, nút "Bỏ" bỏ cả dòng), dưới cùng "Đã đặt: n/tối
  đa"; server chưa gửi số nhiều nhất thì là 4. Hộp "Chọn nhiều" để sẵn số tối đa. Sau mỗi lần ghép, túi còn đủ thì client đặt
  lại đúng số bùa đó (cùng loại, đúng số bùa khoá và không khoá) và hỏi giá, bấm Ghép là ghép tiếp (`SmithBench.Refill`). Bản game cũ bấm dòng
  menu này chỉ thấy thông báo chưa mở.
- **Khi deploy**: dòng menu nằm trong world.toml. Bản admin đã lưu khoá `npcs` thì che mất, phải thêm "Ghép bùa" và "Tẩy cánh, cải trang"
  vào menu NPC 161 trong admin; đã lưu khoá `shops` thì thêm 831, 832 vào Cửa hàng [Kim].

## Tách đá

Món đã nâng về +0 (giữ khoá), trả đá **đã khoá**, không tốn tiền; túi không đủ chỗ thì "Rương đồ không đủ ô trống" [Đo J3]; món +0: "Cần chọn trang bị đã nâng cấp".

Số đá theo **loại món và cấp**, không ngẫu nhiên, không tính lần thất bại hay đá đã dùng [Đo J3, SP1 ([số đá theo loại món](../../../docs/app/events/16-upgrade.md#tách-đá-theo-loại-món))]. Giá trị tính bằng Đá cấp 1, cộng dồn (`smith::split_value`):

| Loại món | +1 | +2 | +3 | +4 | +5 | +6 | +7 | Từ +8 |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| Nhẫn, dây chuyền | 3 | 10 | 35 | 163 | 323 | 579 | 1.091 | mỗi cấp + ⌈R/2⌉ của lần nâng đó |
| Nón, áo, giày | 2 | 6 | 23 | 89 | 177 | 305 | 633 | như trên |
| Vũ khí | 9 | 30 | 96 | 409 | 841 | 1.521 | 2.929 | như trên |

Tới +7 là số đo trên món bậc 51 (nhẫn, dây chuyền, nón, vũ khí) [Đo SP1]; áo, giày theo nón và món bậc khác theo cùng bảng [Đoán]. Từ +8 [Suy luận]: bước +6→+7 của cả ba loại tăng đúng ⌈R/2⌉ (512, 328, 1.408). Giá trị đổi ra ít viên nhất, cấp cao trước, và liệt kê từ cấp thấp lên như câu của game ("Nhận được: 3 Đá cấp 1, 1 Đá cấp 4, 1 Đá cấp 6, "; project bỏ dấu phẩy cuối) [Đo SP1]. Đá vào túi cũng theo thứ tự đó, mỗi loại vào ô trống thấp nhất [Đoán: game gốc chỉ mới tách thật món +1, một loại đá].

## Chuyển hoá

Món nguồn đã cường hoá → món đích +0 **cùng ô mặc** ("Trang bị đích phải cùng loại với trang bị nguồn"), cấp mặc bằng hoặc cao hơn; tốn 1 vật phẩm Chuyển hoá (`transmute`: sơ, trung, cao cấp 616–618, nguồn tới +10, +13, +16; siêu cấp 830 tới +20, project đặt); luôn thành công, không tốn tiền; đích nhận cấp của nguồn (chặn ở trần của đích) và bị khoá, nguồn về +0 [Đo J3, Cẩm nang]. Thiếu món: "Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá".

## Chế tạo

Pháp sư → Chế tạo ([menu](npc-menu.md#thợ-rèn)): trang bị 6 loại Bậc I–III, thêm Bậc IV cấp 151 cho cả 6 loại (project đặt), cánh, Băng Kiếm (theo CR1 03/12): [craft.md](craft.md). **Đổi hệ** (nhóm Trang bị)
và **Ghép Nhẫn Luyện Ngục** (nhóm Chế tạo) là việc của Pháp sư (gói 116, 117, `crates/core/src/smith/pair.rs`), mục dưới. **Linh thú** (Khai Linh,
Tẩy Linh, Phóng sinh; gói 118, `crates/core/src/smith/spirit.rs`), ở [Linh thú](#linh-thú). **Tẩy cánh, cải trang**
(gói 124, `crates/core/src/smith/wash.rs`), ở [Tẩy cánh, cải trang](#tẩy-cánh-cải-trang).

Cả hai mở cửa sổ ô của game gốc (`s2c/99`, như Chế tạo trang bị, nút "Kết hợp") [Đo CR1: tiêu đề, lời lúc trống, n = 2]; Đổi hệ
có 3 ô từ 11/12 (project đặt, xem dưới).
CR1 **chưa làm thật lần nào**, nên ngoài lời cửa sổ mọi luật dưới đây là **project đặt** (người dùng đồng ý 04/12), chờ đo để
thay. Client hỏi giá với 0 ô ngay khi mở Đổi hệ, Ghép Nhẫn và Luyện đá để lấy lời lúc trống theo số đang chạy (admin sửa được); lời viết
sẵn ở client không ghi tỉ lệ hay số Linh Châu. Gói `u8 việc, u8 n, n × u8 ô` (1–2 ô túi khác nhau, Đổi hệ 1–3); server tự nhận món nào là gì. Hỏi giá khi chưa đủ món trả lời nhắc
hay lý do, không sẵn sàng.

### Đổi hệ trang bị

Lời lúc trống [Đo CR1]: "Đổi hệ: 1 trang bị và Linh Châu\nBậc 1, 21: 1 viên · bậc 51: 3 viên · bậc 101: 10 viên".
Server dựng dòng hai từ `reelement` và các bậc trong `[[gear.kinds]]` (nay "bậc 101, 151: 10 viên").

| Luật | Server |
|---|---|
| Món | 1 trang bị trong túi như Nâng cấp (không cánh, thú cưng) và **không phải món chỉ số cố định** (`fixed`: nhẫn Luyện Ngục…; Băng Kiếm đổi hệ được): "Vật phẩm không phù hợp" (project đặt) |
| Linh Châu | 1–2 chồng Hỏa / Lôi / Thủy Linh Châu (18, 19, 20) **cùng loại**, để dùng chung chồng khoá và chồng không khoá (cửa sổ 3 ô, project đặt 11/12; trước đó 1 chồng); khác loại: "Linh Châu phải cùng loại (khoá và không khoá dùng chung được)". Số cần theo cấp mặc của món: dưới 51 là 1, 51–100 là 3, từ 101 là 10 [Đo CR1 lời]. Đếm tổng các chồng đã đặt (dòng "Lôi Linh Châu: có/cần" là tổng), lấy **chồng khoá trước** rồi mới tới chồng không khoá; thiếu: "Cần 3 Thủy Linh Châu (đang có 2)" |
| Hệ mới | Theo loại Linh Châu: Hỏa 1, Lôi 2, Thủy 4 (project đặt). Món đã là hệ đó: "Nhẫn Trơn +3 đã là hệ Hỏa" |
| Tỉ lệ, phí | 100%, không tốn Xu (lời cửa sổ không ghi tỉ lệ hay phí, các cửa sổ khác đều ghi; project đặt) |
| Giữ | Cấp +, phẩm chất, mã bốc chỉ số, độ bền; chỉ đổi hệ (project đặt). Món chế có chỉ số cố định theo hệ (Băng Kiếm từ 12/12, [craft.md](craft.md#công-thức)) đổi dòng theo hệ sang hệ mới, giữ dòng ngẫu nhiên (trừ dòng trùng chỉ số của hệ mới) |
| Khoá | Có lấy Linh Châu khoá thì món khoá giao dịch (khoá lấy trước, nên đặt chồng khoá là món khoá); món đã khoá vẫn khoá (project đặt, như "khoá dùng trước" của cánh). Lịch sử ghi từng chồng đã lấy |
| Lời | Chưa đặt trang bị: lời lúc trống; chỉ có trang bị: "Đổi hệ: Nhẫn Trơn +3 (hệ Hỏa)\nCần 1 Linh Châu"; đủ: "Đổi hệ: Nhẫn Trơn +3 (hệ Hỏa → Lôi)\nLôi Linh Châu: 5/1\nTỉ lệ thành công: 100%" (+ "Dùng Linh Châu khoá thì trang bị khoá giao dịch"); xong: "Đổi hệ thành công! Nhẫn Trơn +3 thành hệ Lôi" (project đặt) |

Linh Châu bán ở Cửa hàng [Kim] của Lái Buôn, 30 Kim, ô 493–495 như game gốc ([shops.md](shops.md)).

### Ghép Nhẫn Luyện Ngục

Lời lúc trống [Đo CR1]: "Ghép Nhẫn Luyện Ngục: 50% thành công, miễn phí\nNhẫn: 0/2\nĐặt 2 nhẫn cùng tầng còn nguyên độ bền,
ghép lên tầng kế tiếp\nThất bại mất 1 nhẫn (nhẫn khoá giao dịch mất trước)".

| Luật | Server |
|---|---|
| Món | 2 nhẫn Luyện Ngục cùng tầng (375 → 402 → 405 → 408), độ bền đầy [Đo CR1 lời]. Khác tầng: "Cần 2 nhẫn cùng tầng"; mòn: "Luyện Ngục Tầng 1 chưa còn nguyên độ bền"; món khác: "Vật phẩm không phù hợp" (lời project đặt) |
| Tầng cuối | Tầng 4 không ghép tiếp: "Luyện Ngục Tầng 4 là tầng cao nhất" (project đặt) |
| Tỉ lệ, phí | `ring_rate` (game gốc 50% [Đo CR1 lời], world.toml 70%), miễn phí |
| Thành công | Mất cả 2 nhẫn, nhận 1 nhẫn tầng kế **đầy độ bền**; khoá khi một trong hai nhẫn khoá (project đặt). "Ghép thành công! Nhận được Luyện Ngục Tầng 2" |
| Thất bại | Mất 1 nhẫn, **nhẫn khoá mất trước** [Đo CR1 lời], nhẫn kia còn. "Ghép thất bại, mất 1 Luyện Ngục Tầng 1" |
| Lời | Đặt 1 nhẫn: như lời lúc trống với "Nhẫn: 1/2"; đủ: "Nhẫn: 2/2" + "\nThành công: Luyện Ngục Tầng 2" (+ " (khoá giao dịch)") |

Server chưa bắt đeo nhẫn Luyện Ngục mới được vào Luyện Ngục (RQ2 ở docs/app/measure-todo.md).

### Ghép nhanh nhẫn Luyện Ngục (client)

Chủ game chọn 13/12: cửa sổ như **Ghép nhanh** của game gốc 1.2.1 (`com.g.s.sqa`, ghi chép REA
`captures/apk-1.2.1-vc11/notes/rings-chests-storage.md` §1, [16-upgrade](../../../docs/app/events/16-upgrade.md#chế-tạo-sau-cập-nhật-cr1-0312))
nhưng đủ 6 tầng, và **chỉ ở client** Unity (`Core/Smith/RingBatch.cs`, `RingQuickWindow`): server không đổi gì, **không có gói
1293** của game gốc. Client tự gửi lần lượt gói Ghép Nhẫn 2 ô thường (117, `việc` 1); mỗi lần server kiểm lại từ đầu như bấm tay
(cùng tầng, độ bền đầy, tầng cuối), tỉ lệ, nhẫn ra, nhẫn mất, log y như ghép tay. Không đổi kinh tế, chỉ đỡ bấm.

Như game gốc:
- Nút **Ghép nhanh** ở góc dưới phải bảng chữ của cửa sổ Ghép Nhẫn Luyện Ngục (màn dọc: bên phải lưới 2 ô, project đặt, để bảng chữ
  thấp không mất dòng). Lưới còn nhẫn: "Hãy bỏ hết nhẫn trong lưới trước
  khi dùng Ghép nhanh".
- Cửa sổ "Ghép nhanh": lời "Ghép liên tiếp 2 nhẫn cùng tầng lên tầng kế…", dải nhẫn (số nhẫn mỗi tầng, chạm để chọn tầng Từ), các
  hàng − / + "Từ:", "Lên:", "Số nhẫn muốn có:" (mặc định 1; 0 = tới khi hết nhẫn), "Giữ lại:" (mặc định 0: số nhẫn tầng Từ không
  đụng tới), hàng "Dùng nhẫn:" K.khóa / Khóa / Cả hai (mặc định Cả hai; chỉ hiện khi tầng Từ có cả nhẫn khoá lẫn không khoá), dòng ước
  tính, nút **Ghép** / **Đóng**.
- Chỉ đếm nhẫn **còn nguyên độ bền**. K.khóa chỉ dùng nhẫn không khoá, Khóa chỉ nhẫn khoá, Cả hai cả hai loại.
- Nút Ghép bật khi (nhẫn dùng được ở tầng Từ) − Giữ lại ≥ 2 và Lên > Từ. Bấm thì hỏi "Ghép Nhẫn LN1 lên LN3 (tối đa 2 nhẫn)? Mỗi lần
  50%, thất bại mất 1 nhẫn." (Số nhẫn muốn có = 0: "(ghép tới khi hết nhẫn)").
- Ước tính: một nhẫn tầng k + 1 tốn trung bình c = (1 + p) / p nhẫn tầng k; tính từ tầng Lên xuống, trừ nhẫn đang có ở các tầng giữa
  (không trừ tầng Từ, tầng Lên): "Ước tính: trung bình x nhẫn LN1 cho 1 nhẫn LN3" + "Mỗi lần ghép 50%, thất bại mất 1 nhẫn.". Muốn
  có 0: "Ước tính: mỗi nhẫn LN3 trung bình tốn c^(Lên − Từ) nhẫn LN1". Không tầng nào đủ 2 nhẫn: "Chưa có tầng nhẫn nào đủ 2 nhẫn
  còn nguyên độ bền để ghép.".
- Tóm tắt: "Ghép n lần: a thành công, b thất bại." + " Nhận 1 Nhẫn LN3, 5 Nhẫn LN2." (nhẫn ra mỗi tầng, tầng cao trước) hay " Không
  nhận được nhẫn nào." + " Mất 2 Nhẫn LN1." (nhẫn mất do thất bại).

Project đặt (game gốc làm ở server, client không biết luật của nó):
- **Mỗi lần** ghép một cặp ở **tầng cao nhất** t (Từ ≤ t < Lên) còn đủ 2 nhẫn dùng được (tầng Từ phải còn lại ít nhất Giữ lại chiếc),
  để nhẫn leo dần lên tầng Lên. Trong một tầng ghép **khoá + khoá** trước (như mô phỏng của game gốc: nhẫn khoá ghép trước), rồi
  **không khoá + không khoá**, cuối cùng mới một khoá một không, để nhẫn không khoá không bị ra nhẫn khoá khi tránh được.
- **Dừng** khi đã ra đủ Số nhẫn muốn có nhẫn tầng Lên ("Đã đủ 2 nhẫn LN3."), hết cặp ("Hết nhẫn để ghép."), bấm **Dừng** ("Đã
  dừng."), hay server từ chối (Notice) / mất kết nối ("Máy chủ không ghép tiếp, đã dừng."). Không có trần số lần (game gốc trần 200
  mỗi lần bấm ở server): đợt tự hết khi hết nhẫn.
- **Nhịp**: sau kết quả, chờ gói túi mới rồi đợi thêm **1 giây** (`SmithSpec.RingQuick.StepDelaySeconds`) mới gửi lần sau; cặp kế
  tiếp tính lại từ túi lúc gửi.
- **Dùng nhẫn** chốt lúc bấm Ghép: hàng "Dùng nhẫn:" đang ẩn thì là Cả hai; giữa đợt không đổi dù tầng Từ hết một loại nhẫn.
- **Tỉ lệ** của ước tính và hộp hỏi: lúc mở cửa sổ client hỏi giá (`việc` 0) với cặp nhẫn đầu tiên ghép được trong túi; báo giá của
  server mang `ring_rate`. Không có cặp nào (hay chưa có trả lời) thì dùng 50 (`SmithSpec.RingQuick.DefaultRate`, mặc định của
  `ring_rate`). Báo giá lúc trống không mang tỉ lệ (chỉ có trong chữ). Báo giá tỉ lệ 0 (lời từ chối, hay báo giá cũ của lần lấy nhẫn
  khỏi ô Ghép Nhẫn ngay trước khi mở) bị bỏ qua, vẫn chờ báo giá có tỉ lệ; chưa có tỉ lệ thật thì mỗi gói túi hỏi lại (lúc mở chưa có
  cặp, sau đó mới có), có rồi thì thôi hỏi.
- Mặc định Từ = tầng thấp nhất có đủ 2 nhẫn, Lên = Từ + 1; Số nhẫn muốn có và Giữ lại tối đa 99 (biên của game gốc chưa đọc).
- Mỗi ô túi là một nhẫn (nhẫn không chồng). Nhẫn chưa có độ bền ở client (gói Durability chưa tới) coi là nguyên; server vẫn kiểm.
- Đang chạy: nút Ghép thành **Dừng** (lần đang chờ vẫn xong rồi mới dừng, được đếm vào tóm tắt; nút Dừng khoá tới lúc đó, muốn thoát
  ngay thì Đóng), − / + và dải nhẫn khoá, dòng kết quả hiện "Đang ghép lần n..." + tóm tắt tới lúc đó. **Đóng** giữa chừng thì thôi
  gửi; các lần đã ghép giữ nguyên. Lần còn chờ lúc Đóng: kết quả (hay lời từ chối) tới trong 5 giây là của Ghép nhanh, cửa sổ Ghép
  Nhẫn bên dưới bỏ qua, không đưa nhẫn mới vào ô như người chơi tự ghép.
- **Chờ quá 10 giây** (`SmithSpec.RingQuick.ReplyTimeoutSeconds`, tính từ lúc gửi tới khi có cả kết quả lẫn gói túi; bản làm lại,
  13/12): rớt mạng làm client bỏ yêu cầu đang chờ mà không báo, nên đợt dừng như server từ chối, báo "Mất kết nối" và tóm tắt tới lần
  cuối có kết quả, nút Ghép bấm lại được. Kết quả tới muộn trong 5 giây sau đó vẫn là của Ghép nhanh, như lúc Đóng.

### Linh thú

Pháp sư → Linh thú & cánh ([menu](npc-menu.md#thợ-rèn)): **Khai Linh**, **Tẩy Linh**, **Phóng sinh** [Đo CR1: menu con].
CR1 chưa mở cửa sổ nào; client 1.2.0 (bản mới nhất trên Google Play, cập nhật 30/11; kiểm 04/12) không có chữ "Khai Linh",
"Tẩy Linh", "Phóng sinh", "linh thú" trong Java lẫn `libgdx-flashds.so`, nên cửa sổ do server gốc gửi và chỉ đọc được bằng bot.

Đã biết (04/12):
- **Đo từ ảnh bản 1.2.0 của người dùng** (ô chi tiết của 5 con thú, ba con +8):
  - Thú cưng có 2 dòng % mặc định theo loài, không tăng theo +N (Dơi +0 và +8 cùng 2% chí mạng, 1% cản đòn).
  - Thú lên tới +8. Mỗi cấp thêm **đúng 3%** vào một chỉ số ngẫu nhiên, trúng lại chỉ số cũ thì cộng dồn. Ba con +8 đều có dòng thêm cộng lại 24% = 8 × 3%: Dơi 3+9+6+3+3, Chồn 12+6+3+3, Dơi 3+6+6+6+3.
- **Đo trên Chợ trời CT1 (01/11):** cả 107 tin bán thú đều phẩm chất Thường.
- **Người dùng cho biết:**
  - Khai Linh Đan (30 Kim, ô 565) nâng thú +1, mất 1 viên mỗi lần, luôn thành công.
  - Tẩy Linh đưa thú về +0 bằng Tẩy Linh Phù.
  - Bộ chỉ số ngẫu nhiên: phòng thủ, sức tấn công, kinh nghiệm, sát thương đánh thường lên quái, sát thương kỹ năng lên quái, sinh lực, đánh xuyên giáp. Đánh xuyên giáp chỉ có ở Slime và Dơi.
- **Project đặt (04/12):**
  - Số ô và lời của ba cửa sổ.
  - Tỉ lệ bốc đều các chỉ số.
  - Phóng sinh trả gì.
- **Chủ game chọn (11/12):** thú không có phẩm chất. Mọi thú cộng cùng `spirit.step` % mỗi lần (mặc định 3% như bản gốc), không
  xét phẩm chất của món (trước 11/12 là 4 số theo Thường, Hiếm, Quý, Sử Thi: 3, 4, 5, 6; server còn đọc dạng 4 số đó và lấy số
  đầu, để bản sửa cũ đã lưu trên trang quản trị vẫn chạy).
- **Chủ game chọn (11/12), khác các con +8 đo được (tới 5 dòng):**
  - Mỗi thú **đúng 3 dòng Khai Linh**. Lần Khai Linh đầu bốc 3 chỉ số khác nhau (hai dòng 0%), mỗi lần +1 cộng % vào một trong 3 dòng.
  - **Trần mỗi dòng** `spirit.line_max` lần (mặc định 4 = 12%): dòng đủ thì các lần sau chỉ bốc trong các dòng còn chỗ (thú +8 tối đa kiểu 12% + 12% + 0%). Thú đập trước khi có trần mà một dòng vượt (Linh Điểu 24% sức tấn công) được **chia lại ngay khi đọc**: phần vượt dời sang dòng nhiều lần kế tiếp (bằng nhau thì dòng ra trước), giữ nguyên cấp + và tổng % (24% / 0% / 0% → 12% / 12% / 0%); thú thiếu dòng thì bốc thêm chỉ số với hạt giống là mã bốc (đọc lại luôn ra một kết quả). Mã bốc chỉ ghi lại khi Khai Linh hay Tẩy Linh lần sau; hiện, chỉ số nhân vật và lựa chọn Định Linh Phù đều theo cách chia lại (`spirit_rows`).
  - **Định Linh Phù** (719) đặt cùng Tẩy Linh Phù: người chơi chọn 1 dòng giữ lại, thú về cấp bằng số lần của dòng đó (giữ dòng 9% = +3), các dòng còn lại bị xoá. Giữ dòng tốn 1 Tẩy Linh Phù (nó chỉ xoá các dòng còn lại) + số Định Linh Phù bằng số lần của dòng (3% = 1 viên, 6% = 2, 9% = 3, 12% = 4); Tẩy Linh thường vẫn 1 Tẩy Linh Phù. Định Linh Phù không bán ở cửa hàng.

Gói `c2s/118` SmithSpirit có dạng `u8 việc (0 hỏi giá, 1 bắt đầu), u8 loại (0 Khai Linh, 1 Tẩy Linh, 2 Phóng sinh), u8 n, n × u8 ô`,
Tẩy Linh thêm `u8 dòng giữ lại` khi người chơi đã chọn (vị trí trong các lựa chọn server gửi). Server trả SmithQuote / SmithResult
với việc 6, 7, 8. SmithQuote của Tẩy Linh có Định Linh Phù mà chưa chọn dòng thêm `u8 m, m × str` các dòng chọn được ("9% sức tấn
công (về +3)", chỉ dòng đã trúng ít nhất một lần); gói không có lựa chọn thì không có phần này, nên client cũ (chỉ đặt được 1 vật
phẩm ở Tẩy Linh, không bao giờ nhận lựa chọn) vẫn đọc đúng.
- Ba cửa sổ dùng cửa sổ vài ô như Đổi hệ, nút ghi tên việc (game gốc "Kết hợp"): Khai Linh 2 ô, Tẩy Linh 3 ô (thú, Tẩy Linh Phù, Định Linh Phù), Phóng sinh 1 ô.
- Server tự nhận món nào là gì. Đặt hai món cùng vai thì trả lời nhắc.
- Thú cưng phải ở trong túi (cởi ra trước), như Thợ Rèn.
- Mọi việc 100%, không tốn Xu.
- Client hiện lời "xong" của server trong ô lời của cửa sổ (chữ xanh), để người chơi thấy chỉ số vừa thêm. Đổi hệ và Ghép nhẫn hiện "Kết hợp thành công" chung như bản gốc; server không gửi lời thì cũng dùng câu đó.

**Dòng mặc định** (`data/world.toml`, trường % của `equip`, [items.md](items.md#thú-cưng)):

| Thú | Dòng mặc định |
|---|---|
| Slime | 3% sinh lực, 2% hấp thu sát thương |
| Chồn nhỏ | 2% sức tấn công, 1% đánh xuyên giáp |
| Dơi nhỏ | 2% chí mạng, 1% cản đòn |

**Client:** không viết sẵn số của luật; mã món (717, 718, 719) chỉ để lọc bảng chọn (dưới). Mở cửa sổ (và khi bỏ hết món) client gửi gói 118 việc 0 với 0 ô, server trả
SmithQuote mang lời lúc trống theo `smith.spirit` đang chạy; sai món thì lần hỏi giá trả "Vật phẩm không phù hợp".
Bảng chọn chỉ hiện món của việc đang mở (chủ game, 21/12): Khai Linh có thú cưng và Khai Linh Đan; Tẩy Linh có thú cưng, Tẩy Linh
Phù và Định Linh Phù; Phóng sinh chỉ có thú cưng. Admin đổi `pill`, `wash`, `keep` sang món khác thì phải sửa cả `SmithSpec` rồi ra bản game.
Khai Linh thành công thì thú và chồng Khai Linh Đan ở lại cửa sổ (project đặt, 05/12): bấm Khai Linh tiếp mà không phải đặt lại.
Client hỏi giá ngay sau kết quả; còn nâng được thì giữ lời "thành công", đủ cấp hay thiếu đan thì thêm lời của server bên dưới. Hết đan
(ô túi trống) thì đan tự ra khỏi cửa sổ (`SmithBench.SyncPlaced`). Tẩy Linh, Phóng sinh vẫn xoá cửa sổ sau kết quả.
Tẩy Linh nhận 2 chồng vật phẩm khác mã (Tẩy Linh Phù, Định Linh Phù; server nhận món nào là gì). Lần hỏi giá có lựa chọn thì cửa sổ tự mở
hộp "Chọn dòng Khai Linh giữ lại" (mỗi dòng một nút, "Hủy"); chọn xong hỏi giá lại kèm dòng, đóng hộp thì bấm Tẩy Linh để mở lại. Đổi
món trong cửa sổ thì phải chọn lại.

**Lưu trữ các lần Khai Linh:**
- Các dòng nằm trong mã bốc (`roll`) của thú (`spirit_slots`). Mã kiểu 3 dòng (từ 11/12): 4 bit cao là `0xF`, bit 0–11 là 3 ô vị trí trong `spirit.pool` + 1 (0 là trống), bit 12–23 là số lần trúng của từng ô.
- Mã cũ (thú Khai Linh trước 11/12): 8 lần × 4 bit nối nhau, lần 1 ở bit thấp, mỗi ô là vị trí + 1. Server vẫn đọc (mỗi vị trí một dòng, có thể hơn 3 dòng) tới lần Khai Linh kế tiếp; lần đó còn 3 dòng nhiều lần nhất, số lần của các dòng bỏ đi cộng vào dòng nhiều nhất (giữ nguyên cấp + và tổng %), vượt trần thì chia lại như trên. Mã cũ có dòng vượt trần thì gộp 3 dòng và chia lại ngay khi đọc. Tẩy Linh có Định Linh Phù chọn được mọi dòng của mã cũ. `spirit.pool` tối đa 14 dòng để mã cũ không bao giờ có `0xF` ở 4 bit cao.
- `plus` của món là tổng số lần Khai Linh (hiện "+N" ở tên). Cấp khi Khai Linh, Tẩy Linh, Phóng sinh đọc từ mã bốc, nên admin không cho thú kèm + (cho thú +0 rồi Khai Linh).
- Thú cưng không bốc chỉ số: `[[gear.kinds]]` không được có ô `pet`, server kiểm.
- Dòng đi theo thú khi mặc, bán, gửi thư mà không cần cột mới.
- Số % tính lại lúc đọc: số lần trúng × `spirit.step` mỗi chỉ số một dòng; dòng đã bốc mà chưa trúng lần nào (0%) không hiện trong thông tin món (vẫn nằm trong mã bốc, vẫn là một trong 3 dòng). Đổi thứ tự hay xoá dòng của `spirit.pool` thì dòng của mọi thú đã Khai Linh đổi theo: lần trúng trỏ ra ngoài bộ chỉ số bị bỏ (cấp vẫn tính), và `pets` không được kiểm lại (Chồn có thể hiện Đánh xuyên giáp). Chỉ thêm dòng vào cuối khi đã có thú Khai Linh.
- Các dòng cộng vào chỉ số nhân vật như dòng của trang bị ([battle.md](battle.md#chỉ-số-của-thú-cưng)), nhưng thú không có thưởng "Đúng hệ nhân vật" (project đặt): số % tính đúng như hiện trên món.

| Việc | Luật |
|---|---|
| Khai Linh | 1 thú + chồng Khai Linh Đan. Tốn `spirit.cost` (1) viên, thú +1 (tối đa `spirit.max_level` +8). Thú chưa đủ 3 dòng thì bốc thêm chỉ số khác các dòng đang có, theo `weight` trong các dòng `spirit.pool` thú đó ra được (`pets` rỗng: mọi thú), dòng mới 0%; rồi cộng `spirit.step` % (3) vào một trong các dòng chưa đủ `spirit.line_max` lần, theo `weight`. Khai Linh Đan khoá thì thú khoá giao dịch. Lời: "Khai Linh: Thú cưng Dơi nhỏ +2\n+2 → +3: thêm 3% một chỉ số ngẫu nhiên\nKhai Linh Đan: 5/1\nTỉ lệ thành công: 100%"; xong "Khai Linh thành công! Thú cưng Dơi nhỏ +3: thêm 3% phòng thủ"; đủ cấp "Thú cưng Dơi nhỏ +8 đã đạt cấp tối đa (+8)"; thiếu "Cần 1 Khai Linh Đan (đang có 0)" |
| Tẩy Linh | 1 thú + 1 Tẩy Linh Phù. Tốn 1 Tẩy Linh Phù, thú **về +0**, xoá hết các lần Khai Linh (còn 2 dòng mặc định). Tẩy Linh Phù khoá thì thú khoá. Lời: "Tẩy Linh: Thú cưng Slime +3\nVề +0, xoá 3 lần Khai Linh\nTẩy Linh Phù: 3/1\nTỉ lệ thành công: 100%"; xong "Tẩy Linh thành công! Thú cưng Slime về +0"; thú +0 "Thú cưng Slime chưa Khai Linh lần nào" |
| Tẩy Linh + Định Linh Phù | Thêm 1 chồng Định Linh Phù (`spirit.keep`, 719). Chưa chọn dòng: "Tẩy Linh: Thú cưng Slime +5\nChọn dòng Khai Linh giữ lại bằng Định Linh Phù" + các lựa chọn, không sẵn sàng; bắt đầu khi chưa chọn bị từ chối bằng câu đó. Đã chọn: tốn 1 Tẩy Linh Phù + N Định Linh Phù (N = số lần của dòng giữ, giữ 9% = 3 viên), thú còn đúng dòng đó, cấp + bằng số lần của dòng; Tẩy Linh Phù hay Định Linh Phù khoá thì thú khoá. Lời: "Tẩy Linh: Thú cưng Slime +5\nGiữ 9% sức tấn công, về +3, xoá các dòng còn lại\nTẩy Linh Phù: 4/1\nĐịnh Linh Phù: 3/3\nTỉ lệ thành công: 100%"; thiếu Định Linh Phù thì thêm "Cần 3 Định Linh Phù (đang có 2)", không sẵn sàng; xong "Tẩy Linh thành công! Thú cưng Slime +3 giữ 9% sức tấn công". Lần Khai Linh sau bốc thêm 2 chỉ số cho đủ 3 dòng. Không đặt Định Linh Phù thì byte chọn dòng bị bỏ qua |
| Phóng sinh | 1 thú. Thú mất hẳn, trả lại `spirit.release_refund` (1) Khai Linh Đan mỗi cấp +, khoá như thú (project đặt). Lời: "Phóng sinh: Thú cưng Slime +2\nThú cưng sẽ mất hẳn\nNhận lại: 2 Khai Linh Đan" (hay "Không nhận lại gì"); xong "Đã phóng sinh Thú cưng Slime +2" |

Bộ chỉ số mặc định (`spirit.pool`, mỗi dòng trọng số 1):
- % phòng thủ, % sức tấn công, % kinh nghiệm, % sát thương đánh thường lên quái, % sát thương kỹ năng lên quái, % sinh lực.
- % đánh xuyên giáp (`pets = [423, 425]`).

Khai Linh Đan bán 30 Kim, Tẩy Linh Phù 50 Kim ở Cửa hàng [Kim], đúng ô và giá đo (ô 565, 566;
[shops.md](shops.md#giá-open-beta)).

Còn mở:
- Cửa sổ thật (tiêu đề, số ô, lời) [TB11].
- Tỉ lệ ra của từng chỉ số. Trong 24 lần cộng của ba con +8: kinh nghiệm và sát thương đánh thường mỗi cái 6 lần, phòng thủ 5, sinh lực 3, sức tấn công 2, sát thương kỹ năng 2, xuyên giáp 0.
- Slime 3% / 2% so với Dơi, Chồn 2% / 1%: mỗi loài một mức hay dòng mặc định bốc ngẫu nhiên.
- Phóng sinh trả gì, Định Linh Phù dùng làm gì.
- 4 thú chưa có hình (627–630).

<a id="tẩy-cánh-cải-trang"></a>

### Tẩy cánh, cải trang

Project đặt (chủ game, 21/12), game gốc không có. Pháp sư → Linh thú & cánh → **Tẩy cánh, cải trang**: cửa sổ 2 ô như Đổi hệ, nút "Tẩy".

| Món | Phù | Mặc định |
|---|---|---|
| Cánh | Tẩy Vũ Phù (831) | 1 mỗi lần |
| Cải trang | Tẩy Diện Phù (832) | 1 mỗi lần |

- Luôn thành công, không tốn Xu. Mọi dòng chỉ số bốc lại (loại dòng và số gốc), kể cả số có thể thấp hơn trước. Không giữ lại dòng nào.
- **Giữ nguyên cấp +**, khoá, hạn dùng, phẩm chất, độ bền. Khác Tẩy Linh: thú về +0 vì cấp + của thú chính là các dòng Khai Linh.
- Phần cộng của cấp + tính trên các dòng mới, vì chỉ số luôn tính từ mã bốc (`roll`) và cấp + lúc đọc:
  - Cải trang: mỗi cấp thêm `[gear.costume] plus_percent` % số gốc mới.
  - Cánh: đủ số lần cộng `[gear.wing] step` của cấp đó, chia lại ngẫu nhiên vào các dòng mới. Tổng có thể cao hay thấp hơn trước.
- Phù khoá thì món thành khoá giao dịch (cửa sổ báo trước). Món trong túi hay đang mặc ([Đồ đang mặc](#đồ-đang-mặc)).
- Từ chối: đặt phù của loại kia, thiếu phù, món không phải cánh hay cải trang, cải trang đã hết hạn, món không có dòng nào để bốc.
- Hỏi giá ghi các dòng đang có, để người chơi biết mình sắp mất gì. Bản xem trước là món mã 0 (không có dòng) vì dòng mới chỉ biết sau khi tẩy.
- Tẩy xong món và phù ở lại cửa sổ để tẩy tiếp, câu kết quả ghi các dòng mới. Client chặn bấm trong 1 giây sau mỗi kết quả
  (`SmithSpec.GearWashRestSeconds`), để bấm đúp không tẩy mất kết quả vừa ra.
- Nằm trong các việc bị chặn khi [khoá rương đồ](pin-lock.md). Lịch sử "Đập, mở" ghi loại `gear_wash` kèm mã bốc cũ của món.
- Phù bán ở Cửa hàng [Kim] của Lái Buôn, 10 Kim, khoá ([shops.md](shops.md)). Phù và số phù mỗi lần admin sửa ở Pháp sư › Tẩy chỉ số
  (`gear_wash`); hai loại dùng chung một phù cũng được.
- Bảng chọn chỉ hiện cánh, cải trang còn hạn (cả món đang mặc, từ 29/12) và hai phù 831, 832 (chủ game, 21/12). Admin đổi sang món phù khác thì phải sửa cả
  `SmithSpec` (`WingWashCharm`, `CostumeWashCharm`) rồi ra bản game, không thì bảng chọn không hiện phù mới.
- Client cũ thấy dòng menu này (menu do server gửi) nhưng không có cửa sổ, bấm vào thì server trả lời "chưa mở".

## Bảo thạch

Project đặt (chủ game duyệt 25/12), game gốc không có. Luật đã chốt: [bao-thach-plan.md](../../../docs/remake/bao-thach-plan.md), cách làm và số mặc định: [bao-thach-impl.md](../../../docs/remake/bao-thach-impl.md). Code: `crates/core/src/smith/gem.rs` (test `smith/gem/tests.rs`), dữ liệu món `crates/core/src/model/gems.rs`, chỉ số `gear::item_lines`. Pháp sư → **Bảo thạch** → Đục lỗ, Khảm bảo thạch, Gỡ bảo thạch, Chế Tạo Bảo Thạch, Dung hợp bảo thạch; **Nâng sao** nằm ở Pháp sư → Nâng cấp, sau Nâng cấp [Cẩn thận] (chủ game 27/12, cho đồng bộ với Nâng cấp); mọi việc làm ở Pháp sư, phải đứng gần.

- **Dữ liệu trên món**: `Gems { holes 0–6, stars 0–10, sockets [u8; 6] }`, mỗi lỗ `loại << 4 | cấp` (0 trống). Có ở túi, đồ đang mặc, kho, thư, chợ, nhật ký. Đá rời là vật phẩm 900–909 (loại 1..10: Cường Lực, Thân Pháp, Nội Lực, Thể Lực, Tấn Công, Phòng Thủ, Sinh Lực, Chí Mạng, Né Tránh, Chính Xác), cấp nằm ở `plus`; chồng theo loại + cấp + khoá. Nguồn ngoài (shop, mốc nạp, quái, quà) trao đá cấp 0 thì thành cấp 1 (`items::add_grants`). 910 Búa Đục Lỗ, 911 Búa Đục Lỗ Đặc Biệt, 912 Đá Tăng Sao; cả 13 món chồng 999, không bán NPC như Kim Thạch.
- **Món nhận**: 6 ô trang bị và cánh, mọi cấp (kể cả cấp 1). Thú cưng, cải trang: "Vật phẩm không phù hợp".
- **Đục lỗ** (việc 11): lỗ kế tiếp = holes + 1. Lỗ 1–5 tốn 1–5 Búa Đục Lỗ, lỗ 6 tốn 1 Búa Đặc Biệt, kèm Xu (`holes`). Búa chỉ lấy từ các ô người chơi đặt, như game gốc: chưa đặt ô nào thì báo giá chưa sẵn sàng, ghi "Đặt N … vào ô để bắt đầu" (không tự lấy trong túi; trước 27/12 có lấy, bản game đã ra vẫn bấm được nên phải chặn ở server); đặt thiếu thì "Cần N … (đang có …)".
- **Nâng sao** (việc 12): Đá Tăng Sao (chỉ lấy từ các ô đặt, như Đục lỗ) và Xu theo sao (`stars`), mỗi sao +`pct` % (mặc định 1, 10 sao = +10%, không thêm 10% ở sao 10).
- **Khảm** (việc 13): viên đá vào **lỗ trống đầu tiên**, tốn Xu theo cấp đá (`inlay_fee`). Cho khảm trùng loại (`allow_same_kind`, tắt được ở admin).
- **Tháo** (việc 14): tốn Kim theo cấp đá (`unsocket_kim`; đá cao hơn `max_level` sau khi admin hạ cấp: giá dòng cuối). Viên tháo ra **luôn khoá**. App gọi là **Gỡ bảo thạch**, cửa sổ riêng từ 27/12 (chủ game: tách khỏi Khảm): đặt trang bị đã khảm (chọn sẵn viên đầu), chạm viên muốn gỡ, server báo giá như các việc khác, bấm Gỡ thì hỏi lại số Kim rồi gửi; gỡ xong không tự chọn viên kế tiếp. Tab Khảm chỉ còn khảm, chạm viên đã khảm chỉ xem. Menu thêm dòng "Gỡ bảo thạch" sau "Khảm bảo thạch" (world.toml); bản game cũ bấm dòng này thì server trả "chưa mở", Tháo vẫn ở tab Khảm như cũ.
- **Chế Tạo Bảo Thạch** (việc 15): cấp 1–`max_level`, tốn Huyết Thạch (10) + Kim Thạch (9) mỗi loại 1, 4, 16, 64, 256, 1024 và Xu (`craft`); ra 1 viên ngẫu nhiên theo `craft_weights` (mặc định đều). Không bật "dùng khoá" thì chỉ lấy nguyên liệu không khoá; bật thì lấy khoá trước, có nguyên liệu khoá thì đá ra khoá. Báo giá không có món xem trước (chưa biết loại).
- **Dung hợp** (việc 16): 2–4 viên cùng loại, cùng cấp, dưới cấp tối đa; tỉ lệ `fuse_rates` 50 / 75 / 100%, miễn phí; thành công 1 viên cấp kế, thất bại còn 1 viên cùng cấp. Có viên khoá thì viên ra khoá. Bốc `số ngẫu nhiên % 100 < tỉ lệ`.
- **Khoá**: đục lỗ, khảm, nâng sao xong món bị khoá giao dịch (báo giá ghi trước khi món đang chưa khoá).
- **Chỉ số** (`gear::item_lines`): dòng của món (gốc + +N), cộng chỉ số đá vào dòng cùng chỉ số (không có thì thêm dòng), rồi cả dòng × (100 + % sao) / 100, làm tròn xuống. Phần đá + sao nằm ở `Line::gem`. Mọi chỗ (bản ghi món, ItemDetail cột cường hoá, tổng chỉ số nhân vật, admin) dùng hàm này. Kích hệ tính sau, không nhân sao. Thưởng "Đúng hệ" tính trên gốc + +N (`gear::lines`): không cộng đá, không nhân sao.
- **Hiện ở app** (27/12): bản ghi món chỉ có tổng mỗi dòng. Bảng chi tiết món ghi tổng rồi "(của món +đá +sao)" chỉ bằng chữ màu, không icon: của món (gốc + phần đập) xám, đá xanh lá, sao cam; mỗi số kèm "%" khi chỉ số là % (chí mạng, né tránh, chính xác); món gốc không có chỉ số đó thì bỏ phần của món ("+ 1% chí mạng (+1%)"); dòng không có đá và sao thì chỉ ghi tổng. App tính ngược phần của món nhỏ nhất cho ra đúng tổng, từ đá trong lỗ (chỉ số theo GemRules) và % sao (GemStars s2c 115, gửi ngay sau GemRules; server chưa gửi thì mỗi sao 1%). Chạm viên đá: "tên cấp N: + chỉ số"; chạm sao: "N sao: +P% mọi chỉ số của món".
- **Chuyển hoá**: lỗ, đá, sao đi cùng +N sang đích (nguồn về `Gems::NONE`). Nguồn +0 bị từ chối như cũ; đích đã có lỗ hay sao bị từ chối ("Trang bị đích đã đục lỗ hoặc nâng sao…"). Trần của bùa chỉ xét +N.
- **Tách đá, Đổi hệ, Tẩy cánh** không động tới đá. **Bán NPC, vứt, làm nguyên liệu**: cho làm, đá mất theo món (app cảnh báo); `items::remove` lấy món có đá sau cùng.
- **Túi đầy**: tháo, chế, dung hợp kiểm chỗ trước khi trừ tiền ("Rương đồ không đủ ô trống").
- **Nhật ký**: `drill`, `star_up`, `inlay`, `unsocket`, `gem_craft`, `gem_fuse`; `item_gems` của action_log / item_log giữ đá của món (Khôi phục trả cả đá).
- **Gói**: SmithGem c2s 125, GemRules s2c 113 (lúc vào game, khi admin lưu `smith`) rồi GemStars s2c 115, SmithQuote việc 11–16 có `u8 0, u16 lần hỏi, u8 n × {u32 mã, u8 cấp, u32 số} nguyên liệu`; làm thì SmithGem gửi kèm giá đã thấy (phí, Kim, tỉ lệ, danh sách nguyên liệu, so từng dòng), server từ chối khi giá đã đổi (admin vừa sửa số mà app chưa nhận GemRules mới), đuôi đá trong mọi bản ghi món (README, [items.md](items.md#chỉ-số-trong-bản-ghi-món)). Nằm trong các việc bị chặn khi [khoá rương đồ](pin-lock.md).
- **Shop Kim** (Lái Buôn, Cửa hàng [Kim]): 910 = 5 Kim, 911 = 100 Kim, 912 = 10 Kim, khoá (`lock_rate` 10000). Bảo thạch không bán thẳng.

## Dữ liệu

`[smith] npc` (0: không có Pháp sư). Mọi số khác của Nâng cấp, Luyện đá, Tách đá có mặc định trong code (`SmithRules::default`, `core/src/smith/config.rs`) đúng các bảng trên; từ 04/12 world.toml chép đủ các số đó (sinh bằng `tools/smith-to-toml.py` từ `SmithRules::default()`, nằm giữa hai dòng đánh dấu, đừng sửa tay; test `the_world_smith_table_equals_the_code_defaults` báo khi lệch). Số trong world.toml là mặc định, admin sửa được: quản trị viên sửa cả bảng lúc chạy (khoá cấu hình `smith`, màn **Pháp sư**, [admin.md](admin.md#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)), Xuất TOML ra đủ các trường để chép vào world.toml:

| Trường | Mặc định | Ý nghĩa |
|---|---|---|
| `steps` | 20 dòng `{need, typed, need_armor, need_weapon, need_wing?, cap, fee_ring, fee_armor, fee_weapon, fee_wing?, kim}` | dòng N là lần nâng +N→+N+1: R, có nhân theo loại món không, R riêng của áo/nón/giày và vũ khí (0: theo `need`/`typed`), R riêng của cánh (0 hay không có: như áo), trần %, phí Xu của nhẫn/dây chuyền, áo/nón/giày, vũ khí, cánh (0 hay không có: như áo), Kim của Cẩn thận. `need_wing`, `fee_wing` bằng 0 thì không ghi ra nên bản đã lưu và dấu mặc định không đổi. Cải trang (16/12): `need_costume`, `fee_costume` cùng kiểu, 0 hay không có là như cánh |
| `typed_weapon`, `typed_armor` | `[11, 4]`, `[16, 25]` | R của vũ khí, áo/nón/giày ở dòng `typed` = R × tử / mẫu |
| `careful` | `[3, 2]` | Cẩn thận nhân tỉ lệ (tối đa 100%) |
| `upgrade_stones` | 18 | số viên đá tối đa mỗi lần nâng (1–18: ô đá của client) |
| `fuse_min`, `fuse_max`, `fuse_min_rate` | 2, 24, 40 | số viên mỗi lần luyện; tỉ lệ phải trên bấy nhiêu %. Câu từ chối ("Cần chọn đá số lượng 2 đến 24", "Tỉ lệ trên 40% mới…") theo số đang chạy |
| `plus_cap` | `≤20 → +4, ≤50 → +8, ≤100 → +12, ≤150 → +16, còn lại +20` | cấp + tối đa theo cấp mặc của món (cả Chuyển hoá) |
| `weapon_plus_cap` | `≤20 → +4, ≤50 → +8, ≤100 → +12, ≤150 → +16, còn lại +20` | trần riêng của vũ khí, mặc định như `plus_cap`; trống thì theo `plus_cap` |
| `split` | `ring`, `armor`, `weapon` 7 số; `wing` (không có hay trống: như `armor`), `costume` (không có hay trống: như `wing`) | giá trị Tách đá +1 … +7; quá bảng mỗi cấp cộng ⌈R/2⌉ (cánh theo R của cánh) |
| `reelement` | `[{min_level 0, stones 1}, {51, 3}, {101, 10}]` | Đổi hệ: số Linh Châu theo cấp mặc của món (dòng cuối có `min_level` ≤ cấp) |
| `linh_chau` | `[{item 18, element 1}, {19, 2}, {20, 4}]` | Linh Châu và hệ đổi ra |
| `charm_steps` | 7 dòng `{from, to, open true, rates [40, 60, 80, 100], fee 0, keep 1, fee_currency?, lock_rate?}` | [Ghép bùa](#ghép-bùa): bùa đặt, bùa ra, đang mở, % khi đặt 2 / 3 / 4… bùa (1–19 số), phí, số bùa trả lại khi thất bại, loại tiền của phí (0 Xu, 2 Kim; không có: Xu), phần vạn bùa ra khoá (không có: theo bùa đặt vào). Bản admin đã lưu không có trường này thì dùng mặc định |
| `ring_tiers`, `ring_rate` | `[375, 402, 405, 408]`, 50 (world.toml thêm 748, 749 Tầng 5, 6 từ 12/12, [luyen-nguc](luyen-nguc.md#tầng-5-6)) | Ghép Nhẫn Luyện Ngục: các tầng theo thứ tự, % thành công |
| `spirit` | `{pill 717, wash 718, keep 719, cost 1, max_level 8, line_max 4, step 3, pool …, release_refund 1}` | Linh thú: Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù; số Khai Linh Đan mỗi lần; cấp + tối đa (1–8); số lần tối đa mỗi dòng (admin "Tối đa mỗi dòng"); % mỗi lần Khai Linh (mọi thú như nhau); bộ chỉ số `{stat, weight, pets}` (tối đa 15 dòng; `pets` rỗng là mọi thú); Phóng sinh trả bấy nhiêu Khai Linh Đan mỗi cấp + ([Linh thú](#linh-thú)) |
| `gear_wash` | `{wing {item 831, cost 1}, costume {item 832, cost 1}}` | Tẩy cánh, cải trang: phù và số phù mỗi lần của từng loại; bản admin lưu trước khi có trường này lấy mặc định ([Tẩy cánh, cải trang](#tẩy-cánh-cải-trang)) |
| `gem` | `[smith.gem]` của world.toml (không có: mặc định trong code, `GemRules::default`) | [Bảo thạch](#bảo-thạch): `max_level` 6 (1–15), `allow_same_kind`, `stats` 10 dòng × `max_level` số, `craft` `{blood, gold, fee}` theo cấp, `craft_weights` 10 số, `holes` 1–6 dòng `{item, count, fee}` (count 1–12: app có 12 ô búa và phải đặt vào ô), `inlay_fee`, `unsocket_kim` theo cấp, `stars` 1–10 dòng `{count, fee, pct}` (count 1–12 như búa), `fuse_rates` 3 số, `items {gem_first, hammer, hammer_top, star_stone, blood, gold}`. Bản admin lưu trước khi có trường này lấy `[smith.gem]` của world.toml (`tuning::Patch::put`) |

Kiểm lúc khởi động và khi sửa: đúng 20 dòng `steps`, `need` ≥ 1, trần 1–100% và không tăng theo cấp +, phí tối đa 10⁹, tử/mẫu 1–1000 và Cẩn thận không giảm tỉ lệ, `upgrade_stones` 1–18, `2 ≤ fuse_min ≤ fuse_max ≤ 24` (ô đá của client), `plus_cap`, `weapon_plus_cap` tăng dần và tối đa +20 (cánh, cải trang dừng ở +16), bảng tách đá không giảm, `reelement` dòng đầu `min_level` ≤ 1 và tăng dần với 1–999 viên, `linh_chau` hệ 1/2/4 không trùng món hay hệ, `ring_tiers` 0 hay từ 2 tầng không trùng (tầng của `[luyen_nguc].floors` không vượt số tầng này, [luyen-nguc.md](luyen-nguc.md)), `ring_rate` 1–100, `charm_steps` mỗi bùa một dòng, hai đầu cùng loại và cấp tăng, `rates` 1–19 số, % 1–100 không giảm theo số bùa, `keep` không quá số dòng `rates`, `lock_rate` tối đa 10 000, `fee_currency` 0–2, `gear_wash` 1–99 phù mỗi lần và phù có trong bảng món, không phải trang bị, `spirit.cost` 1–999, `spirit.max_level` 1–8, `spirit.line_max` ≥ 1 với 3 × `line_max` ≥ `max_level` và mọi thú đủ chỗ (số chỉ số thú ra được, tối đa 3, × `line_max` ≥ `max_level`), `spirit.step` 1–100, `spirit.pool` 1–15 dòng với trọng số > 0 và `pets` là thú cưng, thú nào cũng có ít nhất 1 dòng ra được, `spirit.release_refund` 0–99, hai món của `spirit` khác nhau và có thật (không phải trang bị), `[[gear.kinds]]` không có ô `pet`; khi có Pháp sư thì Linh Châu phải có thật (không phải trang bị) và các tầng phải là nhẫn. Cảnh báo (không chặn, `smith::split_warnings`) khi bản sửa làm Tách đá ở +p trả nhiều đá hơn số đá trung bình ít nhất để đập từ +0 lên +p (mỗi lần nâng R × mẫu / tử của `careful`, tức là dùng Cẩn thận; chưa tính lùi cấp), và so với mặc định thì lãi đá nhiều hơn, hay tổng phí Xu, Kim Cẩn thận tới +p thấp hơn: người chơi đập rồi tách sẽ sinh đá dễ hơn game gốc. Số mặc định vốn đã lãi đá ở vài cấp (vũ khí +1…+6, nhẫn, dây chuyền +4…+6 khi dùng Cẩn thận), bù bằng phí, Kim và món bị mất, nên chỉ so với mặc định. Chỉ xét cấp + đạt được theo `plus_cap`. Client Online hỏi giá server (`c2s/110` việc 0), nên số mới hiện ngay ở lần hỏi giá sau; giữa hỏi giá và Bắt đầu mà số đổi thì Bắt đầu tính theo số mới. Vật phẩm có `charm` hay `transmute` (0..=16) không đi cùng `equip`, `use`, `stone`, và không vừa là bùa vừa là Chuyển hoá; server kiểm lúc khởi động.

## Số đo open beta (log app 02–27/11)

Từ log của app desktop (`cllt.db`, 1.010 lần nâng của 16 nick, 2.580 lần luyện) [Đo]. **Đã áp dụng** (30/11): phí nâng cấp theo loại món (bảng trên). Chưa áp dụng: tỉ lệ thật thấp hơn tỉ lệ hiện trên cửa sổ ở +2→+3 và +5→+6 (server giữ tỉ lệ hiện = tỉ lệ thật, project đặt).

- **Phí nâng cấp từ 21/11** chỉ theo loại món (món cấp 21, 51, 101 cùng phí), cho +0→+1 tới +5→+6: Nhẫn, Dây chuyền 10 / 23 / 83 / 395 / 500 / 800; Nón, Áo, Giày 8 / 18 / 50 / 210 / 290 / 405; Vũ khí 30 / 70 / 205 / 975 / 1.350 / 2.100. (Log 02/11 vẫn ra phí alpha 121, 356, 820.)
- **Tỉ lệ thật khi đủ đá tới trần**: +0→+1 80,2% (n 96, trần hiện 80%), +1→+2 74,1% (112, 75%), +2→+3 **61,5%** (130, 70%), +3→+4 59,6% (109, 65%), +4→+5 60,9% (266, 60%), +5→+6 **43,6%** (188, 55%; z ≈ −3). Tỉ lệ hiện trên cửa sổ có thể cao hơn tỉ lệ thật ở +2→+3 và +5→+6.
- **Thất bại**: +5→+6 lùi về +4 (106/106); dưới đó giữ cấp, mất đá.
- **Luyện đá**: phí ⌈0,4 × 4^(T−1)⌉ đúng tới Đá cấp 10; đủ 4 viên cùng cấp luôn thành công (2.559/2.559); Đá 8 ở tỉ lệ 60%: thành công 13/20.
- **Chế tạo Bậc I** (02/11, 29/29 thành công): Nón 24 Da + 24 Linh Thạch Bậc 1 + 2.400 Xu; Áo Da + Gỗ; Vũ khí Quặng + Gỗ; món ra là một trang bị cấp 21 ngẫu nhiên của ô đó.
