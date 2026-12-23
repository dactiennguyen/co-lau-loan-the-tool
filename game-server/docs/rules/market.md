# Chợ trời

Thay mục "Chợ trời" của README cũ. Luật thuần ở `crates/core/src/market/`, lưu trữ (transaction, khoá dòng) ở `crates/storage/src/market.rs`, `memory/market.rs`, `postgres/market.rs`, gói ở `crates/server/src/handlers/market.rs` và `crates/server/src/packets/market/` (gói 90–96), việc trả món hết hạn ở `crates/server/src/tasks/market.rs`.

Mẫu là Chợ trời của Ngọc Nga (NPC 104, M1) trong game gốc ([14-npc](../../../docs/app/events/14-npc.md#ngọc-nga-chợ-trời) và các mục sau: bố cục, Mua, Đăng bán, Thu hồi, Gia hạn). Tiền bán được và món hết hạn về [Hòm thư](mail.md).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Mở chợ | Nút Chợ trời của thanh công cụ mở thẳng, ở bản đồ nào cũng được (Tiheo2 ở M2 xem, mua được); Ngọc Nga chỉ mở cùng cửa sổ [Đo CT1, NP1] | không cần đứng gần NPC nào, ở bản đồ nào cũng được, cả xem, đăng bán, mua, thu hồi, gia hạn. Đang trong trận thì chỉ xem |
| Luật bán | Chữ `s2c/1192` loại 0: "Phí đăng bán 1.000 Xu, bán trong 24 giờ, phí chợ 5% khi bán được. Tiền bán được và vật phẩm hết hạn gửi về hộp thư." | đúng chữ đó với số của `[market]` đang chạy (`market::rules`, [Cấu hình](#cấu-hình)) |
| Đăng bán | Phí 1.000 Xu, bán 24 giờ, giá Xu cho cả lần đăng (không phải giá mỗi cái), tối đa 100.000.000; món đã khoá: "Vật phẩm không thể rao bán!"; "Rao bán vật phẩm thành công" [Đo CT1] | như vậy, cả số lượng (một phần chồng). Giá thấp nhất 1.000 Xu [Đoán: món rẻ nhất trong 592 món đúng 1.000; một trong hai số `a`, `b` của `s2c/116`]; mỗi người tối đa 20 món đang bán [Đoán]. Món rời túi và phí trừ trong cùng transaction |
| Mua | Túi đầy: "Rương đã đầy…", không mất Xu; mua được: Xu trừ, món vào túi **không khoá**, người mua đăng bán lại được ngay [Đo CT1, NP1] | như vậy, giữ độ bền, cấp cường hoá, hệ, phẩm chất. Không mua được món của chính mình [Đoán]. Món đã bán, thu hồi, hết hạn: "Vật phẩm không còn trên chợ" [Đoán chữ] |
| Tiền bán được | Thư Hệ Thống "Chợ trời: đã bán vật phẩm": "Thú cưng Slime x1 đã bán được 20.000 Xu. Phí chợ 5%: 1.000 Xu, thực nhận 19.000 Xu."; người bán online nhận thư mới ngay, Xu chỉ cộng khi nhận thư [Đo NP1] | đúng chữ đó; phí chợ làm tròn xuống [Đoán]. Thư gửi trong cùng transaction với lần mua |
| Thu hồi | Món về túi, "Đã nhận lại vật phẩm …", phí không hoàn [Đo CT1] | như vậy. Túi đầy thì món về hòm thư ("Chợ trời: thu hồi vật phẩm"), "Rương đã đầy, … đã gửi về hộp thư" [Đoán: game gốc chưa thử] |
| Gia hạn | 1.000 Xu, cộng 24 giờ vào hạn cũ, "Gia hạn vật phẩm thành công" [Đo NP1]; sau này bị đóng ("Chức năng gia hạn đang tạm đóng", 21/11) | có, như NP1; món đã hết hạn thì không gia hạn được |
| Hết hạn | Món hết hạn về hòm thư [luật bán của game gốc]; thư chưa đo | đồng hồ (mỗi 30 giây, chạy cùng `serve`) thôi bán món quá hạn và gửi thư "Chợ trời: vật phẩm hết hạn" mang món về [Đoán chữ]; món quá hạn không còn hiện ở các mục, vẫn hiện ở Đang bán tới khi về thư |
| Danh sách | 20 món mỗi trang, mới đăng trước; Đang bán là mục -1 [Đo CT1] | như vậy; Đang bán là mục 255 (`MINE`) |
| Tên người bán | chỉ ở khung chi tiết (dòng "Người bán") | thêm ở góc dưới phải từng thẻ trong danh sách (client, chủ game chọn 13/12); tên lấy lúc đăng bán (`seller_name`), gói MarketPage đã có sẵn nên server không đổi |
| Tiền của giá | chỉ Xu | Xu hay Kim, người bán chọn khi đăng: [Bán bằng Kim](#bán-bằng-kim) (khác game gốc) |

## Mục

Game gốc có 9 mục theo loại đồ và giới tính: Vũ Khí, Nón Nam, Nón Nữ, Giáp Nam, Giáp Nữ, Nhẫn, Vật Phẩm Khác, Đá Quý, Vật Dụng. Dữ liệu vật phẩm của bản làm lại không có giới tính, nên mục tính từ vật phẩm lúc đăng (`market::category_of`): 0 Vũ Khí, 1 Nón, 2 Giày, 3 Giáp, 4 Dây Chuyền, 5 Nhẫn (theo ô trang bị), 6 Vật Phẩm Khác, 7 Đá Quý (`stone > 0`), 8 Vật Dụng (có `use` hay là búa). Vẫn 9 mục, các mục 0, 1, 3, 5–8 giữ số của game gốc; hai mục Nữ thành Giày, Dây Chuyền (game gốc không có mục riêng cho hai ô này).

## Không bán hai lần

Mọi việc đổi túi, tiền chạy trong một transaction: khoá dòng nhân vật (`FOR NO KEY UPDATE`) rồi khoá dòng món (`FOR UPDATE`), ở mọi đường cùng thứ tự. Hai người cùng mua một món: người sau chờ, rồi thấy món không còn `status = 0` và nhận "Vật phẩm không còn trên chợ" (có test trên PostgreSQL). Việc trả món hết hạn lấy món bằng `FOR UPDATE SKIP LOCKED` (món đang có người mua thì để lần sau). Khoá dòng nhân vật là `NO KEY UPDATE` để thư gửi cho người bán (khoá ngoại tới dòng người bán) không thành khoá vòng với người bán đang thu hồi chính món đó.

## Bán bằng Kim

**Khác game gốc, chủ game chọn 13/12.** Game gốc chỉ bán bằng Xu. Ở bản làm lại người bán chọn Xu hay Kim (tiền Lượng của game
gốc, đổi tên 09/12; code và database vẫn gọi `kim`) cho từng lần đăng. Mặc định Xu.

| Luật | Server |
|---|---|
| Chọn tiền | byte tiền của MarketSell: 0 Xu, 2 Kim (mã `wallet::Currency`; 1 Xu khóa không bán được, `market::sellable`). Mã khác 0, 2: Notice "Chỉ rao bán được bằng Xu hoặc Kim"; thiếu byte là gói sai (đóng kết nối như mọi gói sai) |
| Bật, tắt | `kim_enabled` (mặc định bật). Tắt: tin Kim mới bị từ chối bằng Notice "Chợ trời đang tạm ngừng rao bán bằng Kim", client ẩn ô chọn; tin Kim đang bán vẫn mua, thu hồi, gia hạn được tới khi hết hạn |
| Khoảng giá | Kim có khoảng riêng `kim_price_min`–`kim_price_max` (mặc định 1–100.000, giá cả lần đăng). Ngoài khoảng: "Giá bán phải từ 1 tới 100.000 Kim" (`MarketError::BadPrice` mang tên tiền) |
| Phí đăng bán, gia hạn | vẫn `list_fee` bằng **Xu** dù bán bằng Kim; số món tối đa (`listings_max`) tính chung Xu và Kim |
| Mua | trừ Kim của người mua trong cùng transaction, cùng thứ tự khoá như mua bằng Xu (khoá dòng nhân vật rồi dòng món). Thiếu Kim: "Không đủ Kim để thực hiện" (`CommonError::NoMoney`). Món về túi **không khoá**, như mua bằng Xu |
| Tiền bán được | thư Hệ Thống như bán bằng Xu, tiền đính là Kim (`mails.kim`): "Kiếm x1 đã bán được 200 Kim. Phí chợ 5%: 10 Kim, thực nhận 190 Kim." Phí chợ Kim `kim_fee_percent` (mặc định 5), làm tròn xuống |
| Thu hồi, hết hạn, gỡ | như tin Xu (món về túi hay hòm thư) |
| Ghi kinh tế | như Xu: Kim người mua trả ghi nguồn `market`, Kim nhận qua thư ghi nguồn `mail` (so `Holdings` trước và sau, không cần code riêng); tab Thu nhập người chơi đã có Kim |

Database: migration **0069** `market_listings.currency SMALLINT NOT NULL DEFAULT 0 CHECK (currency IN (0, 2))`; tin cũ là Xu.
Lưu trữ: `market_list(…, price, currency, now)`; `Listing.currency`.

Gói (giao thức **17**, README bảng Giao thức):

- C2S MarketSell 92: `u8 ô túi, u16 số lượng, u64 giá, u8 tiền (0 Xu, 2 Kim)`. Vector: `040003000000000003a98002` = ô 4, 3 cái, 240.000, Kim.
- S2C MarketInfo 90: thêm ở cuối `u8 cho bán bằng Kim, u64 giá Kim thấp nhất, u64 giá Kim cao nhất, u8 phí chợ Kim %`. Câu luật
  (`market.rules`) vẫn chỉ nói Xu; client tự dựng dòng "Bán bằng Kim: phí chợ 5%, giá 1 – 100.000 Kim" khi chọn Kim.
- S2C MarketPage 91: mỗi món thêm `u8 tiền` ngay sau `u64 giá`.

Hello so khớp đúng phiên bản, nên **server và bản Game phải lên cùng lúc**: lên server (migration 0069 tự chạy khi server khởi
động) rồi phát hành bản Game giao thức 17 ngay; client cũ bị từ chối với "Phiên bản game đã cũ…". Admin cần lên cùng server
(trang Luật Chợ trời có 4 ô Kim, Giá Chợ trời chọn tiền). Bản sửa `market` đã lưu trên production (trước 13/12) không có 4 khoá
`kim_*`: vẫn đọc được, 4 khoá lấy mặc định (`#[serde(default)]`), không phải sửa override.

Client Unity: hộp Đăng bán có hàng "Bán bằng" Xu / Kim (chỉ khi `kim_enabled`), nhãn "Giá bán (Kim)", ô giá nhập tối đa số chữ
số của giá cao nhất, kiểm khoảng trên máy trước khi gửi (server kiểm lại). Dòng tin, bảng chi tiết dùng đồng Kim (`m-kim`) cho tin
Kim; câu hỏi Mua nói "… với giá 200 Kim?". Chế độ offline/mock có tin Kim.

Quản trị: tin rao bán có `currency` (`xu`/`kim`) và lọc theo tiền; Giá Chợ trời (`/stats/market?currency=`) xem từng loại tiền,
không trộn giá Xu với giá Kim; cảnh báo `same_ip` có thêm `marketKim`; mức Cao khi Xu ≥ `transfer_xu_day` hay Kim ≥ `transfer_kim_day` (13/12).

Test: `market::tests::kim_listings_use_their_own_range_fee_and_purse`, `price_sort_puts_xu_before_kim`,
`old_market_config_without_kim_fields_reads_with_defaults`, `tuning::tests::market_patch_replaces_the_rules_and_checks`;
`tests/mail_tcp.rs` `market_kim_over_tcp`, `kim_selling_can_be_turned_off` (cả PostgreSQL trong `mail_and_market_on_postgres`);
`tests/admin_config_http.rs`; Unity `HudMailMarketTests` (`Offline_buy_of_a_kim_listing_takes_kim`,
`Offline_price_sort_puts_xu_before_kim`, `Sell_dialog_rules_follow_the_chosen_currency`), `NetMailVectorTests`, `NetMailMarketTests`.

## Tìm và xếp

**Khác game gốc (yêu cầu người dùng 03/12).** Game gốc không có tìm theo tên, không có xếp theo giá: gói xin trang duy nhất
`c2s/1192` (`com.mh.sqnh.n(int,int)` 0x166b790 bản 1.1.2: `u8` luôn 0, `i32` mục, `i32` trang; bản 1.2.0 `sqnj.n157` giống hệt) không
có chuỗi tìm hay trường xếp, cửa sổ `com.g.e.sqdi` không có ô nhập nào (REA đủ ở [hud-windows.md](../../../docs/app/hud-windows.md#tìm-và-xếp-khác-game-gốc)).

Gói: C2S **MarketSearch 96** `u8 mục (0–8; 255 Đang bán), u16 trang (từ 1), u8 xếp, str tên[, u8 tiền]`; server trả MarketPage 91, bố cục
giữ nguyên. MarketPage 91 cũ không đổi (không lọc, mới đăng trước); client chỉ gửi 96 khi có từ khoá, lọc tiền hay xếp khác 0. Luật thuần ở
`crates/core/src/market/search.rs`.

| Luật | Server |
|---|---|
| Phạm vi | lọc trong mục đang chọn (255: Đang bán của mình, cả món vừa hết hạn chưa về thư) |
| Từ khoá | cắt dấu cách hai đầu; rỗng là không lọc; dài hơn 32 ký tự (`QUERY_MAX`, đếm ký tự Unicode) thì Notice "Từ khoá tìm tối đa 32 ký tự", không trả trang. Ô nhập của client giới hạn 32 |
| So khớp | chuỗi con trên tên vật phẩm trong catalog (`[[item]] name`), không phân biệt hoa thường và dấu: NFD, bỏ dấu kết hợp, chữ thường, đ/Đ thành d (`market::fold`). "kiem go", "KIẾM GỖ", "kiếm" đều thấy Kiếm gỗ |
| Lọc tiền (chủ game bảo 18/12) | byte cuối, không bắt buộc: không có là mọi loại tiền (client cũ), 0 chỉ tin Xu, 2 chỉ tin Kim; mã khác: Notice "Chỉ rao bán được bằng Xu hoặc Kim". Đi cùng từ khoá và cách xếp (`Filter.currency`). Giao thức giữ 17: **server lên trước, bản Game sau** (server cũ coi byte thừa là gói sai và đóng kết nối) |
| Cách lọc | handler tính danh sách mã vật phẩm khớp (`market::matching_items`) rồi đưa xuống store (`Filter`): Postgres `item_id = ANY($n)`, bộ nhớ lọc trong `Vec`. Không món nào khớp: trang rỗng, 1 trang |
| Xếp | 0 mới đăng trước (mã giảm dần, như cũ); 1 giá mỗi cái tăng; 2 giá mỗi cái giảm. Xếp theo giá (1, 2): **tin Xu trước rồi tin Kim**, mỗi nhóm theo giá mỗi cái (giá Xu và giá Kim không so với nhau; khoá xếp `(tiền, giá mỗi cái, mã)`, Postgres `ORDER BY currency, price / GREATEST(qty, 1)`); mới đăng trước thì không tách. Giá mỗi cái = giá cả lần đăng ÷ số lượng, làm tròn xuống (`unit_price`); bằng nhau thì mã giảm dần (mới trước). Postgres `price / GREATEST(qty, 1)` trên bigint, bộ nhớ tính y hệt (`sort_listings`). Mã xếp khác 0–2: Notice "Không có cách xếp này" |
| Trang | vẫn 20 món mỗi trang, `Page::bounds` trên số món **sau** khi lọc (trang ngoài khoảng về trang gần nhất) |
| Mục lạ, gói sai | như MarketPage 91: mục lạ thì Notice "Không có mục này"; thiếu trường hay thừa byte thì đóng kết nối |
| Trong trận | xem được như MarketPage |

Test: `market::tests::search_folds_case_and_marks`, `price_sort_uses_the_price_of_one_and_newest_on_ties`,
`memory::market::tests::search_filters_before_paging_and_sorts_by_price_of_one`, `currency_filter_counts_pages_after_filtering`, `tests/mail_tcp.rs`
`market_search_refuses_extra_bytes`, `market_search_over_tcp` (cũng
chạy trên PostgreSQL trong `mail_and_market_on_postgres` khi có `TEST_DATABASE_URL`).

## Cấu hình

Phí, số giờ, phí chợ, khoảng giá, số món mỗi người nằm trong `[market]` của `data/world.toml` (`market::MarketRules`,
`crates/core/src/market/config.rs`); không khai thì đúng số của bảng Luật ở trên. Trang quản trị sửa được lúc chạy (khoá
`market`, màn **Luật Chợ trời**, [admin.md](admin.md#bảng-exp-chợ-trời)).

| Trường | Mặc định | Kiểm (`market::problems`) | Dùng ở |
|---|---|---|---|
| `list_fee` | 1.000 | ≤ 10^12 | phí đăng bán và phí gia hạn (`list_item`, `extend`) |
| `list_hours` | 24 | 1–720 | hạn = lúc đăng + số giờ (storage `market_list`); gia hạn cộng số giờ vào hạn cũ (`extend`, storage `market_extend` nhận luật đang chạy) |
| `fee_percent` | 5 | 0–100 | phí chợ = giá × % / 100 làm tròn xuống (`MarketRules::fee`), tính **lúc bán được** (`sale_mail`) |
| `price_min`, `price_max` | 1.000, 100.000.000 | 1 ≤ min ≤ max ≤ 10^12 (cột `price > 0`, ô giá của client 13 chữ số) | `list_item` ("Giá bán phải từ … tới … Xu") |
| `listings_max` | 20 | 1–255 (gói gửi `u8`) | `list_item` (đếm cả món hết hạn chưa về thư, cả tin Kim) |
| `kim_enabled` | `true` | | cho đăng tin Kim (`list_item`); tắt không ảnh hưởng tin Kim đang bán |
| `kim_price_min`, `kim_price_max` | 1, 100.000 | 1 ≤ min ≤ max ≤ 10^12 | `list_item` với tiền Kim ("… Kim"); ô giá Kim của client theo số chữ số của max |
| `kim_fee_percent` | 5 | 0–100 | phí chợ của tin Kim (`MarketRules::fee(Kim, giá)`), tính lúc bán được |

MarketInfo (90) gửi `rules(&cat.market)` và đúng các số đó (`packets::market::info_body`). Client Unity dùng phí, số giờ, câu
luật, khoảng giá Xu và Kim, phí chợ Kim (`RemoteMailMarket.ApplyMarket`), không có số nào viết cứng (ngoài chế độ offline/mock). Đổi luật lúc chạy: món
đang bán giữ hạn, giá đã đăng; phí chợ mới tính cả cho món đăng trước đó khi bán được sau lúc lưu; người online nhận lại
MarketInfo.

Test: `market::tests::non_default_rules_are_used_everywhere` (giá, số món, phí đăng 300, phí chợ 10% làm tròn xuống, gia
hạn 1 giờ), `market_rules_are_checked`, `packets::market::tests::packets_read_back`, `tests/admin_config_http.rs`
`a_market_change_resends_the_rules_and_applies_to_the_next_listing`.

## Chưa có

Mục theo giới tính; các gói `c2s/1193`–`1195` chưa rõ nghĩa của game gốc (`1196`, `1197`, `1199` là bạn bè, xem [Bạn bè](friends.md)); lịch sử mua bán cho người chơi (dòng đã bán vẫn giữ trong database, `status`).
