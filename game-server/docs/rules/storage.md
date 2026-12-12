# Lưu trữ: bảng, transaction, thứ tự khoá, migration

Thay mục "Database" của README cũ, cùng đoạn "mỗi thao tác chạy trong `Store::update_player`" của mục "Nhiệm vụ". Code ở `crates/storage/`: trait `Store` (gồm `MailStore`, `MarketStore`, `RankingStore`), `MemoryStore` (`memory/`, cho test và chạy thử, mất khi tắt), `PgStore` (`postgres/`, sqlx). Luật nhận thư, mua bán ở game-core ([mail.md](mail.md), [market.md](market.md)); storage chỉ đọc, ghi và khoá.

## Migration

`crates/storage/migrations/0001_accounts_characters.sql` … `0038_metrics.sql` (không có 0009). `sqlx::migrate!` nhúng thư mục lúc biên dịch (`build.rs` báo cargo biên dịch lại khi thư mục đổi); `PgStore::connect` chạy các migration còn thiếu mỗi lần server khởi động. File đã chạy trên database thật thì không sửa (sqlx kiểm checksum), kể cả comment; đổi bảng bằng file mới.

`PgStore` mở tối đa `GAME_DB_CONNECTIONS` kết nối tới PostgreSQL (mặc định 10, production 20 trong `docker-compose.production.yml`; README.md, mục "Biến môi trường").

## Bảng

