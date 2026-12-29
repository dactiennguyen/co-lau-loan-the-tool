# Vật phẩm, túi đồ, tiền, trang bị, độ bền

Thay cho các mục của `README.md`: đoạn **Túi đồ** của mục Luật, **Vật phẩm, trang bị, chỉ số, cửa hàng** (trừ cửa
hàng), **Tiền và thuộc tính của món**, **Vật phẩm thật của game gốc**, **x2 EXP**, **Độ bền**, Vứt bỏ, Sắp xếp. Code:
`crates/core/src/items/`, `inventory/`, `wallet/`, `stats/` (phần đồ cộng). Công thức chỉ số theo hệ và tiềm năng:
[characters.md](characters.md#chỉ-số). Định dạng `[[item]]`: [world-data.md](world-data.md#vật-phẩm).

Nhãn: **[Đo]** số đo trên game gốc (mã capture như I1, K3), **[Suy luận]**, **[Đoán]**; "project đặt" là luật riêng
của server này.

## Túi đồ

- 42 ô như túi trong game (bản 1.1.1); Túi vải mở thêm tới 90 ô ([Túi vải](#túi-vải)). Sức chứa là của từng nhân vật,
  gửi ở byte đầu gói Bag như `sứcChứa` của `s2c/42`, `s2c/1187` [Đo]. Nhân vật mới có sẵn `start_items`, mỗi món một ô
  từ ô 0; `data/world.toml` để rỗng (project đặt 02/12): nhân vật mới vào tay trắng, đánh quái và boss cấp thấp để
  ra đồ.
- **Thêm đồ**: dồn vào ô cùng loại còn chỗ trước (cùng mã, cùng cờ khoá, cấp cường hoá, hệ, phẩm chất; tới 999 một ô,
  [gộp chồng](#gộp-chồng)), rồi sang ô trống nhỏ nhất trong sức chứa của nhân vật. Không đủ chỗ cho tất cả thì không thêm gì. Mọi đường
  thêm đồ (nhặt, mua, nhận thư, Chợ trời, chế tạo, Pháp sư, đập trứng, nhiệm vụ, Phúc lợi, cởi đồ) đều theo sức chứa
  này (`items::capacity`).
- **Trừ đồ** (bước đưa đồ của nhiệm vụ): lấy món "rẻ" trước, tức chưa cường hoá, phẩm chất thấp, đã khoá, rồi tới ô
  có số thứ tự lớn [project đặt].
- Server gửi gói BagSlots với các ô đổi (món, số lượng, độ bền, thuộc tính khác, hay ô vừa trống) thay cho cả túi.
- **Vứt bỏ** (DropItem): huỷ cả ô như `c2s/1186` action 2 của game gốc: món bị huỷ, không rơi xuống đất [Đo K3].
- **Sắp xếp** (SortBag, nút Sắp xếp `c2s/1257` của game gốc): dồn về đầu túi, đánh số lại ô từ 0, giữ thứ tự, không
  gộp chồng [Đo I1; game có gộp chồng không thì chưa đo].
- Không mặc/cởi đồ, cộng điểm, học kỹ năng, mua bán, sửa, vứt, sắp xếp túi khi đang trong trận.

<a id="gộp-chồng"></a>
### Chồng 999 và gộp chồng

[project đặt 06/12, theo góp ý của người chơi; game gốc chồng 999 (vài món 99, Lệnh bài Lôi Đài 9999) và không gộp lại.
Chủ game chọn 06/12: mọi món 999 một ô, có gộp chồng]
- Mọi món xếp chồng được (`stack` > 1 ở `[[item]]`) chồng tới **999** một ô; món `stack = 1` (trang bị, thú, cánh)
  vẫn mỗi món một ô. Test `every_stackable_item_of_the_game_stacks_to_999` giữ luật này cho `data/world.toml`.
- **Gộp chồng dở**: sau mỗi thao tác có đổi túi (`out.bag_changed`, ở `session.rs` sau khi nghiệp vụ chạy xong) và lúc vào
  game (`items::normalize`), các ô cùng loại (cùng mã, cờ khoá, +, hệ, phẩm chất) dồn về ô nhỏ nhất, mỗi ô tới 999;
  ô thành rỗng thì bỏ (`items::compact`). Ví dụ: ba ô 500, 800, 700 → 999, 999, 2 (ô thứ ba còn 2).
  Không gộp giữa chừng một thao tác: Thợ rèn lấy đồ theo ô nhiều lần trong một gói.
- Món khoá và món không khoá không gộp với nhau (như lúc thêm đồ).
- Mua một lần vẫn tối đa 999 món (`TRADE_MAX`, ô số lượng của client).

## Túi vải

Túi vải cấp 1…5 (mã 432, 433, 619, 620, 621, chồng 999), dùng bằng UseItem như mọi món dùng được (nút "Sử dụng"
của túi, `c2s/84` ở game gốc, [inventory](../../../docs/app/inventory.md)). Code: `items::expand`, `items::capacity`.

- **Mỗi lần +6 ô**, túi lúc đầu 42 ô, tối đa 90 ô [Mô tả game: "mở rộng hành trang thêm 6 ô trống", "dùng nhiều lần
  tới tối đa 90 ô"]. Túi một nick đo được 54 ô = 42 + 2 túi; 50 ô vẽ trên máy là 42 ô mở + 8 ô khoá
  ([12-skills-items](../../../docs/app/events/12-skills-items.md#bản-ghi-vật-phẩm),
  [15-shops](../../../docs/app/events/15-shops.md#túi-đầy)) [Đo]. Client vẽ ô từ sức chứa trở đi là ô khoá
  (`slot_locked`, [hud-windows](../../../docs/app/hud-windows.md#lưới-túi-sqck)) [Đo code].
- **Theo thứ tự cấp**: cấp 3, 4, 5 "dùng sau" cấp trước [Mô tả game]. Server: cấp k (1…4) chỉ dùng được khi túi đúng
  42 + 6 × (k − 1) ô, tức 42, 48, 54, 60, mỗi cấp **một lần**; cấp 5 dùng khi túi từ 66 ô, lặp lại tới 90 (4 lần)
  [project đặt: game gốc chưa đo dùng một cấp hai lần hay dùng vượt cấp]. Cấp 1–4 dùng một lần, chỉ cấp 5 dùng
  nhiều lần, nên túi đủ 90 ô cần 1 túi mỗi cấp 1–4 và 4 Túi vải cấp 5. Một nick của game gốc có túi 90 ô (`s2c/1187`
  sức chứa 90, `captures/hb1-2026-12-02/quest/q59–q66.jsonl`) [Đo], nên game gốc đi được tới 90 ô, nhưng chưa biết
  nick đó có cấp 3 từ đâu.
- Câu báo [project đặt, game gốc chưa đo]: "Đã dùng Túi vải cấp 1: hành trang thêm 6 ô (48/90 ô)"; sai thứ tự "Phải
  dùng Túi vải cấp 1 trước"; dùng lại "Đã dùng Túi vải cấp 1 rồi"; đủ 90 "Hành trang đã đạt tối đa 90 ô". Từ chối thì
  không mất túi.
- **Chỉ ngoài trận** [project đặt]: trong trận UseItem chỉ nhận bình (như Tăng Kinh Nghiệm), "Túi vải cấp 1 chỉ dùng
  được ngoài trận".
- Sức chứa đổi thì server gửi lại cả gói Bag (với sức chứa mới) thay cho BagSlots, cùng CharacterInfo.
- **Bán** ở Cửa hàng [Kim] của Lái Buôn theo giá open beta: cấp 1, 2, 4 giá 10 Kim, cấp 5 giá 20 Kim
  ([shops.md](shops.md#giá-open-beta)). **Cấp 3 giá 10 Kim, ô 567, ngay sau cấp 2** [project đặt, 03/12: người dùng
  chọn bán vì game gốc không có nguồn cấp 3 đã thấy]: Cửa hàng [Kim] của open beta không bán cấp 3, và không thấy cấp
  3 ở cửa hàng bản alpha, quà Phúc lợi (ngày, thăng cấp, online, nạp, tiêu, nạp đầu), Bạch Hổ, đập trứng, thư quà,
  nhiệm vụ, Cẩm nang, log app hay bản ghi vật phẩm của mọi gói đã bắt; thiếu cấp 3 thì người chơi kẹt ở 54 ô.
- **Mua Ô Trống** bằng Kim (hộp `com.mh.sqhe` của client cũ, phí chưa thấy) không làm.
- Lưu: `characters.bag_extra` (ô mở thêm, 0…48; migration 0022), ô túi 0…89 ([storage.md](storage.md#bảng)).

## Tiền

Ba loại tiền như game gốc ([15-shops](../../../docs/app/events/15-shops.md),
[16-upgrade](../../../docs/app/events/16-upgrade.md)):

| Tiền | Có từ | Dùng cho |
|---|---|---|
| Xu | thưởng trận, nhặt từ quái, bán đồ, quà nhiệm vụ, nhiệm vụ ngày, boss, Phúc lợi | cửa hàng [Xu], phí Pháp sư, Chế tạo, đập trứng, phí Chợ trời |
| Kim | tiền nạp của game gốc; ở đây chỉ có qua thư quà | Nâng cấp [Cẩn thận], cửa hàng [Kim], đổi ra Xu ở Hương Lão |

- Chỉ có hai loại tiền. Game gốc còn loại tiền khoá thứ ba (món `#41`, mã tiền 1: nhặt từ quái, quà, trả phí Pháp sư, mua đồ ra đồ
  khoá); bản này đã bỏ: mọi chỗ game gốc phát hay thu loại tiền đó nay là Xu, cùng số.
- Trong thư và đồ trên đất, tiền là vật phẩm như game gốc (`s2c/1216`) [Đo]: Xu `#40`, Kim `#42`, số tiền ở số lượng;
  `[[item]]` không được dùng hai mã này, và mã 41 cũng không khai được ("mã 41 từng là một loại tiền đã bỏ, không dùng lại");
  cấu hình dùng món 41 báo "vật phẩm 41 không có".
- Loại tiền trong gói tin và cấu hình: 0 Xu, 2 Kim (loại 2 = Kim như game gốc). Số 1 không còn nghĩa (`Currency::from_u8(1)` là
  `None`): cấu hình ghi `currency = 1` báo "… phải là 0 (Xu) hay 2 (Kim)".
- Thiếu tiền thì server trả câu của game gốc "Không đủ Xu để thực hiện" (hay Kim) [Đo].
- Phí Pháp sư: trừ Xu (hay Kim nếu cấu hình); không đủ thì không trừ gì.
- Mỗi loại tiền tối đa 1.000.000.000.000 (`XU_MAX`): nhận thư, nhặt tiền, đổi Kim hay bán đồ mà vượt mức thì server
  từ chối (món, thư vẫn còn đó) thay vì cắt bớt. Câu từ chối do project đặt (game gốc chưa đo).
- Số tiền viết như game: "1.639" (dấu chấm mỗi ba chữ số).

## Thuộc tính của món

Mỗi món trong túi và trên người mang bốn thuộc tính riêng (migration 0012), gửi trong bản ghi món của Bag, BagSlots,
Equipment, rồi tới chỉ số món ([Chỉ số trong bản ghi món](#chỉ-số-trong-bản-ghi-món)); mã bốc chỉ số (migration 0017)
không gửi, chỉ dùng để tính chỉ số ([Chỉ số riêng từng món](#chỉ-số-riêng-từng-món)):

- **Khoá giao dịch** (`field1` = 0 của game gốc): đồ mua ở dòng cửa hàng có `lock_rate` hay trả bằng vật phẩm, đồ rơi (trừ phần không khóa của dòng rơi,
  [drops.md](drops.md#không-khóa)), quà (trừ món quà cấu hình đặt không khoá, [Quà cấu hình](#quà-cấu-hình-khoá-từng-món)),
  và **mọi món đã mặc** (game gốc
  khoá khi mặc lần đầu; đồ đang mặc từ trước migration coi như đã khoá). Món khoá không bán ở Chợ trời được. Cùng loại
  mà khác cờ khoá thì không chung ô.

### Quà cấu hình: khoá từng món

Các danh sách quà sửa trong admin (Phúc lợi: quà ngày, mốc tháng, quà thăng cấp, quà online; thư mốc cấp `[[level_mail]]`;
Boss thế giới: quà tham gia, top, kết liễu; Đấu Trường: thưởng ngày, thưởng tuần; Sứ quân: Tiễu phỉ, Phỉ tướng, Chủ soái
giữ châu) ghi mỗi món là `[mã, số lượng]` (khoá giao dịch, như game gốc) hay `[mã, số lượng, false]` (không khoá: bán được ở
Chợ trời, gửi thư được) [project đặt 10/12/2026 theo yêu cầu chủ game]. Kiểu `core::items::RewardItem`; ghi lại luôn ra dạng
ngắn cho món khoá, nên bảng cũ và bản sửa đã lưu giữ nguyên dạng. Admin có ô **Khóa / Không khóa** cạnh từng món.

Lưu bản sửa có món không khoá ở quà ai cũng nhận lại được bằng nick phụ (Phúc lợi, thư mốc cấp, quà tham gia Boss thế
giới, thưởng ngày Đấu Trường) thì có cảnh báo (`tuning::warnings`), không chặn: nick phụ nhận rồi bán hay gửi sang nick
chính. Quà phải thắng mới có (top, kết liễu, thưởng tuần, Sứ quân) không cảnh báo. Gói tin không đổi: client vẫn hiện quà
như cũ, món nhận được mang đúng cờ khoá trong túi và trong thư.
- **Cấp cường hoá** +0…+16 (trang bị cấp 151 tới +20, [smith.md](smith.md#vũ-khí-17-20)): mỗi cấp cộng một số cố định theo bậc món và loại chỉ số, không theo chỉ số gốc
  ([Chỉ số riêng từng món](#chỉ-số-riêng-từng-món)). Luật cũ (20% chỉ số gốc mỗi cấp, `stats::plus_stat`) chỉ còn
  dùng cho chỉ số không có trong bảng `[[gear.plus]]`.
- **Hệ** (1 Hỏa, 2 Lôi, 4 Thủy): chỉ để hiện, chưa cộng gì. **Phẩm chất** (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi): nhân
  khoảng chỉ số và phần cường hoá của món có mã bốc.

**Đá nâng cấp**: `stone = k` ở `[[item]]` (Đá cấp 1…12, mã 411–422, chồng 999); Đá cấp k bằng 4^(k−1) Đá cấp 1
([16-upgrade](../../../docs/app/events/16-upgrade.md#các-loại-đá)) [Đo].

## Chỉ số từ đồ

Chỉ số không lưu mà tính mỗi lần từ hệ, cấp, điểm và đồ đang mặc, nên đổi công thức hay chỉ số đồ là mọi nhân vật đổi
theo. Đồ cộng vào tiềm năng (`power`, `agility`, `inner`, `vitality`, rồi tính ra chỉ số theo hệ) hoặc cộng thẳng
(`attack`, `defense`, `hp`, `accuracy`, `evasion`, `crit`), như các mã chỉ số của đồ trong game. Mỗi chỉ số của món
nhân theo cấp cường hoá của món đó. Món hỏng (độ bền 0) không cộng gì. Món cùng hệ nhân vật cộng thêm x% theo phẩm
chất; đủ bộ cùng hệ thì tấn công, HP tối đa thêm % ([thưởng](#thưởng-đúng-hệ-và-bộ-cùng-hệ)). Công thức theo hệ:
[characters.md](characters.md#chỉ-số).

## Chỉ số trang bị

Bảng `it1` của client không có chỉ số: chỉ số do server gốc bốc cho từng món. Số dưới đây rút từ 697 bản ghi món thật có mã riêng (túi, ô trang bị, đồ trên đất, Nâng cấp, Chợ trời `s2c/1192`), 471 trang bị trong header `gear` trước trận (`app/cllt.db`, F3) và khoảng của cửa hàng `s2c/1190`. 122/160 trang bị còn dùng có ít nhất một số đo. [Đo]

- **Chỉ số chính theo loại**: Nón, Áo, Giày là phòng thủ; Vũ khí, Nhẫn, Dây chuyền là sức tấn công (trừ nhẫn Luyện Ngục: chỉ 50 sinh lực).
- **Khoảng chính phẩm Hiếm +0**, giống nhau cho mọi món cùng loại và bậc (không bản ghi Hiếm nào ra ngoài):

  | Loại | Bậc 1 | Bậc 21 | Bậc 51 |
  |---|---|---|---|
  | Vũ khí (tấn công) | 7–11 | 12–20 | 20–34 |
  | Nón, Giày (phòng thủ) | 3–5 | 7–11 | 11–19 |
  | Áo (phòng thủ) | 5–9 | 8–14 | 12–20 |
  | Nhẫn, Dây chuyền (tấn công) | 5–9 | 8–14 | 11–19 |

  Bậc 101 (đo 30/11 trên 145 món +0 ở Chợ trời, `s2c/1192`, nick cấp 121; Quý, Sử Thi quy về Hiếm): Vũ khí 22–38, Nón, Giày 27–45, Áo 38–64, Nhẫn, Dây chuyền 17–28.

- **Phẩm chất** nhân cả khoảng: Quý × 1,15, Sử Thi × 1,30, làm tròn (638/638 bản ghi khớp; 1,1 và 1,2 bị số đo loại trừ). Đồ cấp 1 rơi ra đều Hiếm.
- **Số dòng**: bậc 1, 21, 51 có chính + 1 phụ, riêng Vũ khí bậc 51 chính + 2 phụ; bậc 101 Nón, Nhẫn 3 dòng, Vũ khí 4 dòng. Chỉ số phụ bốc từ bộ mã theo loại: Nón {cường lực, nội lực, thân pháp, thể lực, chí mạng, sinh lực}, Áo {cường lực, nội lực, thân pháp, thể lực, sinh lực}, Vũ khí {cường lực, nội lực, thân pháp, thể lực, phòng thủ, chí mạng}, Nhẫn {cường lực, nội lực, thân pháp, thể lực, chí mạng}, Dây chuyền {cường lực, nội lực, thân pháp, chí mạng, sinh lực}, Giày {thân pháp, thể lực, chí mạng, sinh lực} (mẫu ít).
- **Bậc 101**: Nón, Áo, Giày, Nhẫn, Dây chuyền 3 dòng (chính + 2 phụ; nón, áo, giày thường có sinh lực ~170–360, nhẫn, dây chuyền luôn có 2–5% chí mạng), Vũ khí 4 dòng (chính + 3 trong cường lực, nội lực, thân pháp, thể lực, chí mạng).
- **Cường hoá cộng một số cố định** theo bậc món và loại chỉ số, không theo chỉ số gốc, như nhau cho dòng chính và phụ (log app, header trước trận) [Đo]: xem bảng ở mục dưới.

## Chỉ số riêng từng món

Luật thuần ở `crates/core/src/gear/`, bảng `[gear]` của `data/world.toml` sinh bằng `tools/items-from-data.py` (11/12: công cụ
đã chép cả `active_quality`, bộ 6 món và bậc 151; bậc 151 của Nón, Áo, Giày, Nhẫn, Dây chuyền công cụ tính từ bậc 101 × 1,3, `GEAR151`; `--gear` chỉ viết lại vùng này và ra đúng vùng hiện tại. Sửa số thì sửa
`SUBS`, `PLUS`, `RANGE` rồi chạy `--gear`, đừng sửa tay vùng này). **Từ 13/12 cả 30 `[[gear.kinds]]` trong world.toml là số
chủ game chọn trong admin production** (khoá `gear`), khác số đo dưới đây ở mọi bậc; `--gear` sẽ ghi đè về số game gốc, nên
đừng chạy lại mà không chép lại số của admin. Bảng dưới là số đo game gốc và luật project đặt ban đầu. Số đo:
log app 02–27/11 (145.429 header trận) và captures (889 món +0 tách theo uuid), 145 món bậc 101 ở Chợ trời 30/11.

- **Mã bốc** (`roll`, u32): mỗi trang bị có một mã, lưu trong túi, ô trang bị, thư, Chợ trời (migration 0017) và đi
  theo món qua mọi việc (mặc, cởi, gửi thư, bán, nâng cấp, chuyển hoá). Chỉ số tính lại từ mã mỗi lần, không lưu.
  **Mã 0**: chỉ số cố định của `[[item]]` (chính giữa khoảng, phụ hay gặp nhất), dùng cho mọi món có từ trước
  migration và quà (nhiệm vụ, Phúc lợi, thư, trứng) [project đặt: game gốc bốc cả quà, chưa đo].
- **Món có mã riêng**: đồ rơi (phẩm chất của dòng rơi, Hiếm) và đồ mua ở cửa hàng NPC (`shop_quality`, Hiếm) [Đo:
  137/137 bản ghi trên đất, 43/43 món mua là Hiếm]. Món không có dòng `[[gear.kinds]]` hay có `fixed = true` (nhẫn
  Luyện Ngục) luôn dùng chỉ số của bảng. Đổi bảng `[gear]` thì chỉ số của món đã có mã cũng đổi theo.
- **Chỉ số chính** bốc đều trong `min..=max` của loại và bậc [Đo: kiểm chi-bình-phương 18 nhóm, không nhóm nào lệch].
- **Dòng phụ**: `subs` dòng không trùng chỉ số; dòng `always` có trước, các dòng còn lại bốc theo `weight` (số lần thấy
  trên đồ thật), giá trị bốc đều trong khoảng. Chính và phụ không tương quan [Đo].

  | Bậc | Số dòng phụ | Khoảng phụ Hiếm (thuộc tính = cường lực, nội lực, thân pháp, thể lực) |
  |---|---|---|
  | 1 | 1 | Vũ khí thuộc tính 6–10, chí mạng 2; Nón thuộc tính 4–8, sinh lực 47–75, chí mạng 1; Áo 4–6, sinh lực 75–125; Giày 4–8, sinh lực 45–73; Nhẫn 8–14, chí mạng 1; Dây chuyền 8–14, sinh lực 34–39 |
  | 21 | 1 | Vũ khí 8–14, chí mạng 1–3; Nón 8–13, sinh lực 107–147; Áo 6–9, sinh lực 128–200; Giày 8–12, sinh lực 92–143; Nhẫn, Dây chuyền 13–23 |
  | 51 | 1 (Vũ khí 2) | Vũ khí thuộc tính và phòng thủ 10–18 (mã 4:4:4:2:2:1), chí mạng 2–4; Nón 12–20, sinh lực 148–239, chí mạng 1–3; Áo 9–15, sinh lực 162–266; Giày 12–18, sinh lực 157–215; Nhẫn, Dây chuyền 19–31, chí mạng 1–3 |
  | 101 | 2 (Vũ khí 3) | Nón luôn sinh lực 171–281, Áo luôn 142–236, Giày luôn thân pháp 7–13, Nhẫn, Dây chuyền luôn chí mạng 2–4, rồi một dòng bốc: Nón, Giày thuộc tính 7–13, Áo 4–8, Nhẫn sinh lực 354–518, Dây chuyền thuộc tính 19–31; Vũ khí 3 dòng từ thuộc tính, phòng thủ 16–26, chí mạng 3–5 |
  | 151 | 2 (Vũ khí 3) | Vũ khí chính tấn công 29–49, 3 dòng từ thuộc tính, phòng thủ 21–34, chí mạng 4–7; Nón, Giày chính phòng thủ 35–59, Áo 49–83, Nhẫn, Dây chuyền tấn công 22–36; Nón luôn sinh lực 222–365, Áo luôn 185–307, Giày luôn thân pháp 9–17, Nhẫn, Dây chuyền luôn chí mạng 3–5, rồi một dòng bốc: Nón, Giày thuộc tính 9–17 (Giày còn sinh lực 225–359, chí mạng 1), Áo 5–10, Nhẫn sinh lực 460–673 hay thuộc tính 25–40, Dây chuyền thuộc tính 25–40 hay sinh lực 441–623; cùng dòng `always` và weight như bậc 101 [project đặt: mọi khoảng của ô đó bậc 101 × 1,3, làm tròn nửa lên] |

- **Bậc 151** (project đặt; game gốc không có): `[[gear.kinds]]` bậc 151 cho cả 6 ô = ô đó bậc 101 × 1,3 (cùng số dòng
  phụ). Vũ khí: 6 vũ khí bản làm lại, món 738–743; Vũ khí Bậc IV ở Pháp sư ra 5 món (trừ Bảo Liên Đăng 739, chỉ còn qua quà admin). Nón, Áo, Giày, Nhẫn, Dây chuyền: 48 món
  750–797 của 6 bộ 151 (Long Khải, Hỏa Phượng, Dạ Liên, Lạc Hồng, Nhật Nguyệt, Âu Cơ; mỗi bộ 8 món theo thứ tự icon: Nón nam,
  Nón nữ, Áo nam, Áo nữ, Giày nam, Giày nữ, Nhẫn, Dây Chuyền; món 750 + 8 × bộ + ô, icon 352 + 8 × bộ + ô), ra từ Bậc IV của
  ô đó ([craft.md](craft.md#công-thức)). Tên "Nón / Áo / Giày / Nhẫn / Dây Chuyền + tên bộ", nam nữ chung tên như "Nón Thần
  Long". Nón, Áo có tấm nhân vật vẽ mới (`design/gear-art/sets.py`), Giày, Nhẫn, Dây Chuyền không có tấm như đồ 101. Nhẫn
  Luyện Ngục 748, 749 (cấp 151) là món `fixed` nên vẫn không bốc; từ khi có bậc Nhẫn 151, Nâng cấp hai nhẫn này cộng
  theo bảng `+N` bậc 151 (trước đó bậc 101). Chỉ số cố định (mã bốc 0, quà admin): vũ khí tấn công
  39, ba dòng phụ 28 (chí mạng 6); đồ bộ chính giữa khoảng (Nón, Giày phòng thủ 47, Áo 66, Nhẫn, Dây Chuyền tấn công 29 =
  món 101 × 1,3), dòng luôn có giữa khoảng (Nón sinh lực 294, Áo 246, Giày thân pháp 13, Nhẫn, Dây Chuyền chí mạng 4) và một
  thuộc tính giữa khoảng theo bộ (Nón 13, Áo 8, Giày 13, Nhẫn, Dây Chuyền 33; Long Khải, Nhật Nguyệt cường lực, Hỏa Phượng
  thân pháp (Giày Hỏa Phượng: sinh lực 292), Dạ Liên, Âu Cơ nội lực, Lạc Hồng thể lực) [project đặt], xem chú thích ở
  `data/world.toml`. Phẩm chất nhân như mọi bậc. Trần cường hoá +16 (`smith.plus_cap`, món cấp trên 100), Đổi hệ 10 Linh
  Châu (dòng `min_level = 101` của `smith.reelement` áp cho cả 151), phí và đá nâng cấp không theo bậc: không cần dòng mới
  (project đặt: Bậc IV dùng chung các số của Bậc III). **Từ 13/12 world.toml theo admin production** (chủ game chọn), không
  còn × 1,3: Vũ khí tấn công 37–51, phụ 24–48, chí mạng 4–7; Nón, Giày phòng thủ 25–38, Áo 33–48, Nhẫn, Dây Chuyền tấn công
  27–40; không dòng luôn có, mọi dòng phụ bốc theo weight (Nón, Giày thuộc tính 16–31, sinh lực 140–281; Áo thuộc tính 16–21,
  sinh lực 281–562; Nhẫn, Dây Chuyền thuộc tính 31–47, sinh lực 281–421, chí mạng 3–5 / 4–7). Chỉ số cố định của món (mã 0)
  ở trên vẫn là số × 1,3 cũ, nằm ngoài khoảng mới ở vài dòng. Cộng `+N` bậc 151 vẫn = bậc 101 × 1,3. Test:
  `tier_151_weapons_roll_the_owners_ranges`, `tier_151_set_gear_rolls_the_owners_ranges`.

- **Phẩm chất** nhân cả khoảng chính, phụ và phần cường hoá: Quý × 1,15, Sử Thi × 1,30, làm tròn [Đo: 638/638 bản
  ghi; phần cường hoá theo phẩm chất suy từ một Nón Sử Thi +12 và một Nhẫn Quý +0…+8 của bản alpha].
- **Cường hoá** (`[[gear.plus]]`, tổng thêm ở +n, Hiếm). Bậc 51 [Đo +1…+6; +5, +6 n 8–10, bước +5→+6 n 37–49]:

  | +n | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 12 |
  |---|---|---|---|---|---|---|---|---|---|
  | Tấn công | 3 | 7 | 13 | 20* | 28 | 37 | 46* | 55* | 156* |
  | Phòng thủ | 3 | 7 | 12 | 18 | 24 | 31 | 38* | 45* | 120* |
  | Thuộc tính | 2 | 5 | 9 | 14 | 20 | 27 | 34* | 41* | 93* |
  | Sinh lực | 25 | 55* | 90 | 140 | 195 | 255 | 320 | 385* | 1.015* |
  | Chí mạng % | 1* | 2* | 2* | 3 | 3 | 4 | 5 | 5* | 8* |

  Cột +7 đo 30/11 [MN1]. `*` [Đoán]: +8 sinh lực theo bước +6→+7 (+65); +7, +8 còn lại theo bước +5→+6 (khớp biên khoảng đo: tấn công +7 46–54, +8 52–66; phòng thủ +7 38–45; thuộc
  tính +8 37–42); +9…+12 chia đều tới biên +12 của bản alpha (tấn công 149–163, phòng thủ 116–124, thuộc tính 89–97);
  sinh lực theo phòng thủ × 8,5. Bậc 21 (tới +8): tấn công 3, 6, 11, 17, 24, 31, 39, 47; thuộc tính 2, 4, 8, 12, 17, 23,
  29, 35 (dãy của một Nhẫn alpha, khớp các ô đo +2, +5, +6); phòng thủ, sinh lực, chí mạng [Đoán]. Bậc 1 (tới +4):
  tấn công 1, 3, 6, 10 và chí mạng 1, 1, 1, 1; ô +1, +2 của hai dòng này [Đo J3: Nhẫn Trơn Hiếm +0 tấn công 5, chí mạng 1;
  +1 6, 2; +2 8, 2, [16-upgrade](../../../docs/app/events/16-upgrade.md#chỉ-số-sau-khi-nâng); test
  `builtin_plus_table_matches_the_measured_tier_1_ring`], còn lại = bậc 21 × 0,56 [Đoán, OPEN bên dưới]. Bậc 101 (tới +16): tấn công khớp hai bước đo (+5→+6 thêm 11, +6→+10 thêm 64), thuộc tính (+8,
  +41); còn lại bậc 51 × 1,2 [Đoán]. Không có số đo nào cho +9, +11, +13…+16.
  **Bậc 151** (tới +16) = bậc 101 × 1,3, làm tròn nửa lên [project đặt 11/12, chủ game chốt]: tấn công 5, 12, 21, 31, 44,
  59, 79, 100, 121, 142, 173, 204, 235, 267, 306, 345; phòng thủ 5, 10, 18, 29, 38, 48, 60, 70, 100, 130, 159, 187, 221,
  255, 289, 322; thuộc tính 4, 8, 14, 22, 31, 42, 55, 68, 82, 95, 114, 134, 153, 173, 199, 225; sinh lực 39, 86, 140, 218,
  304, 398, 499, 601, 835, 1.084, 1.334, 1.583, 1.833, 2.083, 2.332, 2.582; chí mạng 1, 3, 3, 4, 4, 5, 7, 7, 8, 8, 9, 10,
  12, 13, 14, 16 (đủ 8 chỉ số như các bậc khác; vũ khí dùng tấn công, thuộc tính, phòng thủ, chí mạng, đồ 6 bộ 151 dùng cả
  sinh lực).

  **Bước +6→+7 của bậc 51 đo 30/11** trên 6 món phẩm chất 1 (`s2c/9` +6 và `s2c/1258` +7) [Đo MN1,
  [16-upgrade](../../../docs/app/events/16-upgrade.md#kết-quả-mn1)]: tấn công +9, phòng thủ +7, thuộc tính +7 (khớp
  bảng cũ); **sinh lực +65** và **chí mạng +1** (bảng cũ +60, +0), như nhau cho dòng chính và phụ, mọi loại món. Đã sửa
  bảng: sinh lực +7 320, +8 385; chí mạng +7 5; bậc 101 sinh lực +7 384, +8 462, chí mạng +7 5. Khoảng sinh lực Giày bậc
  51 nới trần 215 → 228 (gốc của Giày Anh Hùng đo được). Test: `builtin_plus_table_matches_the_measured_tier_51_items`.
- **Gói ItemDetail** (150): hỏi chỉ số một món đang mặc, trong túi hay trong [Kho đồ](stash.md), server trả từng dòng (mã it0, tên, phần gốc
  đã nhân phẩm chất, phần cường hoá). Dùng được trong trận. Client không cần gói này nữa (bản ghi món đã có chỉ số,
  [dưới đây](#chỉ-số-trong-bản-ghi-món)); giữ cho công cụ và admin. Hỏi giá nâng cấp
  (SmithQuote) thì server gửi thêm **UpgradePreview** (151): cùng bố cục, chỉ số món ở cấp sau, để cửa sổ Nâng cấp
  hiện "chỉ số sau khi nâng" như game gốc (`s2c/1258`, `com.mh.sqta.a1` @0x195c810); món đã tới trần của bậc hay
  đứng xa Pháp sư thì không gửi.
- **Game gốc** (đọc binary 1.1.2, `com.mh.sqpv.a48` @0x18bfe04, `com.mh.sqik.f6` @0xe88f68) [Code]: bản ghi món là
  `u8 ô; i32 mã; str uuid; i32 +cấp; i32 độ bền; i32 số lượng; bool giao dịch; [u8 hệ, x, y, z; i16 A]; [u8 phẩm
  chất]; [u8 B, C]; u8 n; n × {i32 mã chỉ số; i32 giá trị}`; ba khối trong ngoặc có hay không theo cờ 0x01, 0x02, 0x20
  của `s2c/1259` (bắt 22/11: `7f 05 04 06 0000`, bật cả bảy cờ). Danh sách chỉ số là **tổng** (đã cộng cường hoá),
  không chia chính / phụ / cường hoá; client không tự tính chỉ số +N (cửa sổ Nâng cấp hiện bản ghi cấp sau do server
  gửi trong `s2c/1258`) và không có hệ số phẩm chất (chỉ màu: Thường #0b1b59, Hiếm #0f7a24, Quý #1565c0, Sử Thi
  #8e24aa). `x`: "Đúng hệ nhân vật: +x% chỉ số trang bị" (chỉ thấy x = 5 ở một Nhẫn Thái Cực chế tạo, Quý; mọi đồ rơi
  x = 0); `y`, `z`: bộ cùng hệ "Đủ l món: +y% tấn công, +z% sinh lực" (l = 4 trong `s2c/1259`); `B`, `C`: bậc bộ thứ
  hai (m = 6); `A`: mã bộ có tên. Chưa thấy `y`, `z`, `B`, `C` khác 0 trên đồ thật. Server: [thưởng đúng hệ và bộ cùng
  hệ](#thưởng-đúng-hệ-và-bộ-cùng-hệ).

## Chỉ số trong bản ghi món

Như game gốc (`n × {mã chỉ số; giá trị}` cuối mọi bản ghi món: túi `s2c/42`, `s2c/1187`, đồ mặc `s2c/9`, `s2c/37`, đất
`s2c/1182`, `s2c/1184`, thư `s2c/1216`, Pháp sư `s2c/91`, `s2c/93`, `s2c/1258`, Chợ trời; xem chi tiết một món không gửi gói
nào, [16-upgrade](../../../docs/app/events/16-upgrade.md#trên-máy)), từ giao thức 3 (03/12) mọi bản ghi món server gửi kết
thúc bằng **chỉ số món**:

`u8 n, n × {u8 mã chỉ số, u32 giá trị}`

Từ giao thức 21 ngay **trước** khối chỉ số có **đuôi đá** của [Bảo thạch](smith.md#bảo-thạch):
`u8 lỗ (0–6), u8 sao (0–10), lỗ × {u8 loại (0 lỗ trống, 1–10), u8 cấp}`. Có ở mọi chỗ có khối chỉ số (đồ trên đất luôn
`0, 0`; Chợ trời nằm sau `u64 hết hạn`). Đá rời (900–909) có `0, 0`, cấp ở byte cấp cường hoá. Code: `packets::gear::gem_tail`.

- Có ở: Bag, BagSlots, Equipment, MailContent, MailSentList, MarketPage, GroundList, GroundAdd, SmithQuote (món sẽ ra),
  SmithResult. Code: `packets::gear::stat_lines`; client `ItemStatLines` (`games/Assets/Games/Core/Items/ItemStatLines.cs`).
- Giá trị là **tổng** của dòng: gốc theo mã bốc và phẩm chất + phần cường hoá ở +N của món + bảo thạch, cả dòng nhân % sao
  (`gear::item_lines`, `Line::total`; [Bảo thạch](smith.md#bảo-thạch)),
  không chia chính / phụ, như game gốc. Không cộng thưởng đúng hệ, bộ cùng hệ (đó là trường riêng, gói GearBonus). Món hỏng
  (độ bền 0) vẫn gửi đủ chỉ số; cửa sổ chi tiết giữ cách hiện cũ. Đồ trên đất luôn +0. Món không phải trang bị: n = 0.
- **Mã chỉ số** là mã của bảng `it0` của game gốc ([13-drops-items](../../../docs/app/events/13-drops-items.md#mã-chỉ-số-it0)),
  để client vẽ bằng mẫu chữ của `it0` (`ItemCatalog.StatText`). Dùng chung cho ItemDetail 150 và UpgradePreview 151
  (`Stat::code`; trước 03/12 hai gói này dùng số thứ tự 0–9 nên cửa sổ Nâng cấp ghi sai tên chỉ số):

  | Chỉ số server | Mã it0 | Mẫu `it0` |
  |---|---:|---|
  | `power` Cường lực | 1 | # cường lực |
  | `inner` Nội lực | 2 | # nội lực |
  | `agility` Thân pháp | 3 | # thân pháp |
  | `vitality` Thể lực | 4 | # thể lực |
  | `attack` Tấn công | 5 | # sức tấn công |
  | `defense` Phòng thủ | 6 | # phòng thủ |
  | `evasion` Né tránh | 7 | # né tránh |
  | `crit` Chí mạng | 8 | #% chí mạng |
  | `hp` Sinh lực | 9 | # sinh lực |
  | `accuracy` Chính xác | 16 | # chính xác |

  Cả 10 chỉ số của server đều có mã trong `it0`. Các dòng % của thú cưng và cánh cũng theo `it0`: `absorb` 10 (#% hấp thu
  sát thương), `pierce` 11, `block` 12, `revive` 13 (#% hồi sinh, chỉ cánh), `attack_pct` 14, `hp_pct` 15, `exp_pct` 17,
  `defense_pct` 18, `normal_vs_mob` 21, `skill_vs_mob` 22 (`gear::Stat::code`).
- Bố cục khác game gốc ở độ rộng (`u8` mã, `u32` giá trị thay cho `i32`, `i32`) và chỗ đặt (cuối bản ghi của project). Client
  giao thức 2 (game-v0.1.36 trở về trước) đọc lệch byte, nên server từ chối ngay ở Hello: "Phiên bản game đã cũ, vui lòng
  cập nhật bản mới". Bản đã phát hành hiện hộp "không kết nối được" với nút Thử lại (không hiện lý do).

**OPEN** (chưa có số đo; đo bằng `s2c/9` món +N và `s2c/1258` bản xem trước +N+1 của game gốc):

- Cường hoá bậc 1: phòng thủ, thuộc tính, sinh lực ở mọi cấp; tấn công, chí mạng +3, +4 (đang là bậc 21 × 0,56).
- Cường hoá bậc 21 ngoài các ô của Nhẫn alpha, bậc 51 từ +8, bậc 101 trừ hai bước tấn công đã đo (bảng ở mục trên).

## Thưởng đúng hệ và bộ cùng hệ

Code: `gear::element_match_percent`, `gear::match_bonus`, `gear::active_set`, `gear::bonus`; áp vào `stats::of`. Cấu hình
trong `[gear]` của `world.toml`.

- **Đúng hệ nhân vật** ("+x% chỉ số trang bị"): món đang mặc cùng hệ với nhân vật thì mỗi dòng của món cộng thêm x% tổng
  dòng đó (gốc + cường hoá, làm tròn), trước khi tính chỉ số theo hệ, nên thân pháp, cường lực… của món cũng được nhân
  lên qua công thức. x theo phẩm chất: `element_match_percent = [0, 0, 5, 5]` (Thường, Hiếm, Quý, Sử Thi). Đo: x = 0 trên
  mọi đồ Hiếm, 5 trên một Nhẫn Thái Cực chế tạo phẩm Quý [Đo bản ghi]; Thường, Sử Thi [Đoán].
- **Chỉ Sử Thi kích bộ cùng hệ** (`active_quality = 3`, `gear::activates`; chủ game chọn 05/12): món dưới mức này **không
  hiện** các dòng bộ cùng hệ (gói GearBonus không gửi bậc nào; chủ game chọn 06/12, trước đó hiện xám) và không được đếm
  vào bộ cùng hệ (kể cả khi bộ đang chạy nhờ các món Sử Thi khác). Dòng **đúng hệ nhân vật không xét mức này** (chủ game
  đặt 07/12, như game gốc nơi Nhẫn Quý chế tạo có +5%): món Quý, Sử Thi có "Đúng hệ nhân vật: +5%", sáng xanh và cộng khi
  cùng hệ nhân vật, xám khi khác hệ. Chỉ sửa ở `data/world.toml`, không trong khoá cấu hình `gear` của admin.
- **Bộ cùng hệ** (`[[gear.sets]]`): mặc đủ `need` món **cùng hệ nhân vật**, còn độ bền, phẩm chất ≥ `min_quality` (Quý và
  Sử Thi tính chung), chỉ trong sáu ô Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền (thú cưng, cánh không tính), thì tấn công
  và HP tối đa cuối cùng của nhân vật thêm `attack_percent`, `hp_percent` % (làm tròn xuống). Đồ khác hệ nhân vật không
  bao giờ thành bộ, kể cả đủ 6 món cùng một hệ: game gốc chỉ đếm món có hệ bằng hệ nhân vật (`sqc.a(sqr, w, h)`
  0x1e848ec, chỉ loại mẫu 0, 1, 2, 3, 8, 9, [inventory.md](../../../docs/app/inventory.md)) [sửa 05/12: trước đó server
  tính bộ của bất kỳ hệ nào]. Nhiều bậc thì
  **cộng mọi bậc đã đạt** (`gear::set_percent`). Mặc định trong code (`GearRules::default`, giống `world.toml`) hai bậc: 4 món +8% tấn công, +8% HP; 6 món thêm +4%, +4% (đủ 6 món: tổng +12%, +12%); đều từ phẩm chất Quý.
  - Số 4 món, 8% và 8% theo Cẩm nang ("Đủ 4 món cùng hệ thì được thêm +8% tấn công và +8% sinh lực").
  - **Chỉ từ Quý** là [Đoán] để khớp số đo: một nhân vật Lôi cấp 121 mặc 6 món Lôi phẩm Hiếm có Tấn công 655, P.Thủ
    444, Chính xác 1.845, Né tránh 922, HP 1.003, khớp đúng công thức **không** thưởng gì [Đo MN1, 30/11; test
    `a_high_level_lightning_character_matches_the_game_and_gets_no_bonus_from_rare_gear`], và mọi bản ghi đồ Hiếm có
    y = z = 0.
  - Bậc 6 món (`B`, `C` của bản ghi, m = 6) [Đo 05/12, `captures/bxh-info-0512/13-item2-scroll.png`: Áo Tử Thần +15
    Sử Thi, "Bộ cùng hệ (6/6)", "Đủ 4 món: +8% tấn công, +8% sinh lực", "Đủ 6 món: thêm +4% tấn công, +4% sinh lực",
    cả hai dòng sáng]: chữ "thêm" nên bậc 6 cộng dồn lên bậc 4. Trước 05/12 remake để +15%/+15% thay bậc 4 (suy luận 04/12).
    Client Online vẽ bậc sau bậc đầu là "Đủ k món: thêm …" và sáng mọi bậc có số món ≤ bậc đang chạy.
- **Gói GearBonus** (152) đi ngay sau ItemDetail: % đúng hệ của món và món có cùng hệ nhân vật không; bậc bộ thấp nhất
  món đó tính vào (số món, % tấn công, % HP), số món cùng hệ nhân vật đang mặc, bộ có đang chạy cho món này không (món
  khác hệ nhân vật: luôn không); rồi mọi bậc món tính vào (số món, % tấn công, % HP, số món cùng hệ nhân vật đủ phẩm chất
  của bậc) và số món của bậc đang chạy nếu món cùng hệ nhân vật và tính vào bậc đó (0: không). Client Online gửi ItemDetail khi mở popup một món đang mặc, trong túi hay trong Kho đồ, rồi vẽ "Đúng hệ nhân
  vật: +x% chỉ số trang bị" (xanh khi cùng hệ nhân vật), "Bộ cùng hệ (n/6)" và một dòng "Đủ k món: +a% tấn công, +h%
  sinh lực" cho mỗi bậc (xanh ở bậc đang chạy), như popup của game gốc.

Danh mục đủ 731 món của game, ý nghĩa, cách dùng và server đã dùng được chưa: [item-catalog.md](item-catalog.md).

## Cấu hình

Số trong `[gear]` của world.toml là mặc định, admin sửa được lúc chạy (04/12): khoá cấu hình `gear` thay `quality_percent`,
`shop_quality`, `element_match_percent`, `[[gear.sets]]`, `[[gear.plus]]`, `[[gear.kinds]]`, `[gear.wing]` (từ 08/12, trang
Cánh `/gear/wings`; không gồm `[[gear.drop_quality]]`, khoá `drop_quality`, và `active_quality`), màn **Trang bị** (`/gear`, [admin.md](admin.md#mở-hộp-trang-bị-quà-lên-cấp)),
kiểm như lúc khởi động.

- Client Unity không tự tính số nào ở đây: `ItemCatalog` không có chỉ số; chỉ số món đi trong bản ghi món, chỉ số nhân vật
  trong CharacterInfo, dòng "Đúng hệ", "Bộ cùng hệ" trong GearBonus (152). Nên mọi ô sửa được; trang chỉ khoá vị trí, bậc,
  tên chỉ số của mỗi dòng `kinds` (thêm, bớt dòng là việc của world.toml).
- Chỉ số tính lại từ mã bốc mỗi lần đọc (không lưu), nên đổi `kinds`, `quality_percent`, `plus` là đổi chỉ số **mọi món đã
  có**; server cảnh báo (không chặn) khi ba phần này khác mặc định.
- Áp dụng, về mặc định, quay lại xong thì mọi người đang online nhận lại CharacterInfo, đồ đang mặc, túi, độ bền theo bảng
  mới (`handlers::gear::refresh`, chạy trong vòng xử lý gói của từng kết nối).

## Dùng vật phẩm

- Chỉ món có `use`; hồi tới mức tối đa, HP đã đầy thì báo "HP đã đầy" và không mất bình.
- Bình nội lực chỉ dùng trong trận (nội lực không giữ qua trận); Tăng Kinh Nghiệm, Túi vải (`use = { bag_level = k }`),
  Ẩn Binh Phù (`use = { exp_lock_days = N }`), Tẩy Tủy Đan (`reset_points = true`), Tẩy Kinh Đan (`reset_skills = true`) chỉ ngoài trận. Mỗi món tối đa một công
  dụng riêng, không đi cùng hồi máu (server kiểm lúc khởi động). Tẩy điểm: [characters.md](characters.md#tẩy-điểm).
- Trong trận: ở lượt mình, dùng xong mất lượt.

**Vật phẩm thật của game gốc** (phần trên của `data/world.toml`, giữ mã 1–4 của bộ mẫu): Hoàn Linh Dược (mã 0), Kim
Đan Dược (10001), Búa Sửa Chữa (10002), Tăng Kinh Nghiệm (7); mã của game, trừ hai món trùng mã 1, 2 của bộ mẫu thì
lấy 10000 + mã game. Lái Buôn bán chúng ở Dược phẩm. Số đo ở
[12-skills-items](../../../docs/app/events/12-skills-items.md#đo-lại-2911) [Đo]:

| Món | Dữ liệu | Game gốc (đo) |
|---|---|---|
| Hoàn Linh Dược | `use = { hp_percent = 25 }`: hồi ⌊25% HP tối đa⌋ | Mô tả ghi 30% nhưng 344/344 lần dùng trong trận (F3) hồi đúng ⌊25%⌋: +36 ở 145, +140 ở 561, +170 ở 682 |
| Kim Đan Dược | `use = { mp = 25 }` | +25 nội lực mỗi viên (A1), tức 25% của 100 |
| Bình Kinh Nghiệm Nhỏ, Lớn (919, 920) | `use = { exp = 1000000 }`, `{ exp = 10000000 }` | Không có trong game gốc (project đặt 28/12): [Bình Kinh Nghiệm](#bình-kinh-nghiệm) |
| Tăng Kinh Nghiệm | `use = { exp_hours = 24 }` | x2 EXP 24 giờ, trôi cả lúc offline (`s2c/84`: 86.400.000 ms); dùng thêm khi còn hiệu lực thì **cộng dồn**: monoko dùng lúc còn 8 giờ 23 phút thì thành 32 giờ 23 phút |
| Búa Sửa Chữa | `repair = true` | Mỗi món tốn số búa riêng (`equip.hammers`, mục [Độ bền](#độ-bền)); món 1 búa: 1 búa sửa về đầy (0/60 → 60/60; 1.995/1.999 lần "Đã sửa" của app, trận sau độ bền 60), không tốn Xu |

<a id="dùng-nhiều"></a>

### Dùng nhiều

Bản làm lại, không có ở game gốc (chủ game 29/12: dùng x2 phải bấm từng cái). Gói c2s UseMany 32: `u8 ô túi, u16 số món`.

- Chỉ món cộng dồn được: `exp`, `exp_hours`, `exp_lock_days`, `auto_minutes` (`UseEffect::repeatable`). Server áp hiệu ứng
  một lần với lượng nhân N (x2 EXP thêm N × 24 giờ, Bình Kinh Nghiệm cộng N × EXP), trừ N món của chồng ở ô đó, gửi **một**
  thông báo với tên "N Tên món" ("Đã dùng 3 Tăng Kinh Nghiệm: x2 EXP còn 72 giờ 0 phút").
- Xin nhiều hơn chồng thì dùng hết chồng (không lấy sang chồng khác). Túi vải, tẩy điểm, tẩy kỹ năng, bình máu, nội lực:
  xin hơn 1 thì từ chối "… chỉ dùng được từng cái một" (Notice + Refused), không mất món. Số 0 là sai bố cục.
- Món không dùng được (không có `use`, ví dụ Bùa Tự Động 8 giờ, 24 giờ) báo "… không dùng được" như UseItem.
- Chỉ ngoài trận (router chặn trong trận như OpenItem). Bình Kinh Nghiệm: chỉ lấy đủ số bình để đầy thanh EXP cấp tối đa
  (bình cuối có thể dư một phần), số còn lại giữ trong túi như bấm từng bình rồi bị từ chối (ExpFull); thông báo ghi
  số bình đã lấy và số EXP thật sự nhận.
- Thông báo là các biến thể `AutoTimeMany`, `ExpGainedMany`, `ExpX2Many`, `ExpLockedMany` (khoá `inventory.*_many`, thêm `count`).
- App: món loại 23 (Tăng Kinh Nghiệm, Bùa Tự Động, Ẩn Binh Phù, Bình Kinh Nghiệm) có từ 2 cái trong chồng thì nút Sử dụng mở
  hộp chọn số (−, +, "Dùng hết"); 1 cái thì gửi UseItem như cũ. Server cũ không biết mã 32 sẽ cắt kết nối, nên app chỉ làm vậy khi
  gói cờ SmithFeatures (s2c 117, lúc vào thế giới) có bit 1; không có thì Sử dụng vẫn dùng từng cái.

<a id="bình-kinh-nghiệm"></a>

## Bình Kinh Nghiệm

Chủ game xin 28/12: bình dùng là nhận ngay EXP, hai loại. Không có trong game gốc.

- Bình Kinh Nghiệm Nhỏ (919) 1.000.000 EXP, Bình Kinh Nghiệm Lớn (920) 10.000.000 EXP (`use.exp` trong world.toml); admin sửa số ở
  khoá `exp_potions` ([admin.md](admin.md#bình-kinh-nghiệm)), không thêm bình mới được ở đó. Chưa bán, chưa rơi: chủ game tự thêm vào
  Cửa hàng, quà trong admin.
- Chỉ dùng ngoài trận (trong trận: "chỉ dùng ngoài trận" như các công dụng riêng). Nhận đúng `use.exp`, đi qua `characters::gain_exp`
  như EXP nhiệm vụ: đủ thì lên cấp (điểm tiềm năng, điểm kỹ năng, thư Quà lên cấp), không hồi máu. Notice "Đã dùng Bình Kinh Nghiệm Nhỏ:
  +1.000.000 kinh nghiệm", lên cấp thì thêm "Lên cấp N!".
- Không nhân với x2 EXP, % EXP của thú cưng, Luyện Ngục hay sự kiện (các hệ số đó chỉ cho EXP khi đánh). Ẩn Binh Phù không chặn: phù chỉ bỏ
  EXP khi đánh, như EXP nhiệm vụ [project đặt].
- Cấp tối đa: EXP dừng ở đầy thanh như mọi EXP khác. Đã đầy thanh thì từ chối "Đã đạt cấp tối đa và đầy kinh nghiệm, không nhận thêm
  được", giữ bình.
- Cần bản game mới: bản cũ không có 919, 920 trong bảng vật phẩm nên coi là món lạ (loại 0, nút Mặc, server từ chối). Bản mới có tên,
  icon (i481, i482), mô tả và nút Sử dụng (món loại 23, không phải trang bị hay hộp, gửi UseItem); notice do server gửi. Mô tả không ghi số
  vì admin đổi được. Deploy server → admin → game, rồi mới bán hay tặng bình.
- Ở cấp tối đa chữ báo ghi số EXP thật sự nhận (phần vượt thanh bị bỏ). EXP của bình ghi nhật ký `exp` với nguồn `use`, không tính vào
  cảnh báo `exp_rate` ([admin.md](admin.md#cảnh-báo-bất-thường)), để người mua bình không bị báo EXP bất thường.
- Test: `inventory` `exp_potions_give_their_exp_at_once`, `tuning::tests_exp_potions`, storage `memory::alerts` `exp_alert_skips_admin_edits_and_potions`,
  admin `lib/expPotions.test.ts`.

## x2 EXP

- `characters.exp_x2_until` (ms Unix) lưu lúc hết hạn; dùng thêm thì `max(hết hạn, bây giờ) + 24 giờ`.
- Thắng trận khi còn hiệu lực: EXP (gốc theo chênh cấp + sao, giọt nước) × 2, Xu giữ nguyên
  ([07-auto-battle](../../../docs/app/events/07-auto-battle.md)) [Đo].
- Gói Effects báo còn bao lâu; Notice "Đã dùng Tăng Kinh Nghiệm: x2 EXP còn 24 giờ 00 phút" (cách viết thời gian như
  nhật ký của app với game gốc).
- [Hết giờ giữa phiên](#hết-giờ-giữa-phiên): server gửi lại Effects rỗng.

<a id="khoá-exp"></a>

### Khoá EXP (Ẩn Binh Phù)

Ẩn Binh Phù 7 ngày (731) và 30 ngày (732): không nhận kinh nghiệm khi đánh, để giữ cấp mà farm. Game gốc có món và giá [Đo],
công dụng theo mô tả món [Mô tả game], chưa đo gói nào.

- `characters.exp_lock_until` (ms Unix), dùng thêm thì `max(hết hạn, bây giờ) + N ngày`; giờ trôi cả lúc offline. Notice "Đã dùng Ẩn Binh Phù (7 ngày): không nhận kinh nghiệm khi đánh, còn 7 ngày 0 giờ".
- Thắng trận khi còn khoá: EXP của trận là 0, cả sao EXP, x2 và sự kiện. Xu, điểm thanh vàng, đồ rơi, nhiệm vụ như thường;
  x2 EXP đang chạy vẫn trôi giờ. Thua trận vẫn mất EXP như thường [project đặt].
- EXP không do đánh (thưởng nhiệm vụ, nhiệm vụ ngày) vẫn nhận, nên vẫn có thể lên cấp [project đặt: mô tả chỉ ghi "khi đánh"].
- Gói Effects loại 2 (phần trăm 0): client vẽ ngôi sao lá có ổ khoá (`ui/fx_exp_lock`, không số) cạnh ngôi sao x2 dưới khung nhân vật, kèm giờ còn lại ("7d"). Client cũ bỏ qua loại chưa biết.
- Gỡ sớm (chủ game chọn 16/12; mô tả của game gốc ghi "Không thể huỷ sớm"): bấm ngôi sao có ổ khoá dưới khung nhân vật, hộp hỏi hiện
  giờ còn lại và nút Gỡ bỏ, client gửi `c2s/30 EndEffect u8 2` → `exp_lock_until = 0`. Phần còn lại mất, không trả món. Bấm sao x2 chỉ
  hiện giờ.
- Icon 432, 433 (chủ game chọn 16/12): cùng một hình, chỉ khác số 7 và 30.
- Chưa bán trong `world.toml`: chủ game tự thêm vào Cửa hàng trong admin (định giá 5 và 15 Kim; game gốc 15, 50).
- Test: `inventory` `exp_lock_charms_run_for_days_and_stack`, `battle::rewards` `exp_lock_takes_all_battle_exp_and_nothing_else`,
  `handlers/effects.rs`, `tests/effects_tcp.rs`.

<a id="hết-giờ-giữa-phiên"></a>

### Hết giờ giữa phiên

Effects chỉ đi kèm lúc vào game và khi dùng Tăng Kinh Nghiệm, còn client đếm lùi từ ms của gói gần nhất và không tự bỏ
ngôi sao (như `sqhp` của game gốc: hết giờ thì "0s", "-1s"…). Vì thế khi x2 EXP hay khoá EXP hết giữa phiên, server gửi một gói
Effects mới đã bỏ mục hết giờ (không còn gì thì danh sách rỗng, `u8 0`), ngôi sao tắt.

- Kết nối giữ hạn x2 EXP và khoá EXP client đang đếm (`handlers/effects.rs`, `Conn::effects`): ghi lúc vào game (sau gói Effects) và
  sau mỗi `act` (mọi lần đổi `exp_x2_until`, `exp_lock_until` đều qua `act` và có Effects đi kèm); hạn đã qua thì không giữ gì.
- Router thức dậy đúng hạn đó như chấm đỏ Phúc lợi, gửi Effects một lần rồi bỏ hạn (đang trong trận cũng gửi, client
  chỉ đổi danh sách). Đồng hồ là `inventory::now_ms` như lúc dùng món.
- Client có thể vẫn kịp hiện "0s" hay số âm giữa hai lần đổi chữ (mỗi 5 tick) trước khi gói tới: giữ như game gốc.
- Game gốc: chưa có gói đo nào cho thấy server gốc gửi gì lúc hết giờ. 35 gói `s2c/9` có `"ef7"` trong `captures/` (b6,
  hb1, mp1, mp3, pl1, v111) đều còn 11 tới 90 giờ và phiên dài nhất 0,37 giờ; không có `s2c/84` nào ngoài lúc dùng món
  (U2). Client gốc chỉ nhận danh sách qua đuôi `s2c/9` và `s2c/84` ([hud-windows](../../../docs/app/hud-windows.md#ngôi-sao-x2-exp)).
  [Còn mở]
- Test: `handlers/effects.rs` (nhớ hạn, giờ thức, gửi một lần), `tests/effects_tcp.rs` (vào game khi còn 1,5 giây thì
  có Effects rỗng lúc hết hạn và chỉ một lần; hạn biết qua `act` cũng gửi).
- Món vừa hồi máu, nội lực vừa x2 EXP thì bị từ chối trong dữ liệu: x2 EXP chỉ bật ngoài trận, dùng trong trận sẽ mất
  phần x2.

## Mặc đồ

- Đủ cấp, đúng giới tính: đồ có `gender` (Nón Nam, Giáp Nữ… của game gốc; 0 nam, 1 nữ, là lựa chọn Giới Tính lúc tạo
  nhân vật): "Áo Lụa chỉ dành cho nhân vật nữ".
- Ô trang bị đang có đồ thì đồ cũ về đúng ô túi vừa trống. Cởi đồ cần một ô trống (ô trống nhỏ nhất).
- Cởi đồ làm HP tối đa giảm thì HP bị giới hạn lại (vào game cũng vậy, khi công thức đổi).
- Độ bền đi theo món: mặc món hỏng vẫn được, như game gốc, nhưng nó không cộng gì; cởi món hỏng rồi mặc lại vẫn hỏng.
- Ô trang bị trong gói tin và database: 0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 6 thú cưng, 7 cánh, 8 cải trang.

## Thú cưng

- Món loại 5 có hình (Slime 423, Chồn nhỏ 424, Dơi nhỏ 425: `graphic` 9302, 9300, 9301) mặc ở ô `pet`, cấp 1, cả hai giới,
  không độ bền (bảng vật phẩm của game ghi 0) nên không hỏng, không sửa. `equip.pet` là mã hình, phải trong 9300…9399
  (`com.mh.z.sqq.a(int)` của game gốc chỉ nhận dải này); món ô khác để 0.
- Chỉ số (bản 1.2.0, ảnh của người dùng 04/12) [Đo]: hai dòng % mặc định mỗi loài, không tăng theo +N:
  Slime 3% sinh lực + 2% hấp thu sát thương, Chồn nhỏ 2% sức tấn công + 1% đánh xuyên giáp, Dơi nhỏ 2% chí mạng + 1% cản đòn
  (trường `hp_pct`, `absorb`, `attack_pct`, `pierce`, `crit`, `block` của `equip`). Cách tính trong trận:
  [battle.md](battle.md#chỉ-số-của-thú-cưng) (project đặt). Bản alpha (CT1 01/11) là một dòng số thẳng (Slime thể lực 10–19,
  Chồn cường lực 10–19, Dơi thân pháp 10–16); thú trên Chợ trời CT1 đều phẩm chất Thường. ❓ Slime 3% / 2% so với Dơi, Chồn
  2% / 1%: mỗi loài một mức hay bốc ngẫu nhiên (một Slime open beta 21–24/11 ghi 2% + 1%).
- Linh Điểu, Thần Ưng, Phượng Hoàng, Thần Long (627–630) có `graphic` −1 trong bảng của game: chưa có hình, chưa mặc được.
  Bản làm lại vẽ hình mới (05/12, [pet-art.md](../../../docs/remake/pet-art.md)): Linh Điểu 627 → 9310, Thần Long 630 → 9311,
  thêm món mới 733 Kim Thiềm → 9312 (không có trong game gốc). Chỉ số project đặt, người dùng duyệt 05/12 (mỗi con một kiểu,
  ba dòng, nhỉnh hơn thú gốc một chút): Linh Điểu 2% sức tấn công + 2% sinh lực + 3% kinh nghiệm, Thần Long 3% sức tấn công +
  2% sinh lực + 2% xuyên giáp, Kim Thiềm 3% sinh lực + 2% phòng thủ + 1% cản đòn; mô tả món ghi đúng ba dòng. Thần Ưng, Phượng Hoàng
  vẫn chưa có hình.
- Thêm món mới 798 **Hồ Ly** → 9319, icon 410 (12/12, không có trong game gốc; không dùng lại 628 vì Trứng Thần Ưng cùng tên).
  Chỉ số project đặt, chờ chủ game duyệt: 2% sức tấn công + 2% sinh lực + 2% chí mạng. Chưa có nguồn ra: thêm vào Rương Thú
  Cưng / Rương Thần Thú (744/745) ở admin Mở hộp.
- Bốn món mới 833–836 (21/12, không có trong game gốc; [pet-art.md](../../../docs/remake/pet-art.md)), chỉ số chủ game duyệt:
  833 **Thỏ Ngọc** → 9320 (2% sinh lực + 3% kinh nghiệm + 1% cản đòn), 834 **Kỳ Lân** → 9321 (3% sức tấn công + 2% sinh lực + 2% chí
  mạng), 835 **Mèo Mây** → 9322 (2% sức tấn công + 2% chí mạng + 2% xuyên giáp), 836 **Gấu Trúc** → 9323 (3% sinh lực + 2% phòng thủ +
  2% hấp thu sát thương). Icon 451–454. Chưa có nguồn ra: thêm trong admin như Hồ Ly.
- Dòng gốc của từng thú sửa được trên trang quản trị (khoá `pets`, Trang bị › Thú cưng, [admin.md](admin.md#thú-cưng)):
  số ở trên là mặc định của world.toml; sửa xong thú đã có (kể cả đang đeo) đổi theo ngay.
- Thú lên +N bằng **Khai Linh** ở Pháp sư → Chế tạo → Linh thú, không ở cửa sổ Nâng cấp: mỗi lần 1 Khai Linh Đan, +1, thêm 3%
  (`spirit.step`, mọi thú như nhau) một chỉ số ngẫu nhiên, tối đa +8; Tẩy Linh về +0 ([Linh thú](smith.md#linh-thú)). Thợ Rèn (Nâng cấp, Tách đá,
  Chuyển hoá) không nhận thú ("Vật phẩm không phù hợp"). Chợ trời xếp vào "Vật Phẩm Khác".
- Người cùng khu thấy thú: mã hình đi trong khối đồ của người chơi (Players, PlayerEnter) và PlayerLook khi mặc/cởi, như
  `s2c/1212` của game gốc ([multiplayer.md](multiplayer.md#đồ-người-khác-thấy)).

<a id="cánh"></a>

## Cánh

- Món loại 4 (Cánh Tiên 393–395 `graphic` 130000, Cánh Quỷ 396–398 `graphic` 130100) mặc ở ô `wing` (7), riêng với ô thú:
  đeo cánh và thú cùng lúc được. Game gốc cũng vậy: ô trang bị của game gốc là `loại` của món, `sqp.a(sqcc, int)`
  (0x30a067c) trả `J[loại]` khi `loại < J.length` (so 0x30a0bd8, `GetObjectArrayElement` 0x30a0dcc), ô Cánh của cửa sổ Bản
  thân giữ loại 4, ô Thú loại 5 (`sqp.a[]` = {0, 1, 8, 6, 7, 2, 3, 9, 4, 5}, clinit 0x30a4538) [Đo code].
- **Cấp 51** (game gốc 101; chủ game đặt 07/12), độ bền 300, cả hai giới (`gender` 2); trừ cấp, như bảng vật phẩm của
  game (test `items_are_the_original_games`).
  `equip.graphic` bắt buộc khác 0 ở ô cánh: người khác vẽ `.fx` `graphic + 99` sau lưng, và client cho bay khi có cánh
  (server nhận chỗ bay theo [movement](movement.md#bay-bằng-cánh)).
- **Chỉ số: 3 dòng** (`[gear.wing]`, `gear::wing_lines`). Ảnh cánh game gốc (05/12: Cánh Tiên +10 hai cái, Cánh Quỷ +11,
  +12) [Đo ảnh]: món nào cũng 3 dòng, lấy trong 6 loại + sinh lực, + sức tấn công, + hấp thu sát thương, + đánh xuyên giáp,
  + cản đòn, + hồi sinh; Tiên và Quỷ cùng bộ dòng; không hệ; tổng 3 dòng 37, 34, 41, 45, dòng lớn 15–19%, dòng nhỏ 5–10%.
  Luật dưới là **project đặt** cho khớp các ảnh đó (người dùng chốt 05/12):
  - Món sinh ra (chế tạo, rơi, cửa hàng, rương, quà) có mã bốc riêng; bốc 3 dòng khác nhau. Gốc: sinh lực, sức tấn công,
    hấp thu 5–10%; xuyên giáp, cản đòn, hồi sinh 1–5%. Không nhân phẩm chất.
  - Mỗi cấp cường hoá (+1…+16) cộng 1–3% vào **một** dòng bốc ngẫu nhiên trong 3 dòng (trung bình +2%/cấp). Trần mỗi
    dòng: dòng lớn 25%, dòng nhỏ 20%; dòng đã chạm trần thì lần đó cộng vào dòng khác.
  - Mọi số bốc theo mã bốc của món, cấp +n là phần đầu của +n+1: nâng thất bại rớt về mốc (+4, +8, +12, +14) thì các
    dòng về đúng số của cấp đó.
  - Cánh mã 0 (có từ trước, hay nhận từ nguồn không bốc chỉ số) được bốc mã mới lúc vào túi (`items::add_grants`) hay lúc
    vào game (`items::normalize`), giữ cấp + (`gear::ensure_roll`).
  - **Bảng riêng từng cánh** (14/12, chủ game; `[gear.wing] items = [{ item, lines, pool }]`, `WingRules::lines_of`, admin › Trang
    bị › Cánh): cánh có bảng riêng bốc theo số dòng và bảng của nó (ví dụ Cánh Tinh Hà 4 dòng), cánh khác theo bảng chung và
    giữ nguyên từng số. Chỉ thêm số dòng thì các dòng cũ giữ loại và gốc, phần cường hoá chia lại. `lines` bằng số dòng `pool` và
    `min` = `max` là dòng cố định. Bước mỗi cấp, trần +, đá, phí, tỉ lệ nâng vẫn chung cho mọi cánh. world.toml chưa đặt cánh nào.
  - Giả lập 200.000 cánh: tổng 3 dòng trung bình 36% ở +10, 40% ở +12, 48% ở +16; hấp thu trung bình 18% ở +16
    (1% cánh tốt nhất ≥ 29%).
- Bốc lại các dòng, giữ cấp +: [Tẩy cánh, cải trang](smith.md#tẩy-cánh-cải-trang).
- <a id="sửa-bảng-dòng"></a>**Sửa bảng dòng không đổi cánh, cải trang đã có** (chủ game). Chỉ số không lưu mà tính lại từ mã bốc, nên mỗi món
  nhớ luôn bảng lúc nó được bốc: phần cao của `roll` là số của bảng (`gear::stamp`, `gear::table_version`), phần thấp là hạt bốc. Món có từ
  trước khi có số bảng là bảng 0.
  - Admin lưu khoá `gear` mà `lines`, `pool`, `items`, `step` hay `plus_percent` khác bảng đang chạy thì bảng đang chạy vào `former`, bảng
    mới lấy số kế tiếp (`gear::carry`). Món đã có theo bảng của nó, kể cả khi nâng cấp tiếp hay rớt cấp. Món rơi, chế, mở rương, mua, tặng
    sau đó và món Tẩy xong theo bảng đang chạy.
  - Lưu lại đúng một bảng cũ (quay lại bản trước, về mặc định) thì lấy lại số của bảng đó. Về mặc định vẫn lưu thành một bản khi đã có
    bảng cũ, để món bốc theo chúng còn bảng.
  - `version`, `former` do server đặt, bản gửi lên ghi gì cũng bị thay; màn so sánh của admin không hiện hai ô này. `GET /config/gear`
    không gửi `former` (`gear::hide_former`), để bản gửi lại khi sửa không lớn dần; bản lưu vẫn giữ đủ. Xuất ra `world.toml`
    (`tuning::export`) không có `version`, `former`, và chỉ khác hai ô này thì `gear` không được xuất.
  - `plus_cap` (trần cấp +) không thuộc bảng: đổi là áp cho mọi món ngay. Trần của từng dòng (`cap`) thuộc bảng.
  - Sửa bảng ngay trong `world.toml` khi server chưa có bản sửa `gear` thì không có bảng cũ nào được giữ. Muốn giữ dòng cho món đã có thì sửa ở
    admin. Sau khi đã sửa bảng, đừng chạy lại bản server cũ hơn: bản đó không đọc được mã bốc có số bảng.
  - Bản sửa `gear` đã lưu bị bỏ lúc khởi động (`CatalogCell::keep_wing_tables`): `wing`, `costume` đọc riêng; bảng nào tự nó hợp lệ thì
    vẫn chạy đúng bảng đó. Bảng tự nó lỗi thì chạy bảng world.toml với số mới, số này chỉ nằm trong bộ nhớ tới lần admin lưu `gear`:
    khởi động lại trước đó thì cánh bốc trong lúc này theo bảng đang chạy. Gặp bản lỗi thì sửa và lưu `gear` sớm. Phần `wing`
    hay `costume` không đọc được cả phần (ví dụ một ô lạ) thì vẫn giữ số bảng và các bảng cũ đọc được (`gear::salvage_history`):
    món của bảng không đọc được theo bảng đang chạy, nhưng số đó không bị cấp lại cho bảng khác.
  - Bảng cũ không được kiểm lại lúc khởi động; khoảng `min` > `max` của một dòng vẫn bốc được (đổi chỗ hai đầu), không làm server dừng.
  - Trạng thái "đã sửa" của `gear` không tính `version`, `former`: về mặc định xong là "mặc định" dù vẫn giữ bảng cũ.
- Không hệ: không dòng "Đúng hệ", không tính vào bộ cùng hệ (`gear::has_element_part`), Đổi hệ không nhận.
- Tác dụng trong trận như dòng % của thú cưng ([battle.md](battle.md#chỉ-số-của-thú-cưng)); hồi sinh:
  [battle.md](battle.md#hồi-sinh).
- ❓ Mòn trong trận: cánh chỉ mất 1 độ bền cơ bản mỗi trận, không có phần mòn thêm theo lượt quái như các ô khác
  (`roll_wear` chỉ có 6 ô); game gốc chưa đo.
- Sửa chữa tốn 5 búa (`hammers = 5`, `g` của bảng vật phẩm; popup "Cần 5 búa để sửa chữa"), như mục [Độ bền](#độ-bền).
- Pháp sư nâng cánh **như Áo**: phí, Kim, đá cần, tỉ lệ, rớt mốc, bùa bảo vệ, Tách đá theo cột áo
  ([smith.md](smith.md#chung)); số riêng của cánh chưa đo (project đặt). Chợ trời xếp vào "Vật Phẩm Khác".
- **Trần cường hoá cánh theo cấp nhân vật** (`[gear.wing] plus_cap`, `smith::item_plus_cap`; chủ game đặt 07/12, game gốc
  cánh cấp 101 tới +16 [Cẩm nang]): nhân vật cấp ≤ 100 tới +8, 101–150 tới +12, từ 151 tới +16. Áp ở Nâng cấp, bản xem
  trước (`upgrade_preview`) và Chuyển cấp sang cánh khác. Cánh đã quá trần (đập trước khi đổi luật) giữ nguyên số +, chỉ
  không nâng tiếp tới khi nhân vật lên cấp. Nâng cánh đã tới trần mà bảng còn dòng cao hơn thì lời từ chối báo cấp cần
  (`smith.plus_level_cap`, `smith::wing_next_level` = `max_level` của dòng trước dòng có trần cao hơn, cộng 1): "Cánh Quỷ: nhân
  vật cần cấp 101 để nâng quá +8"; ở dòng cao nhất vẫn là "đã đạt cấp cường hoá tối đa (+16)" (08/12, chủ game).

<a id="cải-trang"></a>

## Cải trang

Game gốc 1.2.1 có món loại 6 "Cải trang. Mặc vào ô Cải trang để thay hình nhân vật." (746–749, Noel), cấp 1, không chỉ số, không
độ bền; server gửi mã tấm cải trang `as` trong bản ghi người chơi, client vẽ tấm đó thay cả người
(`captures/apk-1.2.1-vc11/notes/costume-spirit.md` §1–2, đọc từ binary 13/12) [Đo code].
Bản làm lại (13/12, chủ game duyệt 3 bộ; 27/12 thêm 913, 914 vẽ ngày 22/12; chủ đề ở design/costume-art/):

| mã | tên | icon | tấm (`equip.graphic`) |
|---|---|---|---|
| 799 | Thuyền Trưởng Hải Tặc | 411 | 140700 |
| 800 | Ninja Ảnh Sát | 412 | 140800 |
| 801 | Lãng Khách Samurai | 413 | 140900 |
| 913 | Titan Lò Lửa | 475 | 141000 |
| 914 | Thợ Săn Rồng | 476 | 141100 |

- Mặc ở ô `costume` (8), riêng mọi ô khác: mặc cùng lúc với áo, nón, cánh, thú. Cấp 1, cả nam nữ, không hệ, `fixed`,
  `durability = 0` (không hỏng, không mòn sau trận). `equip.graphic` bắt buộc khác 0 (kiểm lúc khởi động).
- **Chỉ số thẳng, số thấp** (18/12, chủ game; trước đó là dòng % như cánh). `[gear.costume]` cùng cấu trúc và cùng cách bốc dòng với
  [`[gear.wing]`](#cánh): mỗi món 3 dòng khác nhau theo mã bốc riêng. Gốc: Cường lực, Nội lực, Thân pháp, Thể lực, Tấn công, Phòng
  thủ 10–20; Sinh lực 100–200 (cỡ nhẫn cấp 21–51 chưa nâng, vì mặc thêm ngoài bộ đồ và mặc được từ cấp 1). Không nhân phẩm chất.
  - **Mỗi cấp + mọi dòng tăng `plus_percent` % gốc** (10%), làm tròn trên tổng các cấp (`gear::percent_add`): +8 là +80%, thành 18–36
    và 180–360. Khác cánh: không bốc dòng ngẫu nhiên theo `step`, không có trần dòng (`cap` để 0). Rớt cấp thì về đúng số cũ.
  - Bảng có `plus_percent` nhận mọi chỉ số, cả thẳng lẫn %; không có thì theo luật của cánh (chỉ nhận chỉ số %, cần `cap`).
  - `plus_percent = 0`: cấp + không cộng gì, nên không nâng cấp, không nhận Chuyển hoá (`gear::plus_adds`, `smith::upgradable`,
    "Vật phẩm không phù hợp"); món đã có + vẫn Tách đá, làm nguồn Chuyển hoá được.
  - Bốc lại các dòng, giữ cấp +: [Tẩy cánh, cải trang](smith.md#tẩy-cánh-cải-trang).
  - Admin sửa ở Trang bị › Cải trang; món đã có giữ dòng của bảng lúc bốc, như cánh ([Sửa bảng dòng](#sửa-bảng-dòng)).
- **Nâng cấp ở Pháp sư tới +8** (`[gear.costume] plus_cap`, mọi cấp nhân vật như nhau). Đá, phí, Tách đá như cánh cho tới khi admin
  đặt số riêng ([smith.md](smith.md#dữ-liệu)). Không Đổi hệ. Quản trị tặng quá trần thì báo lỗi (`admin.costume_plus`). Không tính vào
  [hào quang](#hào-quang) (`items::aura`), không phần hệ, không bộ cùng hệ (`gear::has_element_part`). Chợ trời xếp vào "Vật Phẩm Khác".
- Nguồn: [Rương Cải Trang và Rương Thiên Diện](open.md#rương-cải-trang) (799–801; 913, 914 chưa có trong rương), quản trị phát (thư, mã quà tặng, tặng thẳng vào túi). Không bán ở cửa hàng NPC,
  không rơi.
- Gói: không thêm trường nào, vẫn giao thức 17. Cải trang che cả áo nên `items::look` đặt mã tấm cải trang vào trường áo của khối
  đồ (Players, PlayerEnter, PlayerLook, PlayerInfo, người trong DuelStart / WatchStart / ArenaMatchFound); client thấy mã
  140000–149999 thì vẽ cải trang. Bản Game cũ không có tấm đó nên vẽ áo mặc định, tên món hiện theo chữ server gửi. Hình của mình
  lấy từ món ô 8 trong Equipment. Mặc / cởi báo cả khu bằng PlayerLook như đồ khác ([multiplayer.md](multiplayer.md#đồ-người-khác-thấy)).
- Client có cải trang thì bỏ lớp thân, mặt, tóc/nón, lớp áo vẽ tấm cải trang, vũ khí, cánh, hào quang, thú vẽ như cũ
  ([character-sprites.md](../../../docs/app/character-sprites.md#cải-trang)).
- Database: ô 0…8 từ migration 0072, hạn và cờ ẩn từ 0073 ([storage.md](storage.md)).

<a id="hạn-cải-trang"></a>

### Hạn cải trang

Project đặt 16/12 (chủ game: có hạn dùng cài được, hết hạn thì về kho với dấu như đồ cần sửa). Mỗi món mang một hạn (`model::Term`, cột
`term`):

| Hạn | Mã `term` | Nghĩa |
|---|---|---|
| Vĩnh viễn | 0 | mặc định |
| N ngày, chưa đếm | 1…65 535 | chưa mặc lần nào: trao đổi, gửi thư được như đồ thường |
| Đang đếm | ms Unix lúc hết | từ lần mặc đầu; đếm cả khi cởi ra, để trong túi hay offline |
| Đã hết | −1 | không mặc lại được |

- Đặt số ngày ở nơi phát: `days` của quà [[open]], ô Hạn dùng khi admin tặng đồ, gửi thư. Chỉ cải trang nhận hạn (`costume::can_expire`).
- Mặc lần đầu thì hạn bắt đầu đếm và món khoá giao dịch như mọi trang bị, nên món đang đếm không bán lại được.
- **Hết hạn** (`costume::expire_now`; server hẹn giờ theo hạn sớm nhất của người chơi, quá hạn lúc offline thì xét lúc vào game): món đang mặc về túi, giữ cấp + và
  chỉ số, icon mang dấu như đồ hỏng. Túi đầy thì ở lại trên người nhưng không cộng chỉ số, không hiện hình. Đang trong trận thì chờ hết trận mới
  xét (như danh hiệu, `handlers::titles::watch`): trận đó vẫn đánh bằng chỉ số lúc vào trận.
- Không gia hạn được (chủ game, 16/12): món hết hạn chỉ còn Vứt bỏ, hay Tách đá ở Pháp sư để lấy lại đá. Không nâng cấp, không nhận Chuyển hoá
  nữa (`smith::plan_upgrade`, `plan_transmute`).
- Gói: s2c Costume 35 (cờ ẩn, hạn từng món) gửi trước Bag, Equipment và **chỉ khi người chơi có cải trang**. Thư và Chợ gửi số
  ngày trong tên: "Ninja Ảnh Sát (7 ngày)" (`costume::name`). Không đổi gói cũ nào, vẫn giao thức 17; deploy server trước client.

<a id="ẩn-cải-trang"></a>

### Ẩn Cải Trang

- Game gốc 1.2.1: CheckBox "Ẩn Cải Trang" cạnh Ẩn Nón, gửi `c2s/7 u8 2; u8 ẩn` (`sqmz.e(Z)` 0x16e73f4), chỉ hiện khi máy chủ bật cờ `s & 1`
  (`sqp.l()` 0x336984c), đặt ở x = mép phải ô Ẩn Nón + 14 (`sqp.g()` 0x335f2f8) [Đo code].
- Project: `c2s/29 HideCostume u8 ẩn`, lưu `characters.hide_costume`, trả CharacterInfo và Costume, cả khu nhận PlayerLook với áo, nón
  thường. Cải trang vẫn mặc và vẫn cộng chỉ số. Ô chỉ hiện khi client đã nhận gói Costume.

<a id="hào-quang"></a>

## Hào quang

- Cẩm nang của game gốc (`cam-nang.json` trong gói asset base-137, trang "Trang bị 6 bậc, cường hoá +16"): "đủ 4 món từ +8,
  +12, +14, +16 có hào quang cấp 1 đến 4". `items::aura`: xếp cấp cường hoá các món đang mặc giảm dần, món thứ 4 đạt
  `AURA_PLUS` = [8, 12, 14, 16] tới đâu thì hào quang cấp đó.
- Game gốc tính hào quang ở server: client chỉ đọc `ap` từ gói (`sqpv.a12` 0x187e12c cho bản ghi của mình, `sqpv.aa70`
  0x18f0eb4 cho người khác), không có hàm nào trong client tính từ đồ (`sqcc.b()` 0x8ccd50 chỉ đặt cờ cánh; `sqcc.a()` chỉ
  chép). Mẫu sống duy nhất: hào quang 1 với vũ khí +12 (khớp luật).
- Gửi: CharacterInfo (`u8 hào quang` ở cuối) cho chính mình, khối đồ Players/PlayerEnter/PlayerLook cho người khác.
- ❓ Món nào được tính (project tính mọi món đang mặc, kể cả giày, dây chuyền; cánh hiện không nâng được nên luôn +0; thú không tính vì "+N" của thú là số lần Khai Linh, không phải cường hoá),
  món hỏng có tính không (project: có).

<a id="ẩn-nón"></a>

## Ẩn Nón

- Ô "Ẩn Nón" ở cửa sổ Bản thân (`com.g.h.sqp`): bấm thì `com.g.h.sqr.touchUp` (0x30856a8) đọc `CheckBox.isChecked()` rồi gọi
  `sqnh.b(boolean)` (0x16460a4): `new sqm(7)` (0x16463bc), `b(0)`, `b(ẩn ? 1 : 0)` (0x164663c / 0x16467c8), gửi (`i(sqm)`
  0x1646960) = **`c2s/7 u8 0; u8 ẩn`**; sau đó `com.f.sqa.q().z()`. Ô lấy trạng thái từ `sqin.f.ae` (bản ghi của mình,
  `setChecked` 0x308d9b0 trong `sqp.j()`), `ae` đọc từ gói (`sqpv.a12` 0x187a0f8; người khác `sqpv.aa70` 0x18ee390), nên game
  gốc lưu Ẩn Nón ở server [Đo code].
- Project: `c2s/25 HideHat u8 ẩn` (opcode của project), lưu `characters.hide_hat` (migration 0033), trả CharacterInfo (`u8 Ẩn
  Nón` ở cuối), cả khu nhận PlayerLook. Dùng được trong trận. Nón vẫn mặc và vẫn cộng chỉ số.
- `com.f.sqa.z()` (0x24c71e0) = `com.g.e.sqjk.a(sqla.b().d())` (gọi 0x24c76dc): `sqjk.a(Stage)` 0x2db47a4 đưa `new sqjl(stage)` vào
  `com.d.sqar.b`; `sqjl.run` 0x2da86b4 hiện hộp chờ "Vui lòng chờ..." (chuỗi 0x2da8b50, hiện 0x2da9094). Game gốc chờ server trả lời
  sau khi bấm; project trả lời ngay trong cùng lượt nên không dựng hộp này [Đo code 03/12].
- Byte 0 của `c2s/7`: trong 186 hàm của `com.mh.sqnh` (lớp gửi gói), chỉ `sqnh.b(boolean)` dựng `new sqm(7)`, luôn với byte 0 = 0 (quét
  trace 03/12). Giá trị khác của byte 0 không có ai gửi [Đo code].
- ❓ Gói trả lời của game gốc sau `c2s/7` (chưa bắt): cần một lần bắt gói khi bấm Ẩn Nón.

## Bán cho NPC

- Phải đứng gần NPC có cửa hàng (3 ô), như nói chuyện ([movement.md](movement.md#không-có-báo-cáo-từ-xa)).
- Bán lại cho NPC theo giá `sell` [project đặt: game gốc không có]; tối đa 999 món một lần.
- Món khoá hay chưa khoá đều bán ra Xu [project đặt].

## Độ bền

Trang bị có `equip.durability` (mặc định 60 như 451/731 món của game gốc trong `data/items.json`; đồ cao cấp 300;
0 là không hỏng). Món mới luôn đầy. Đo trên 3.672 trận của F3 (header `gear` trước trận so với `s2c/36` cuối trận,
21.000 món-trận; [12-skills-items](../../../docs/app/events/12-skills-items.md#độ-bền)) [Đo]:

- Sau **mỗi trận** (thắng, thua, bỏ chạy, cả khi thoát giữa trận; B1: đầu hàng cũng mòn) mọi món đang mặc còn độ bền
  **mất 1**: vũ khí mất đúng 1 ở 96% số trận; nón, áo, nhẫn, giày, dây chuyền mất 1 ở 72%, 2 ở 22%, 3 trở lên ở 4%
  (1–2% không mất, chưa rõ vì sao). Nhẫn Luyện Ngục mất đúng 1, không thêm theo lượt quái ([luyen-nguc.md](luyen-nguc.md#độ-bền-nhẫn)).
- Thêm 1 theo xác suất: vũ khí `wear_skill_chance` = 10% cho mỗi lần dùng kỹ năng (game: +0,098 mỗi kỹ năng, +0,009
  mỗi lần đổi viên); các món khác bốc riêng `wear_hit_chance` = 4% cho mỗi lượt của quái (game: +0,031 đến 0,039 mỗi
  lượt quái; thua thêm ~0,25). Trung bình mỗi trận vũ khí mất ~1,08, món khác ~1,32, như game. Hai số ở `[battle]`.
- Xuống tới 10% độ bền tối đa (6/60) thì Notice "**X sắp hỏng, hãy sửa**" (1.500/1.503 câu của game đến đúng trận từ
  ≥ 7 xuống ≤ 6); về 0 thì "**X đã hỏng**" (1.497/1.497 câu đến đúng trận về 0).
- Món độ bền 0 **không cộng chỉ số** nào (HP bị giới hạn lại ngay) tới khi sửa [Đo Q6: món về 0 thì HP tối đa và sức
  đánh tụt ngay trận đó].
- Sửa: gói Repair cho 1 món về đầy, không tốn Xu, tốn `equip.hammers` Búa Sửa Chữa (`repair = true`). Số búa là `m` của
  mẫu món trong game gốc (`g` của `data/items.json`, client hiện "Cần m búa để sửa chữa",
  [inventory.md](../../../docs/app/inventory.md#theo-từng-loại-món);
  test `items_are_the_original_games` so từng món): mặc định 1; 5 cho đồ cấp 101 (nón, áo, vũ khí, nhẫn, giày, dây
  chuyền), cánh; 0 cho 4 nhẫn Luyện Ngục, sửa thì từ chối "Không thể sửa chữa". Không đủ búa (cộng mọi ô) thì từ chối
  "Cần m búa để sửa chữa", không trừ gì; đủ thì lấy từ ô số lớn nhất trước, hết ô thì sang ô kế dưới. `nơi` 0 là
  đồ đang mặc (như `c2s/48 (0, ô)` của game gốc), 1 là món trong túi (game có biến thể `c2s/48` 3 tham số, chưa đo).
  Món còn nguyên độ bền thì từ chối, khỏi mất búa (game chưa đo).
- Database (migration `0008_durability_exp_x2.sql`): cột `durability` của `equipment`, `bag_items`; món có từ trước
  coi như đầy (server chặn về tối đa lúc vào game), món không có độ bền lưu 0. Món dữ liệu hiện không có thì giữ nguyên
  độ bền, để khi món được khai lại không bị coi là hỏng.