- `accounts`: `username` (khoá), họ tên, ngày sinh, email (trước 0025 là số điện thoại, cột `phone`), `salt` 16 byte, `hash` 32 byte, số vòng băm.
- `characters`: tài khoản, tên, hệ (1/2/4), cấp, EXP, HP, Xu, bản đồ, x, y, `appearance` 6 byte. Ràng buộc `characters_one_per_account` (một nhân vật mỗi tài khoản) và chỉ mục `characters_name` (tên không trùng, không phân biệt hoa thường). Server dựa vào tên hai ràng buộc này (lỗi 23505) để báo đúng lỗi khi hai người tạo cùng lúc.
- `bag_items`: mỗi dòng một ô có đồ (`character_id`, `slot` 0–41, từ 0022 là 0–89, `item_id`, `qty`). Nhân vật và túi khởi đầu được thêm trong cùng một transaction.
- `characters` (0004): điểm tiềm năng chưa cộng, điểm kỹ năng, điểm đã cộng vào 4 chỉ số. Nhân vật có trước được bù điểm của các cấp đã lên.
- `characters` (0005): 4 tiềm năng thành `p_power`, `p_agility`, `p_inner`, `p_vitality` (Cường Lực, Thân Pháp, Nội Lực, Thể Lực); điểm đã cộng được trả lại hết (`points = 4 × (cấp − 1)`) vì ý nghĩa đổi; bỏ cột `mp` (nội lực không giữ qua trận).
- `equipment`: đồ đang mặc (`character_id`, `slot` 0–5, `item_id`).
- `character_skills`: kỹ năng đã học (`character_id`, `skill_id`, `level`). 0006: bỏ 6 kỹ năng mẫu (mã dưới 1000), trả lại điểm đã tốn.
- `character_quests`: tiến độ nhiệm vụ (`character_id`, `quest_id`, `step`, `progress`, `done`). Chỉ lưu tiến độ; nội dung nhiệm vụ ở `data/world.toml`.
- 0007: xoá tiến độ 3 nhiệm vụ mẫu cũ, đưa mọi nhân vật về Làng Thanh Khê (1, 90, 640) khi nạp thế giới thật; 0011: xoá vật phẩm mẫu 5, 6 (đã bỏ khỏi `world.toml`) khỏi túi và đồ đang mặc. 0035: hai bình mẫu 1 (Bình máu nhỏ), 2 (Bình nội lực nhỏ) mà `start_items` cũ (29/11–02/12) phát cho mỗi nhân vật 10 bình thành bình thật của game cùng số lượng, 1 → 0 Hoàn Linh Dược, 2 → 10001 Kim Đan Dược, ở túi, thư, Thư đã gửi, Chợ trời: game gốc không có hai bình mẫu nên client không có icon, ô túi vẽ chữ thay hình. Kiếm gỗ (3), Áo vải (4) giữ nguyên.
- 0008: `durability` của món trong túi và đang mặc (món có trước coi như đầy; server chặn về độ bền tối đa của `world.toml` lúc vào game), `characters.exp_x2_until` (ms Unix, giờ trôi cả lúc offline).
- `character_daily` (0010): nhiệm vụ ngày, mỗi nhân vật một dòng: `day` (ngày giờ Việt Nam của các lượt đã nhận), `taken` (số lượt, kể cả lượt hủy), nhiệm vụ đang giữ (`quest_id`, NULL là không giữ), `quest_level` (cấp lúc nhận), `progress`, `target`. Chưa có dòng là chưa nhận lượt nào.
- 0012: `characters.xu_khoa`, `luong`; thuộc tính món `locked`, `plus` (0–16), `element`, `quality` (0–3) ở `bag_items` và `equipment`. Đồ đang mặc từ trước coi như đã khoá (game gốc khoá khi mặc lần đầu).
- `mails`, `mail_items` (0013): hòm thư. Mỗi thư thuộc một nhân vật (`id` tăng dần chung cả server), tiêu đề, nội dung, người gửi, `created_at`/`expires_at` (ms Unix, hạn có thể NULL), `read`, `claimed`, `xu`, `xu_khoa`, `luong`, `dedup_key` (duy nhất theo nhân vật khi có, chỉ mục `mails_dedup`); vật phẩm như ô túi (khoá, cấp, hệ, phẩm chất, độ bền).
- `market_listings` (0014): Chợ trời, mỗi dòng một lần đăng: người bán (mã, tên lúc đăng), mục, món (như ô túi, không khoá), giá, `listed_at`, `expires_at`, `status` (0 đang bán, 1 đã bán, 2 thu hồi, 3 hết hạn), `buyer_id`, `closed_at`. Dòng không bị xoá khi đóng.
- `character_welfare` (0015): Phúc lợi ([welfare.md](welfare.md)), mỗi nhân vật một dòng, đọc và ghi trong `update_player` như nhiệm vụ ngày: `checkin_month` (năm × 100 + tháng), `checkin_days` (bit ngày − 1), `month_claimed`, `level_claimed`, `online_claimed` (`INTEGER[]` mã mốc), `online_day`, `online_secs`. Tháng hay ngày đã lưu khác hôm nay thì coi như về 0, không cần việc chạy lúc 0 giờ. Chưa có dòng là chưa dùng Phúc lợi.
- 0016 (Bảng xếp hạng, [ranking.md](ranking.md#lưu-trữ)): `characters.level_reached_at` (ms, lúc đạt cấp hiện tại; nhân vật có trước: lúc tạo), `equip_plus` (tổng cấp cường hoá đồ đang mặc, chép từ `equipment`), `plus_reached_at` (ms); ba index theo thứ tự xếp. `update_player` ghi các cột này trong cùng transaction khi cấp hay tổng cấp cường hoá đổi.
- 0058 (BXH Danh vọng, [ranking.md](ranking.md#tab-danh-vọng)): `characters.fame_reached_at` (ms, lúc danh vọng đổi lần cuối; nhân vật có danh vọng từ trước: 0) và index `characters_rank_fame (fame DESC, fame_reached_at, id) WHERE fame > 0`. `update_player` ghi mốc trong cùng transaction khi cột `fame` (0057) đổi.
- `friends` (0020, [Bạn bè](friends.md)): `owner_id`, `friend_id` (cả hai khoá ngoại tới `characters`, `ON DELETE CASCADE`), `created_at` (ms). Khoá chính `(owner_id, friend_id)`, không cho tự kết bạn với mình. Một dòng là một chiều: `owner` có `friend` trong danh sách.
- `chat_blocks` (0043, [Người chơi khác](social.md)): `owner_id`, `blocked_id` (khoá ngoại tới `characters`, `ON DELETE CASCADE`), `created_at` (ms). Khoá chính `(owner_id, blocked_id)`, không tự chặn mình. Chỉ là danh sách: client tự ẩn tin.
- `character_titles` (0059, [Sổ danh hiệu](arena.md#danh-hiệu)): `character_id` (khoá ngoại tới `characters`, `ON DELETE CASCADE`), `title` (mã vật phẩm danh hiệu, > 0), `until_ms` (hạn, ms Unix). Khoá chính `(character_id, title)`: mỗi danh hiệu một dòng. Danh hiệu đang đeo vẫn ở `characters.title` (0 = không đeo); `characters.title_until` là bản chép hạn của dòng đang đeo, ghi cùng transaction, để dáng nhân vật và CharacterInfo không phải đọc sổ. Migration chép danh hiệu đang đeo của mọi nhân vật có `title > 0` (kể cả đã quá hạn: server xoá ở lần vào game kế tiếp) thành một dòng sổ. Đọc và ghi trong `update_player`: đọc bằng một câu lệnh riêng **sau** câu khoá dòng nhân vật, như túi và kỹ năng (truy vấn con trong chính câu `SELECT … FOR UPDATE` thấy sổ cũ khi câu đó phải chờ khoá: test `postgres_reads_the_title_book_after_waiting_for_the_row_lock`), ghi phần đổi như kỹ năng. Sổ thiếu dòng của danh hiệu đang đeo, hay hạn khác `title_until` (server giao thức 13 chỉ ghi hai cột của `characters`), thì lấy theo `characters` và tự ghi lại sổ ở thao tác kế tiếp (`titles::sync`).
- `reports` (0043, [Người chơi khác](social.md)): `reporter_id`, `target_id` (khoá ngoại, `ON DELETE CASCADE`), `reason` (0–3), `times`, `created_at`, `updated_at` (ms). Một dòng mỗi cặp: báo lại đổi lý do, giờ và tăng `times`. Chỉ trang quản trị đọc (`GET /reports`).
- `sent_mails`, `sent_mail_items` (0021, [Gửi thư](mail.md#gửi-thư)): Thư đã gửi. Mỗi thư người chơi gửi một dòng: `mail_id` (khoá chính, mã thư bên người nhận, không khoá ngoại vì người nhận xoá được thư), `sender_id` (`ON DELETE CASCADE`), `recipient_id` (`ON DELETE SET NULL`), `recipient_name` (tên lúc gửi), tiêu đề, nội dung, `created_at` (ms), `claimed` (đặt khi người nhận nhận quà, trong cùng transaction); chỉ mục `(sender_id, created_at DESC)` cho danh sách và đếm thư trong 24 giờ. Món như `mail_items`.
- 0022 ([Túi vải](items.md#túi-vải)): `characters.bag_extra` (ô túi mở thêm bằng Túi vải, 0…48; sức chứa = 42 + `bag_extra`), ràng buộc ô của `bag_items` thành 0…89. Nhân vật có trước giữ 42 ô. Đọc và ghi cùng các cột khác của `characters` trong `update_player`; hòm thư và Chợ trời đọc cột này trong `lock_purse` để biết túi còn chỗ không.
- 0023 ([Hòm thư](mail.md)): `mail_keys` (`character_id`, `dedup_key`), mọi khoá chống trùng thư đã dùng, không xoá theo thư. Trước đây chỉ có chỉ mục `mails_dedup`, xoá thư là mất khoá nên mã quà tặng nhập lại được sau khi xoá thư. Migration chép khoá của các thư đang có.
- 0024 ([Túi vải](items.md#túi-vải)): ràng buộc `bag_extra` là bội của 6.
- 0025 ([Tài khoản](accounts.md)): đổi cột `accounts.phone` thành `email` (đăng ký bằng Gmail). Tài khoản có trước giữ giá trị cũ.
- 0028 ([Lô mã quà tặng](giftcode.md#lô-mã)): `gift_batches` (`name`, `template` JSONB là `GiftCode` với `code` là tiền tố, `per_character`, `disabled`, `created_by`, `created_at`) và `gift_batch_codes` (`code` khoá chính, `batch_id` `ON DELETE CASCADE`, `used_by` `ON DELETE SET NULL`, `used_at`; đã dùng là `used_at` khác NULL). Chỉ mục `mail_keys (dedup_key)` để đếm tổng lượt của một mã. Nhận quà (`GiftStore::claim_gift`) chạy trong một transaction có `pg_advisory_xact_lock` theo khoá thư: mọi lần nhận cùng mã chạy lần lượt, đếm rồi thêm không bị chen giữa; mã của lô thì khoá thêm dòng mã (`FOR UPDATE`).
- 0029 ([Thú cưng](items.md#thú-cưng)): ô của `equipment` thành 0…6.
- 0032 ([Cánh](items.md#cánh)): ô của `equipment` thành 0…7.
- 0033 ([Ẩn Nón](items.md#ẩn-nón)): `characters.hide_hat` (BOOLEAN, mặc định FALSE).
- 0034 ([Thống kê mã quà tặng](admin.md#thống-kê-mã-quà-tặng)): `mail_keys.at` (BIGINT ms Unix, giờ dùng khoá; ghi lúc thêm thư có khoá). Dòng cũ lấy `created_at` của thư còn giữ, rồi `used_at` của mã lô; thư đã xoá thì để NULL. Chỉ mục `mail_keys (at)`.
- 0036 ([Đăng nhập quản trị](admin.md#bảo-mật)): `admin_refresh_tokens` (`account_id` → `admin_accounts` xoá theo, `family` = một lần đăng nhập, `token_hash` sha256 hex duy nhất, `created_at`, `expires_at`, `used_at`), refresh token của trang quản trị; access token là JWT không lưu.
- 0037 ([Vào bản đồ](movement.md#đáy-bản-đồ-vào-bản-đồ)): `characters.keep_spot` (BOOLEAN, mặc định FALSE), bật khi quản trị viên dời chỗ, lần đăng nhập kế tiếp đứng đúng chỗ đó rồi tắt.
- 0038 ([Số liệu vận hành](admin.md#số-liệu-vận-hành)): bảng `player_days` (ngày giờ Việt Nam, tài khoản, `signup`, `active`; khoá (day, username), xoá theo tài khoản; tài khoản có trước được thêm dòng đăng ký theo `created_at`) và `online_samples` (mốc ms, số người online; giữ 90 ngày).
- 0066 ([Quên mật khẩu](recover.md)): `email_settings` (một dòng `id = 1`: `enabled`, `api_key` nguyên văn vì server dùng để gọi Resend, `sender`, `updated_at`, `updated_by`). Không có dòng là chưa cấu hình.
- 0060 ([Thanh vàng](gold-bar.md)): `characters.gold_bar` (BIGINT ≥ 0, điểm của thanh, đọc và ghi cùng các cột khác của `characters` trong `update_player`); `gold_bar_accounts` (`username` khoá chính → `accounts` xoá theo, `first_day` DATE: ngày giờ Việt Nam tài khoản nhận thưởng lần đầu gần nhất, NULL là chưa; dòng này cũng là khoá của tài khoản lúc đổi thưởng); `gold_bar_log` (mỗi lần đổi một dòng, giữ mãi: `at` ms, `username`, `character_id`, `period_start` DATE, `tier` 1–2, `currency` 0–2, `amount`, `cap`, `bar_before`, `bar_after`; chỉ mục theo `at`, theo nhân vật, theo tài khoản). Chỉ trang quản trị đọc `gold_bar_log`.
- 0062 ([Thưởng mốc Lật hình](lucky.md#thưởng-mốc)): `character_welfare.lucky_event` (BIGINT ≥ 0, `event_start` của đợt đang đếm, ms Unix; 0 là chưa đếm đợt nào), `lucky_event_flips` (INTEGER ≥ 0, lượt lật thành công trong đợt), `lucky_sent` (`INTEGER[]`, id mốc đã gửi thư). Đọc và ghi cùng dòng Phúc lợi trong `update_player`; đợt khác `lucky_event` thì coi như 0 lượt, chưa gửi mốc nào. Thư mốc thêm vào `mails`/`mail_keys` trong cùng transaction (`Player::outbox`, mục dưới).
- 0061 ([Ken](shops.md#ken)): không thêm bảng hay cột. Đổi chữ trong các bản sửa cấu hình đã lưu (`config_versions`, mục `npcs` và `shops`, cả dòng lịch sử): dòng menu "Đổi lượng" thành "Đổi Ken" (chữ server so để mở Đổi Ken), "Cửa hàng [Lượng]" thành "Cửa hàng [Ken]".

Số ghi vào cột INTEGER, SMALLINT, BIGINT lớn quá thì bị chặn ở mức tối đa thay vì quấn thành số âm (`int`, `small`, `big`).

## Một thao tác, một transaction

Mỗi thao tác của người chơi chạy trong `Store::update_player`: đọc nhân vật, túi, đồ đang mặc, kỹ năng, nhiệm vụ, nhiệm vụ ngày, Phúc lợi, Sổ danh hiệu; chạy `f`; rồi lưu phần đã đổi, **trong một transaction**, có khoá dòng nhân vật (`SELECT … FOR UPDATE`). Túi, đồ đang mặc, kỹ năng, Sổ danh hiệu chỉ ghi phần đổi (`postgres/player.rs`): so theo ô (kỹ năng: theo mã), xoá các ô không còn bằng một `DELETE … = ANY`, thêm hay sửa các ô mới hoặc khác bằng một `INSERT … SELECT FROM UNNEST … ON CONFLICT DO UPDATE`. Nhặt một món là một câu lệnh, không phải xoá rồi ghi lại cả túi. Nhiệm vụ cũng gộp thành một câu lệnh. Hòm thư và Chợ trời ghi túi bằng cùng hàm (`save_bag`). Mỗi nhân vật chỉ một kết nối trong game ([multiplayer.md](multiplayer.md#mỗi-nhân-vật-một-kết-nối)); khoá dòng vẫn giữ cho hai thao tác cùng lúc trên một nhân vật không mất cái nào (có test trên PostgreSQL). `MemoryStore` giữ khoá `inner` suốt lúc chạy `f`, như transaction.

Thư gửi cùng thao tác: luật đặt thư Hệ Thống vào `Player::outbox` (`mail::Queued`: giờ gửi, thư; luôn rỗng khi tải), `save_player` thêm từng thư bằng `insert_mail` trên chính transaction đó (vẫn qua `mail_keys` nên cùng khoá thì không thêm), cùng commit với phần nhân vật: thưởng mốc Lật hình đánh dấu mốc đã gửi và thêm thư trong một bước, không mất, không trùng ([lucky.md](lucky.md#thưởng-mốc)). `MemoryStore` thêm vào `mail` sau khi ghi nhân vật, vẫn giữ `inner` (thứ tự khoá `inner` → `mail` như `send_mail`). Thư trong outbox chưa có mã: sau commit server đọc lại theo khoá (`MailStore::mail_by_key`) để gửi MailNew.

Phía server, `act` đặt vị trí server đang giữ vào nhân vật trước khi chạy `f`; `f` từ chối thì bỏ mọi thay đổi của nó, chỉ lưu vị trí. Lỗi database thì kết nối nhận Error "Lỗi máy chủ, thử lại sau" và bị đóng; nội dung lỗi chỉ ghi log.

**Lỗi database không có nghĩa là chưa ghi.** Commit có thể đã xong mà vẫn báo lỗi. Vì vậy nhặt đồ trên đất mà gặp lỗi database thì món không được trả về đất (kẻo thành hai món), và quà boss dùng khoá chống trùng để thử lại ([boss.md](boss.md#thư-quà)).

## Thứ tự khoá

PostgreSQL, ở mọi đường có cả hai:

1. Dòng nhân vật: `update_player` khoá `FOR UPDATE`; hòm thư, gửi thư và Chợ trời khoá `FOR NO KEY UPDATE` (`lock_purse`).
2. Rồi dòng thư (`FOR UPDATE`, theo `id` giảm dần) hay dòng món đang bán (`FOR UPDATE`).
3. Rồi dòng `sent_mails` (nhận quà đặt `claimed`); gửi thư chỉ thêm dòng mới.

Đổi thưởng thanh vàng (`GoldBarStore::gold_bar_exchange`, [gold-bar.md](gold-bar.md#lưu-và-khoá)): dòng nhân vật (`FOR UPDATE`, như `update_player`) rồi dòng `gold_bar_accounts` của tài khoản (`FOR UPDATE`); không đường nào khoá theo thứ tự ngược lại.

`FOR NO KEY UPDATE` chặn `update_player` và đường khác của cùng nhân vật như nhau, nhưng không chặn khoá ngoại (`KEY SHARE`) của thư mới gửi tới nhân vật đó. Nhờ vậy người mua (giữ dòng mình rồi dòng món) gửi thư tiền cho người bán đang thu hồi chính món đó (giữ dòng người bán, chờ dòng món) không thành khoá vòng; hai người gửi thư cho nhau cùng lúc (mỗi người giữ dòng mình, thư mới lấy `KEY SHARE` dòng người kia) cũng vậy.

Trả món hết hạn chỉ khoá dòng món, bằng `FOR UPDATE SKIP LOCKED` (món đang có người mua hay thu hồi thì để lần quét sau), mỗi lần 100 món một transaction; thư trả món chỉ lấy `KEY SHARE` trên dòng người bán.

`MemoryStore`: `inner` (nhân vật, trong `update_player`) → `market` → `mail`; đổi thưởng thanh vàng: `inner` → `gold_bar`. Gửi thư đi qua `update_player` để nhân vật không có thì báo lỗi như khoá ngoại của PostgreSQL. Gửi thư giữa người chơi tìm người nhận (khoá `inner` rồi thả) trước khi vào `update_player` của người gửi; Thư đã gửi nằm trong `mail`.

## Không nhận, không bán hai lần

Nhận quà thư và mua bán ở Chợ trời đều chạy trong một transaction theo thứ tự khoá trên; lần sau thấy thư đã nhận hay món không còn `status = 0` ([mail.md](mail.md#không-nhận-hai-lần), [market.md](market.md#không-bán-hai-lần), có test trên PostgreSQL). Thư Chợ trời gửi cho người bán nằm trong cùng transaction với lần mua (`insert_mail` trên transaction đang mở). Gửi lại thư cùng `dedup_key` thì không thêm thư.
