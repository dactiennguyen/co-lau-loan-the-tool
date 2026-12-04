# Plan: cấu hình đồ rơi, sự kiện và cửa hàng trên trang quản trị

Viết 30/11 cho một phiên làm việc khác. Đọc hết file này trước khi sửa code. Làm tiếp trên API và trang quản trị đã có
(commit `8718430`, [admin.md](../../game-server/docs/rules/admin.md), plan gốc [admin-api-plan.md](admin-api-plan.md)).

## Mục tiêu

Quản trị viên xem và sửa được, **có hiệu lực ngay, không khởi động lại server**, còn nguyên sau khi khởi động lại:

1. **Đồ rơi**:
   - bảng theo nhóm cấp quái (`[[drop_band]]`);
   - đồ rơi thêm theo từng quái hay boss (`drops` của `[[mob]]`);
   - tỉ lệ phẩm chất đồ rơi (`[[gear.drop_quality]]`, hiện để trống: mọi đồ rơi là Hiếm).
2. **Sự kiện**:
   - % Xu khóa (đã có, nhưng mất khi khởi động lại);
   - thêm % EXP và % tỉ lệ rơi;
   - lịch bật, tắt tự động theo giờ Việt Nam.
3. **Cửa hàng**:
   - xem mỗi NPC bán gì, giá bao nhiêu, bằng tiền gì, giá cửa hàng mua lại;
   - sửa giá, đổi món, thêm hay bớt dòng, đổi loại tiền;
   - thêm hay xoá cửa hàng của một NPC;
   - sửa tỉ giá Đổi Lượng (`[luong_exchange]`).
4. Mọi lần sửa:
   - được kiểm tra trước khi áp dụng;
   - xem được trước khác gì so với hiện tại;
   - ghi vào lịch sử thao tác;
   - về lại được bản mặc định (`world.toml`) hay một bản cũ.

**Giai đoạn 5 (tuỳ chọn, hỏi người dùng trước):** lịch sử trận và nhặt đồ của người chơi, cùng màn thống kê tỉ lệ rơi thật
so với cấu hình.

Không thuộc plan này: nạp nóng cả `world.toml` (bản đồ, quái, nhiệm vụ), VIP, nhiều tài khoản admin có phân quyền,
chia khu.

## Hiện trạng (đọc trước)

**Dữ liệu và luật:**
- `world.toml` chỉ được đọc một lần lúc khởi động thành `Catalog`. `Shared.catalog: Arc<Catalog>` có khoảng 69 chỗ dùng
  trong `crates/server/src`. `tasks/boss.rs:129` giữ bản riêng (`shared.catalog.clone()`). `Catalog` có `Clone`.
- **Đồ rơi:** `game_core::ground::roll_with(cat, mob, rng, xu_khoa_percent)` (`crates/core/src/ground/mod.rs`):
  - trước hết `mob.drops` (rơi thêm riêng từng quái);
  - rồi bảng nhóm cấp quái `ground::band(cat, mob.level)`;
  - phẩm chất qua `gear::drop_quality`.
  - Kiểm tra: `ground::problems`, `gear::problems`. Luật và số đo: [drops.md](../../game-server/docs/rules/drops.md).
- **Cửa hàng:**
  - `cat.shops: Vec<ShopDef {id, npc, name, currency, rows: [ShopRowDef {slot, item, price, currency?}]}>`;
  - `cat.luong_exchange: ExchangeRules`;
  - kiểm tra ở `shops::problems` (`crates/core/src/shops/config.rs`): giá 1..=`XU_MAX`, món có thật, ô không trùng,
    giá Xu không thấp hơn giá cửa hàng mua lại;
  - gói Shop dựng từ `shops::of_npc(cat, npc)` mỗi lần mở (`packets/smith.rs`); Buy xử lý ở `handlers/smith.rs`.
  - Hiện có 14 cửa hàng ở 2 NPC: Lái Buôn có Vũ khí [Xu] và [Xu khóa], Dược phẩm, Cửa hàng [Lượng]; Bà Tư Hạnh có Nón,
    Giáp nam và nữ, Nhẫn, mỗi loại [Xu] và [Xu khóa]. Đổi Lượng: 50 Lượng lấy 50.000 Xu hay 55.000 Xu khóa. Giá và
    nguồn: [shops.md](../../game-server/docs/rules/shops.md).
- **Sự kiện:** `crates/server/src/events.rs`, `Events { xu_khoa_percent: AtomicU32 }`, đổi bằng `PUT /events`,
  **không lưu**.

**API và giao diện admin:**
- API ở `crates/server/src/admin/` (axum + utoipa, tiền tố `API_PREFIX = "/api/v1/admin"`, Swagger ở `/swagger`).
- Mọi lệnh ghi đi qua `done(&a, &actor, "<action>", target, request, result)` để ghi `admin_audit`.
- `admin.md` còn ghi đường dẫn `/admin/v1/...`: sửa tài liệu cho khớp code khi làm plan này.
- Giao diện `admin/`: React 19, antd 6, @tanstack/react-query, axios, zustand, react-router 7, recharts.
  - trang ở `admin/src/pages/<tên>/`, gọi API qua `admin/src/services/*.service.ts`;
  - có sẵn `pages/events/EventsPage.tsx`, `components/GameCells.tsx` (ô món kèm tên);
  - `npm run sample` chạy giao diện với dữ liệu mẫu (`admin/src/api/sample.ts`).

## Thiết kế

### Mặc định và bản sửa

- `world.toml` là **mặc định**. Bản admin sửa lưu trong database, **thay cả một mục**: cả bảng nhóm cấp quái, cả
  danh sách cửa hàng… Không trộn từng ô với nhau, để đọc là hiểu ngay đang chạy cái gì.
- Migration `0019_config.sql`:

  ```sql
  CREATE TABLE config_versions (
      id      BIGSERIAL PRIMARY KEY,
      key     TEXT   NOT NULL,       -- "drop_bands", "mob_drops", "drop_quality", "shops", "luong_exchange", "events"
      value   JSONB,                 -- NULL: về mặc định world.toml
      at      BIGINT NOT NULL,       -- ms Unix
      actor   TEXT   NOT NULL,
      note    TEXT
  );
  CREATE INDEX config_versions_key ON config_versions (key, id DESC);
  ```

  - Bản đang chạy của mỗi `key` là dòng mới nhất; giữ hết các dòng cũ để xem lịch sử và quay lại.
  - Trait mới `ConfigStore` (`crates/storage/src/config.rs`), cài cho `MemoryStore` và `PgStore`, thêm vào `Store`:
    `latest(key)`, `all_latest()`, `history(key, before_id, limit)`, `save(key, value, actor, note)`.
- Các struct cấu hình thêm `Serialize` (giữ `deny_unknown_fields`) để gửi ra JSON và lưu: `DropBand`, `DropRoll`,
  `Drop` (của quái), `QualityBand`, `ShopDef`, `ShopRowDef`, `ExchangeRules`.

### Đổi dữ liệu lúc đang chạy

- `Shared.catalog` đổi thành `Arc<CatalogCell>` (`crates/server/src/catalog_cell.rs`):
  - `RwLock<Arc<Catalog>>` với `load() -> Arc<Catalog>` (chỉ clone `Arc`);
  - `replace(new: Catalog)` gọi khi admin áp dụng.
  - Không thêm crate mới.
- **Mỗi gói xử lý gọi `load()` đúng một lần ở đầu**, rồi dùng bản đó tới hết. Nhờ vậy một trận, một lần mua, một lần
  nhặt luôn thấy một bản thống nhất. Sửa cả 69 chỗ dùng, việc làm theo khuôn.
- **Chỗ giữ catalog lâu:** `tasks/boss.rs` và các task trong `tasks/`, `Mobs`, `Ground`.
  - Đọc từng chỗ: nếu nó bốc đồ rơi, mở cửa hàng hay tính thưởng thì phải `load()` lại mỗi lần.
  - Nếu chỉ dùng bản đồ, quái, lịch (những thứ plan này không đổi) thì giữ nguyên được.
  - Ghi lại trong code chỗ nào đọc bản nào.
- **Áp dụng một bản sửa** (`crates/server/src/admin/config.rs`):
  1. parse JSON thành struct của core;
  2. clone `Catalog` hiện tại, thay đúng mục đó;
  3. chạy `Catalog::problems()` toàn bộ (bản gốc không có lỗi nào, nên mọi lỗi là do bản sửa);
  4. có lỗi thì trả 422 kèm danh sách, không đổi gì;
  5. không lỗi thì `ConfigStore::save` rồi `CatalogCell::replace`, ghi `admin_audit` (`config.<key>.set`).
- **`?dry_run=true`:** chạy bước 1–3, trả lỗi nếu có và phần khác biệt so với bản đang chạy (dòng thêm, bớt, đổi), không
  lưu gì. Giao diện luôn gọi dry run trước khi hiện nút Áp dụng.
- **Lúc khởi động** (`main.rs`):
  - đọc `world.toml`, rồi `all_latest()`, áp dụng từng bản sửa theo thứ tự `key`;
  - bản nào làm `problems()` có lỗi (ví dụ món đã bị xoá khỏi `world.toml`) thì **bỏ qua bản đó**, ghi log cảnh báo,
    server vẫn chạy;
  - `GET /config` báo `invalid: true` kèm lỗi để admin sửa.
- **Về mặc định:** `DELETE /config/<key>` lưu dòng `value = NULL`.
- **Quay lại bản cũ:** `POST /config/<key>/restore/{version_id}` áp dụng lại `value` của dòng đó (qua dry run như
  thường).

### Đồ rơi

- **Theo nhóm cấp quái** (`drop_bands`): cả `cat.drop_bands`. Kiểm như `ground::problems`:
  - khoảng cấp không chồng nhau, tăng dần;
  - `chance` trong 0..=1;
  - món có thật;
  - `min ≤ max`, không quá `MONEY_MAX` với tiền;
  - `quality` 0..=3.
- **Theo từng quái** (`mob_drops`): bảng `{mob_id: [Drop {item, qty, chance}]}` thay `drops` của các quái có trong bảng;
  quái không có trong bảng giữ `drops` của `world.toml`. Kiểm: quái có thật, tối đa `REWARD_ITEMS_MAX` dòng, món có
  thật, `chance` 0..=1.
- **Phẩm chất đồ rơi** (`drop_quality`): `gear.drop_quality` (`[{level, weights: [Thường, Hiếm, Quý, Sử Thi]}]`).
  Kiểm như `gear::problems`. Mặc định trống thì phẩm chất lấy theo dòng rơi.
- **Xem trước:** `GET /config/drops/preview?mob={id}` trả kỳ vọng mỗi trận thắng của quái đó. Tính trực tiếp từ bảng, không
  cần mô phỏng:
  - mỗi dòng: xác suất có, số lượng trung bình, các món có thể ra kèm xác suất;
  - Xu khóa trung bình đã nhân % sự kiện;
  - xác suất trận có ít nhất một món;
  - tỉ lệ phẩm chất.

  Trả cho cả bản đang chạy lẫn bản nháp (body tuỳ chọn), để màn hình so hai cột "trước, sau".

### Sự kiện

- `Events` thêm `exp_percent` và `drop_percent` (1–1000, mặc định 100):
  - `exp_percent` nhân EXP thắng trận ở chỗ tính thưởng của trận (tìm nơi dùng `reward`/`exp` trong
    `handlers/fight/`, áp sau mọi luật hiện có như x2 EXP của Tăng Kinh Nghiệm);
  - `drop_percent` nhân `chance` của mỗi dòng rơi, chặn ở 1,0, trừ dòng Xu khóa (đã có `xu_khoa_percent` riêng).
  - Truyền vào `ground::roll_with` như `xu_khoa_percent`.
- **Lưu** (`key = "events"`): `{base: {xu_khoa_percent, exp_percent, drop_percent}, schedule: [{id, name, start_ms,
  end_ms, xu_khoa_percent?, exp_percent?, drop_percent?}]}`.
- **Lịch:** task mới `tasks/events.rs`, chạy mỗi 30 giây.
  - Giá trị đang chạy = `base`, rồi lấy **lớn nhất** của các sự kiện trong lịch đang trong giờ.
  - Lúc một sự kiện bắt đầu và kết thúc thì `presence.announce` một câu ("Sự kiện X: Xu khóa gấp đôi tới 22:00").
  - Chuyển ms Unix sang giờ Việt Nam theo cách của `rules::Date`.
- `PUT /events` cũ giữ nguyên ý nghĩa (đổi `base`) nhưng giờ có lưu. Thêm:
  - `GET /events` trả `{base, schedule, active: [...], effective: {...}}`;
  - `POST /events/schedule`, `PUT /events/schedule/{id}`, `DELETE /events/schedule/{id}`.
  - Kiểm: `end > start`, không quá 31 ngày một sự kiện, giá trị 1–1000.

### Cửa hàng

- **Xem:** `GET /config/shops` trả mọi cửa hàng theo NPC (tên NPC, bản đồ). Mỗi dòng gồm:
  - ô, mã và tên món, loại món, cấp mặc, giới tính;
  - giá, loại tiền (của dòng hay của cửa hàng);
  - giá cửa hàng mua lại (`item.sell`), có ra trang bị có mã bốc riêng không (`shops::sells_rolled_gear`);
  - nguồn số: dòng nào giá đo ở game gốc, dòng nào đặt tay. Lấy từ chú thích của `tools/shops-from-docs.py` nếu tiện,
    không thì bỏ cột này.
- **Sửa:** `PUT /config/shops` (cả danh sách) và `PUT /config/shops/{id}` (một cửa hàng; server thay vào danh sách rồi
  đi đúng đường áp dụng chung).
  - Thêm cửa hàng: `POST /config/shops` với `npc` có thật, `id` mới.
  - Xoá: `DELETE /config/shops/{id}`.
  - Kiểm như `shops::problems`, thêm:
    - món trang bị thì số lượng mua chỉ 1;
    - cảnh báo (không chặn) khi giá thấp hơn 50% hay cao hơn 200% giá mặc định của dòng đó;
    - cảnh báo khi bán bằng Xu khóa món đang bán bằng Xu ở cửa hàng khác với giá thấp hơn.
- **Đổi Lượng:** `GET/PUT /config/exchange` (`luong`, `xu`, `xu_khoa`; 0 là tắt lựa chọn đó), kiểm như phần cuối
  `shops::problems`.
- **Người đang mở cửa hàng lúc admin đổi giá:**
  - gói Buy chỉ gửi `npc, shop, slot, qty`, không có giá, nên người đó có thể mua theo giá mới mà không biết;
  - thêm `shop_version: u64` vào `CatalogCell`, tăng mỗi lần `shops` đổi;
  - `Conn` nhớ version lúc gửi gói Shop; Buy thấy version khác thì từ chối bằng Notice "Cửa hàng vừa cập nhật, hãy mở
    lại" và gửi lại gói Shop. Không đổi byte nào của gói cũ.

### API (dưới `API_PREFIX`, mọi lệnh ghi có `?dry_run=true`)

| Đường dẫn | Việc |
|---|---|
| `GET /config` | mỗi `key`: có bản sửa không, version, lúc sửa, ai sửa, `invalid` + lỗi |
| `GET /config/{key}/history?before=&limit=` | các bản đã lưu, mới nhất trước |
| `POST /config/{key}/restore/{version}` | áp dụng lại một bản cũ |
| `DELETE /config/{key}` | về mặc định `world.toml` |
| `GET /config/drops` | `{bands, mob_drops, drop_quality}` đang chạy + mặc định |
| `PUT /config/drops/bands`, `PUT /config/drops/quality` | thay cả mục |
| `PUT /config/drops/mobs/{mob}`, `DELETE /config/drops/mobs/{mob}` | rơi thêm của một quái |
| `GET /config/drops/preview?mob=` (`POST` với bản nháp) | kỳ vọng mỗi trận thắng |
| `GET /config/shops`, `PUT /config/shops`, `GET/PUT/DELETE /config/shops/{id}`, `POST /config/shops` | cửa hàng |
| `GET/PUT /config/exchange` | Đổi Lượng |
| `GET/PUT /events`, `POST /events/schedule`, `PUT/DELETE /events/schedule/{id}` | sự kiện |

Thêm vào `ApiDoc` của utoipa (tag "Cấu hình"), để Swagger có đủ. Lỗi theo bảng của admin.md:
- 422 kèm `problems: [..]` khi kiểm tra không qua;
- 409 khi version gửi lên (`If-Match` hay trường `version`) khác bản đang chạy, tức hai admin cùng sửa.

### Giao diện (`admin/src/pages/`)

- **Đồ rơi** (`pages/drops/`), ba tab:
  - *Theo cấp quái*: bảng các nhóm (cấp từ – tới); mở một nhóm ra bảng dòng rơi (tỉ lệ %, món chọn từ `GET /items`
    có tìm kiếm và tên, số lượng từ – tới, phẩm chất). Thêm, xoá, nhân bản nhóm.
  - *Theo quái, boss*: chọn quái (`GET /mobs`), sửa dòng rơi thêm của nó.
  - *Phẩm chất*: theo mốc cấp quái, 4 thanh trọng số Thường, Hiếm, Quý, Sử Thi kèm % quy ra.
  - Ô "Xem trước" bên phải: chọn quái, thấy kỳ vọng mỗi trận, hai cột bản đang chạy và bản nháp; biểu đồ cột (recharts)
    cho Xu khóa và số món theo cấp quái.
- **Cửa hàng** (`pages/shops/`):
  - Bên trái: cây NPC → cửa hàng (tên, loại tiền, số dòng).
  - Bên phải: bảng dòng hàng (ô, món kèm icon nếu có, giá, tiền, giá mua lại, cảnh báo đỏ khi lỗi, vàng khi cảnh
    báo); kéo thả đổi thứ tự (đổi `slot` cho khớp), thêm và xoá dòng.
  - Khung Đổi Lượng ở cuối.
  - Có ô lọc "món nào đang bán ở đâu": gõ tên món, ra mọi cửa hàng có món đó và giá.
- **Sự kiện** (`pages/events/EventsPage.tsx` mở rộng):
  - ba ô % gốc;
  - bảng lịch (tên, bắt đầu, kết thúc, các %), trạng thái Đang chạy, Sắp tới, Đã qua;
  - dòng "Đang áp dụng" ở đầu.
- **Chung cho cả ba màn:**
  - sửa trên bản nháp trong trình duyệt;
  - nút **Kiểm tra** gọi dry run, hiện lỗi và phần khác biệt trong hộp xác nhận;
  - nút **Áp dụng**, có ô ghi chú;
  - nút **Về mặc định**, ngăn **Lịch sử** (các bản cũ, nút Quay lại bản này);
  - nhãn "Đang sửa so với mặc định" khi có bản sửa;
  - cảnh báo khi rời trang còn nháp chưa áp dụng.
- Thêm vào menu `layout/AdminLayout.tsx` và `routes/router.tsx`, services `adminConfig.service.ts`, dữ liệu mẫu trong
  `api/sample.ts`.

### Giai đoạn 5 (tuỳ chọn): lịch sử trận, nhặt đồ và thống kê rơi

- **Bảng `battle_log`:** `id, at, character_id, mob_id, spawn, map, level, mob_level, result, turns, ms, exp, xu_khoa,
  drops JSONB`.
- **Bảng `item_log`:** `id, at, character_id, item_id, qty, delta (+/-), source` (`drop`, `pickup`, `mail`, `shop`,
  `sell`, `craft`, `open`, `market`, `smith`, `quest`, `admin`…), `roll, quality, plus, balance_after`.
- Ghi qua một `mpsc` riêng, một task gom lô 200 dòng hay 1 giây rồi insert, để không làm chậm trận. Hàng đợi đầy thì bỏ
  và đếm (không chặn game).
- Giữ 60 ngày (`GAME_LOG_DAYS`); task dọn mỗi ngày. Chỉ mục `(character_id, at DESC)`.
- **API và giao diện:**
  - tab "Lịch sử" trong trang người chơi (trận, nhận và mất đồ, lọc theo nguồn);
  - màn "Thống kê rơi": theo nhóm cấp quái, tỉ lệ thật trong N ngày so với cấu hình, có khoảng tin cậy.

<a id="boss-bản-đồ-làm-sau"></a>

### Boss bản đồ (làm sau)

Server đã có boss bản đồ máu chung (`[[map_boss]]`, [boss.md](../../game-server/docs/rules/boss.md#boss-bản-đồ)): bật/tắt, khu, số con cùng lúc, máu, thời gian ra. Đồng hồ `tasks/map_boss.rs` đọc cấu hình từ `shared.cat()` mỗi 0,5 s, nên admin chỉ cần đổi catalog đang chạy là có hiệu lực, không khởi động lại. Việc còn lại cho admin:

1. **Lưu cấu hình** như các mục khác của bản sửa: thêm khoá `map_bosses` vào `game_core::tuning` (`Patch::MapBosses(Vec<MapBossDef>)`, `MapBossDef` đã có `Serialize`/`Deserialize`), `tuning::patched` thay `cat.map_bosses` rồi chạy `Catalog::problems` (đã kiểm spawn, boss, khu, count, hp, respawn_secs). Mặc định là bảng của `world.toml`; bản sửa lưu trong `ConfigStore` như đồ rơi, cửa hàng.
2. **API** (dưới `API_PREFIX`, ghi có `?dry_run=true`, ghi audit):
   - `GET /map-bosses`: mỗi boss một dòng: cấu hình (spawn, tên, bản đồ, enabled, zones, count, hp, respawn_secs) cộng trạng thái sống (`MapBosses::zones_of`, máu từng con `alive(spawn, zone)`, số người đang đánh `fighters.len()`, lúc con kế tiếp ra `next_spawn`).
   - `PUT /config/map_bosses`: thay cả bảng (như các khoá khác của `/config`).
   - `PATCH /map-bosses/{spawn}`: đổi một boss (`enabled`, `zones`, `count`, `hp`, `respawn_secs`), ghi vào bản sửa.
     Tắt boss là `enabled = false` (boss vẫn là boss bản đồ, không đánh được). Không có nút xoá dòng: bỏ hẳn một spawn khỏi bảng thì spawn đó thành quái thường đánh riêng có thưởng.
   - `POST /map-bosses/{spawn}/respawn`: cho các con đang chờ ra ngay (cần thêm `MapBosses::respawn_now(spawn)` đặt `pending` về bây giờ rồi `tasks::map_boss::refresh`).
3. **Giao diện** (`admin/src/pages/`): trang "Boss bản đồ" trong nhóm Boss và sự kiện: bảng 13 boss với công tắc bật/tắt, chọn khu (0–99, mặc định 0–9), số con, máu, thời gian ra (giây/phút), cột trạng thái (khu đang có con, máu còn / tối đa, người đang đánh, giờ con kế tiếp), nút "Ra ngay". Đổi xong hiện bản xem trước (`dry_run`) trước khi lưu.
4. **Test**: patch `map_bosses` sai (spawn không phải boss, khu ≥ 100, count > số khu) bị từ chối với câu của `map_problems`; tắt một boss qua API thì trong 0,5 s gói Mobs của khu có trạng thái 2; "Ra ngay" ra đủ con.

## Thứ tự làm

1. **Nền:** `config_versions` + `ConfigStore` (bộ nhớ và PostgreSQL), `CatalogCell` và sửa mọi chỗ dùng
   `shared.catalog`, áp dụng bản sửa lúc khởi động, `GET /config`, history, restore, delete. Chưa có màn hình.
   `cargo test` phải qua nguyên.
2. **Đồ rơi:** API + màn Đồ rơi + xem trước.
3. **Cửa hàng:** API + màn Cửa hàng + `shop_version` cho Buy.
4. **Sự kiện:** `exp_percent`, `drop_percent`, lưu, lịch, thông báo; mở rộng màn Sự kiện.
5. **Tuỳ chọn:** lịch sử và thống kê (hỏi người dùng trước khi làm).

Mỗi bước: test, tài liệu, kiểm tra như mục dưới, rồi báo người dùng.

## Test

- **Core:**
  - `Serialize` rồi `Deserialize` lại ra đúng struct (đồ rơi, cửa hàng);
  - kiểm tra mới của cửa hàng (trang bị số lượng 1, cảnh báo giá);
  - xem trước đồ rơi tính đúng kỳ vọng với một bảng nhỏ viết tay;
  - `drop_percent` chặn ở 1,0 và không đụng dòng Xu khóa;
  - `exp_percent` nhân EXP.
- **Server, router test bằng `oneshot`** như `admin/tests.rs`:
  - dry run không đổi gì;
  - 422 kèm `problems` (giá 0, món không có, nhóm cấp chồng nhau);
  - áp dụng xong thì `load()` thấy bản mới và `admin_audit` có dòng;
  - restore, về mặc định;
  - 409 khi version cũ;
  - khởi động với bản sửa lỗi thì bỏ qua và `GET /config` báo `invalid`.
- **TCP** (`tests/admin_config_http.rs`, `[[test]]` trong `tests/Cargo.toml`):
  - người chơi mở cửa hàng, admin đổi giá, Buy bị từ chối "Cửa hàng vừa cập nhật, hãy mở lại", mở lại thấy giá mới,
    mua trừ đúng tiền;
  - admin đặt một nhóm cấp rơi 100% một món, thắng một quái nhóm đó (seed cố định như các test trận), trên đất có món
    đó;
  - đặt `exp_percent` 200, thắng trận, EXP gấp đôi;
  - khởi động lại server (dựng lại `Shared` trên cùng store) thì bản sửa còn nguyên;
  - một luồng chạy trên PostgreSQL khi có `TEST_DATABASE_URL`.
- Test chụp byte cũ (`packets/snapshots.rs`) phải qua nguyên: không đổi byte nào của gói game.
- **Giao diện:** `npm run build` qua; `npm run sample` chụp ba màn ở rộng 1280 và hẹp 800.
- Tên nhân vật trong test tối đa 15 ký tự (`characters::NAME_MAX`).

## Tài liệu

- `game-server/docs/rules/admin.md`:
  - mục mới "Cấu hình": mặc định và bản sửa, dry run, version, khởi động với bản sửa lỗi, lịch sự kiện;
  - sửa tiền tố đường dẫn cho khớp `API_PREFIX`.
- [drops.md](../../game-server/docs/rules/drops.md), [shops.md](../../game-server/docs/rules/shops.md): một đoạn "số trong
  `world.toml` là mặc định; admin sửa được, bản đang chạy xem ở `GET /config/...`".
- `game-server/README.md` (bảng Luật, Việc tiếp theo), `admin/README.md` (màn mới).

## Kiểm tra trước khi xong mỗi giai đoạn

```bash
cd game-server
export RUSTUP_HOME=/Volumes/D/dev/rustup CARGO_HOME=/Volumes/D/dev/cargo PATH=/Volumes/D/dev/cargo/bin:$PATH
cargo fmt --all --check
cargo clippy --workspace --all-targets -- -D warnings
cargo test -q
TEST_DATABASE_URL="$(sed -n 's/^DATABASE_URL=//p' .env)" cargo test -q | sed -E 's#postgres://[^@]*@#postgres://***@#g'
cd ../admin && npm run build
```

## Quy tắc làm việc trong repo này

- Trả lời người dùng bằng tiếng Việt.
- **Không in** giá trị trong `.env` (mật khẩu PostgreSQL), `accounts.json`, token admin, token GitHub trong URL `origin`,
  email tác giả git. Đọc `DATABASE_URL` chỉ bằng lệnh `sed` ở trên, che `postgres://[^@]*@` khi in.
- Chỉ commit khi người dùng bảo; "commit" không có nghĩa là push.
- Commit bằng index tạm để không lấy file của phiên khác (phiên khác đang làm `games/`, `docs/app/`, `.claude/skills/`):
  `GIT_INDEX_FILE=<file tạm> git read-tree HEAD; GIT_INDEX_FILE=… git add -A -- game-server admin <file của mình>;
  GIT_INDEX_FILE=… git commit …`, rồi `git reset -q -- <các đường dẫn đó>` trên index thật.
- Repo công khai: quét diff tìm mật khẩu, token, tên nick trước khi commit. Không commit `admin/node_modules/`,
  `admin/dist/`.
- Không đăng nhập game thật, không chạy bot, không dùng điện thoại cho plan này.

## Câu hỏi cho người dùng trước khi làm

- Bản sửa lưu trong database (đề xuất), hay ghi thẳng vào `world.toml`? Database thì không đụng file trong repo; có thể
  thêm nút "Xuất TOML" để chép bản đang chạy vào repo khi muốn giữ lâu dài.
- Có cần báo cho người đang online khi giá cửa hàng đổi (thông báo chung), hay chỉ từ chối Buy như trên là đủ?
- Sự kiện chồng giờ nhau thì lấy số lớn nhất (đề xuất) hay cộng dồn?
- Làm luôn giai đoạn 5 (lịch sử và thống kê) hay để sau?

## Đợt 2 (03/12): các mục world.toml admin chưa sửa được

Giai đoạn 1–5 và Boss bản đồ ở trên đã xong. Đang sửa được lúc chạy 14 khoá `game_core::tuning::KEYS`: `maps`, `npcs`,
`portals`, `mobs`, `spawns`, `quests`, `drop_bands`, `mob_drops`, `drop_quality`, `shops`, `luong_exchange`,
`map_bosses`, `gift_codes`, `lucky_flip`. Đợt này thêm các phần còn lại, **cùng một khuôn**: một khoá mới trong `KEYS`,
một nhánh `Patch`, `tuning::patched` thay đúng mục rồi chạy `Catalog::problems`, lưu trong `config_versions`, có dry run,
lịch sử, quay lại, về mặc định, xuất TOML, audit `config.<key>.set`. Không đổi byte nào của gói game.

**Tiến độ 03/12:** việc 1 (trừ tab thống kê đập đồ), 2, 3, 5 xong: khoá `smith`, `crafts`, `welfare`, `daily`,
`world_bosses` và màn của chúng, cùng màn Lật hình ([admin.md](../../game-server/docs/rules/admin.md#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)).
Còn: tab thống kê đập đồ (việc 1.5), việc 4, 6, 7.

### Việc 1. Pháp sư: nâng cấp (đập đồ), luyện đá, tách đá (M) — làm trước

**Hiện trạng:** `[smith]` chỉ có `npc`. Mọi số nằm trong code (`core/src/smith/mod.rs`): `STEPS` 16 dòng (R `need`, `typed`,
trần `cap` %, phí Xu khóa nhẫn/áo/vũ khí, Lượng của Cẩn thận), `PLUS_MAX`, `UPGRADE_STONES_MAX`, `FUSE_MIN/MAX`,
`FUSE_MIN_RATE`, `CAREFUL_NUM/DEN`, bảng Tách đá `SPLIT_*`, `plus_cap(level)`. Client Online hỏi giá server
(`c2s/110` việc 0), nên đổi số ở server là client thấy ngay; chỉ `games/Assets/Games/Dev/MockSmith.cs` (offline) giữ bản
chép, không cần đổi.

1. **Đưa số ra `world.toml`:** `SmithRules` thêm `steps` (16 dòng như `Step`), `typed_factor` (16/25 áo, 11/4 vũ khí),
   `careful` (3/2), `upgrade_stones_max`, `fuse` (`min`, `max`, `min_rate`), `split` (3 bảng 7 số và luật từ +8),
   `plus_cap` (các khoảng cấp). `serde(default)` = đúng số hiện tại, để `world.toml` cũ vẫn chạy y nguyên; sinh lại bằng
   `tools/world-from-data.py`. Mọi hàm `smith::*` đọc từ `cat.smith` thay vì hằng. `PLUS_MAX` vẫn là hằng (giao thức,
   database, kiểm `plus` của admin dựa vào nó; +20 là việc 14 của roadmap).
2. **Kiểm** (`smith/config.rs::problems`): đúng `PLUS_MAX` dòng; `need > 0`; `cap` 1..=100 và không tăng theo cấp; phí
   ≤ 10⁹; `careful` > 1; `fuse.min ≤ fuse.max ≤ 24` (giới hạn ô của client); `min_rate` 0..=100; bảng tách đá không giảm.
3. **Khoá `smith`** (`Patch::Smith(SmithRules)`). Giữa "hỏi giá" và "bắt đầu" mà admin đổi số: lúc bắt đầu server tính
   lại theo bản mới (đã vậy vì mỗi gói `load()` một lần); test chứng minh.
4. **Màn "Pháp sư"** (nhóm Kinh tế): bảng 16 dòng sửa tại chỗ (R, trần %, ba phí, Lượng), cột tính sẵn "số Đá cấp 1 cần
   cho trần %" và "tỉ lệ với 1 viên Đá cấp N" để người sửa thấy hậu quả; khối luyện đá, tách đá, Cẩn thận. Xem trước
   (dry run) như các màn khác.
5. **Thống kê đập đồ** (cùng màn, tab thứ hai): từ `item_log` nguồn `smith` trong N ngày, theo từng +: số lần, thành
   công thật so với tỉ lệ đã báo cho người chơi, Xu khóa và đá đã đốt. Cần kiểm trước: `item_log` hiện có ghi lần thất bại
   và tỉ lệ lúc đập không; chưa có thì thêm cột vào dòng ghi (không đổi gói game).

### Việc 2. Chế tạo (S–M)

`[[craft]]` 16 công thức (nguyên liệu, Xu, cấp, `rate`, `output`, `fail_lose`, `quality`, `locked`, `repeat`). Client nhận
bảng qua `CraftList` (`c2s/160`) nên đổi ở server là đủ.

- Khoá `crafts` (`Patch::Crafts(Vec<CraftDef>)`), kiểm bằng `craft/config.rs::problems` sẵn có. Giữ `id` (client gửi mã
  công thức); xoá một công thức thì `Craft` cũ trả Notice như món không có.
- Màn "Chế tạo": bảng công thức, ô món (`GameCells`) cho nguyên liệu và kết quả, tỉ lệ, phí, cấp.
- Test TCP: admin đổi Xu của một công thức, `CraftList` mới thấy giá mới, chế trừ đúng Xu.

### Việc 3. Lật hình may mắn: màn hình (S)

API đã có (khoá `lucky_flip`), chỉ thiếu màn: vé, số lá mỗi lần, giới hạn ngày, bảng giải (trọng số, món, min–max) kèm cột
"% ra" tính từ trọng số và kỳ vọng mỗi vé.

### Việc 4. Trang bị: chỉ số theo +, phẩm chất, bộ (M)

`[gear]` (`quality_percent`, `shop_quality`, `element_match_percent`), `[[gear.plus]]` (32 dòng cộng chỉ số theo +),
`[[gear.kinds]]`, `[[gear.sets]]`, `[[gear.drop_quality]]` (đã có khoá `drop_quality`).

- Khoá `gear` thay cả `[gear]` trừ `drop_quality`. Kiểm bằng `gear/config.rs::problems`.
- **Cần kiểm trước:** chỉ số món người chơi thấy là server gửi (CharacterInfo, khối món) hay client tự tính từ
  `ItemCatalog.txt`. Client tự tính thì đổi ở đây làm số trên màn lệch với số thật: chỉ cho sửa phần server gửi, ghi rõ
  trong màn.
- Đổi xong, người đang online cần CharacterInfo mới (chỉ số đổi theo): gửi lại cho mọi người online, như `resend_mobs`.

### Việc 5. Phúc lợi, nhiệm vụ ngày, boss thế giới (S–M)

- Khoá `welfare` (`day`, `[[welfare.level]]`, `[[welfare.month]]`, `[[welfare.online]]`): quà điểm danh, thăng cấp,
  online. Màn: từng bảng với ô món.
- Khoá `daily` (`npc`, `per_day`, `reward_step`, `rewards`, `[[daily.quest]]`).
- Khoá `world_boss` (Bạch Hổ: máu, giờ mở `daily`, bậc, thưởng). Màn Boss đã có "Gọi ra ngay"; thêm nút sửa. Không đổi
  khi đang có phiên: từ chối 409 "Boss đang mở, chờ phiên kết thúc".

### Việc 6. Vật phẩm và kỹ năng (M, cẩn thận)

Client vẽ và mô tả món theo `ItemCatalog.txt` (tên, icon, mẫu chỉ số), kỹ năng theo `SkillTreeSpec`. Nên **không** cho
thêm, xoá món hay kỹ năng, không đổi tên, icon, loại.

- Khoá `items`: chỉ các trường server tự dùng: giá bán cho cửa hàng, xếp chồng tối đa (≤ số client chịu), `charm`,
  `transmute`, `stone`, hiệu ứng dùng (`use`), có bán Chợ trời được không. Danh sách trường chốt sau khi đọc
  `data/items.rs` và đối chiếu client.
- Khoá `skills`: sát thương, mana, hồi chiêu, nếu client không tự tính các số đó (đối chiếu `SkillTreeSpec`); số client
  hiện thì để chỉ xem.
- Màn "Vật phẩm" đã có ô tìm (`GET /items`): thêm cột sửa cho các trường trên.

### Việc 7. Công thức trận và nhân vật (chỉ xem + mô phỏng; sửa thì hỏi người dùng)

`[battle]` (lượt, nộ, chênh cấp, phòng thủ, né, chí mạng, EXP mỗi giọt) và `[character]` (điểm mỗi cấp, chỉ số theo
điểm) đổi cân bằng của cả game và của mọi bản ghi đã đo. Đề xuất: màn chỉ xem, và cho thử số nháp trong màn Mô phỏng
(`POST /sim/battle` nhận thêm `battle`/`character` nháp) mà không áp dụng. Có cho áp dụng lúc chạy không: hỏi chủ
project.

### Thứ tự, kiểm tra

1 Pháp sư → 3 Lật hình (nhỏ, xen vào) → 2 Chế tạo → 5 Phúc lợi/nhiệm vụ ngày/boss → 4 Trang bị → 6 Vật phẩm, kỹ năng →
7. Mỗi việc một commit (khi người dùng bảo), gồm:

- core: test `Serialize` rồi `Deserialize` ra đúng struct; `world.toml` không có mục mới vẫn ra đúng số cũ (test so với
  hằng cũ trước khi xoá hằng); bản sửa sai bị từ chối với đúng câu của `problems`.
- router test (`admin/tests.rs`): dry run không đổi gì, áp dụng thì `load()` thấy bản mới, audit có dòng, restore, về
  mặc định; `the_openapi_file_lists_every_route_and_is_up_to_date` (chạy `UPDATE_OPENAPI=1`).
- TCP (`tests/admin_config_http.rs`): một luồng người chơi thấy số mới (Pháp sư: hỏi giá ra phí mới; Chế tạo: giá mới;
  Phúc lợi: quà mới).
- `packets/snapshots.rs` và `tests/vectors/protocol.txt` không đổi.
- Giao diện: `npm run build`, `npm run sample` chụp màn mới ở 1280 và 800; `admin/src/api/sample.ts` có dữ liệu mẫu.
- Tài liệu: `docs/rules/admin.md` (khoá mới), luật của từng mục (`smith.md`, `craft.md`, `welfare.md`…: "số trong
  `world.toml` là mặc định, admin sửa được"), `admin/README.md`.
- Kiểm tra như mục "Kiểm tra trước khi xong mỗi giai đoạn" ở trên.

### Câu hỏi cho người dùng (đợt 2)

- Pháp sư: giữ trần % và phí hiện tại làm mặc định (đo từ game gốc) và chỉ cho admin chỉnh, hay muốn đổi luôn số mặc định?
- Công thức trận, chỉ số nhân vật: chỉ xem + thử trong mô phỏng, hay cho áp dụng lúc chạy?
- Có cần phân quyền (ví dụ chỉ một số tài khoản admin được sửa Pháp sư, trận) trước khi mở các khoá này không?

## Đợt 3 (04/12): báo lệch world.toml, Mở hộp, `[gear]`, quà lên cấp, vật phẩm

Viết 04/12. **Tiến độ:** việc 1–4 xong 04/12 (chưa commit, chờ người dùng); việc 0 làm riêng; việc 5 chưa làm. Cùng khuôn đợt 2: một khoá mới trong `game_core::tuning::KEYS`, một nhánh `Patch`, kiểm bằng
`Catalog::problems`, lưu trong `config_versions`, có dry run, lịch sử, quay lại, về mặc định, xuất TOML, audit
`config.<key>.set`. Không đổi byte nào của gói game, trừ khi ghi rõ.

**Đang sửa được (19 khoá):** `maps`, `npcs`, `portals`, `mobs`, `spawns`, `quests`, `drop_bands`, `mob_drops`,
`drop_quality`, `shops`, `luong_exchange`, `map_bosses`, `gift_codes`, `lucky_flip`, `smith`, `crafts`, `welfare`,
`daily`, `world_bosses`.

| Phần | Trên trang quản trị | Ghi chú |
|---|---|---|
| Cửa hàng (14 `[[shop]]`) | có, màn Cửa hàng | sửa ô, món, giá, tiền từng dòng, thêm/xoá cửa hàng, kéo đổi thứ tự, báo giá dưới giá bán lại. Phần `[[shop]]` sinh bằng `tools/shops-from-docs.py`: sinh lại sau khi admin đã lưu bản sửa thì bản sửa che dữ liệu mới (việc 0) |
| Đập đồ (`smith`) | có, màn Pháp sư | số mặc định trong code (`smith/config.rs`, `DEFAULT_STEPS`); từ 04/12 `[smith]` chép đủ (việc 4) |
| Mở hộp (11 `[[open]]`) | có, màn Mở hộp (04/12) | việc 1 |
| `[gear]` | có, màn Trang bị (04/12) | việc 2 (= việc 4 của đợt 2) |
| `[[level_mail]]` | có, màn Quà lên cấp (04/12) | việc 3 |
| `level_exp` | có, màn Bảng EXP lên cấp (05/12) | EXP cần mỗi cấp, số dòng là cấp tối đa; không hạ dưới cấp nhân vật cao nhất ([admin.md](../../game-server/docs/rules/admin.md#bảng-exp-chợ-trời)) |
| `[market]` | có, màn Luật Chợ trời (05/12) | phí, giờ, phí chợ, khoảng giá, số món mỗi người (trước 05/12 là hằng số trong code) |
| Vật phẩm (326 `[[item]]`) | chưa | client có `ItemCatalog.txt` riêng (việc 5) |

### Mặc định world.toml và bản sửa (đang chạy thế nào)

- Chưa có dòng nào trong `config_versions` cho một khoá thì server chạy đúng số trong `world.toml`. Màn hiện thẻ
  "Mặc định world.toml", nháp nạp từ đó.
- Lưu bản sửa thì dòng mới nhất (JSON cả mục) thay cả mục đó trong `Catalog`, kể cả sau khi khởi động lại
  (`apply_saved`).
- Nút "Về mặc định" ghi một dòng `value = NULL`: server quay lại `world.toml` ngay, dòng đó nằm trong lịch sử, quay lại
  bản sửa cũ được.
- Chỗ yếu: bản sửa đã lưu là **bản chép cả mục** tại lúc lưu. Sau đó `world.toml` đổi (commit mới, sinh lại cửa hàng,
  thêm `epic_rate` của Chế tạo) thì server vẫn chạy bản chép cũ, không ai biết. Việc 0 sửa chỗ này.

### Việc 0. Báo lệch world.toml, chép mặc định vào nháp (S–M) — làm trước

**Tiến độ 04/12: xong, chưa commit** (một nhánh worktree riêng). Migration `0041_config_base_hash.sql`; dấu =
SHA-256 của `tuning::default_canonical` (`mob_drops` phủ đồ rơi mọi quái), tính ở `CatalogCell::default_hash`; cờ
`defaultChanged`, `baseUnknown` trong `GET /config` và `GET /config/{key}`; `POST /config/{key}/keep` (Giữ bản sửa,
audit `config.<key>.keep`); quay lại bản cũ giữ dấu của bản đó; `apply_saved` cảnh báo; ConfigBar có thẻ, So với mặc định
(dry run của Về mặc định), Chép mặc định vào nháp, Giữ bản sửa. Cùng đợt: menu cấu hình nhóm theo Thế giới / Kinh tế /
Phần thưởng / Sự kiện & Boss đọc từ `admin/src/config/pages.ts`, màn Tổng quan cấu hình `/config` (Kiểm world.toml chuyển
từ màn Sự kiện sang đây). Tài liệu: [admin.md](../../game-server/docs/rules/admin.md#báo-lệch-worldtoml). Chưa chạy trên
server thật.

1. **Ghi dấu mặc định lúc lưu:** thêm cột `base_hash TEXT` vào `config_versions` (migration mới): hash SHA-256 của JSON
   mục đó trong `world.toml` lúc lưu. Dòng cũ để `NULL` = không biết.
2. **API:** `GET /config/<key>` thêm `default_changed: bool` (bản đang chạy là bản sửa và `base_hash` khác hash mặc
   định hiện tại; `NULL` thì `false` và kèm `base_unknown: true`). `GET /config` (danh sách) cũng có cờ này để trang
   tổng quan đếm.
3. **Màn (ConfigBar):**
   - Thẻ đỏ "world.toml đã đổi sau bản sửa này" khi `default_changed`.
   - Nút **"So với mặc định"**: diff bản đang chạy với `world.toml` hiện tại (dùng lại khung diff của dry run).
   - Nút **"Chép mặc định vào nháp"**: nạp số `world.toml` hiện tại vào nháp mà chưa lưu, để sửa tiếp trên số mới
     rồi Áp dụng. Khác "Về mặc định" (lưu ngay `NULL`).
   - Nút "Giữ bản sửa": lưu lại đúng bản đang chạy với `base_hash` mới (tắt báo), ghi chú bắt buộc.
4. **Log lúc khởi động:** `apply_saved` ghi `warn` cho mỗi khoá có `default_changed`.
5. **Test:** core/admin: lưu → đổi mặc định trong test → cờ bật; "Giữ bản sửa" → cờ tắt; về mặc định → cờ tắt; dòng
   cũ `NULL` → `base_unknown`.

### Việc 1. Mở hộp (`open`) (M)

**Xong 04/12 (chưa commit).** Khoá `open`, kiểm thêm `weight > 0` từng quà, `max` ≤ xếp chồng, phí ≤ 10⁹; cảnh báo
`open::warnings` (quà hiếm gấp hơn 3 lần, kỳ vọng vượt phí; giá món theo `sell`, không có thì giá rẻ nhất ở cửa hàng
NPC, vì chỉ 4 món có `sell`); màn `/open` trong nhóm "Cấu hình" (cạnh các màn cấu hình khác, không có nhóm Kinh tế); test
mở hộp thật qua TCP (bộ nhớ và PostgreSQL). Chưa làm: tab "Thống kê mở hộp" (mục 5).

`[[open]]`: `item`, `fee`, `currency` (0 Xu, 1 Xu khóa, 2 Lượng), `level`, `gifts` (`weight`, `item`, `min`, `max`,
`gear`). Server bốc quà, client chỉ nhận kết quả: không cần sửa client.

1. **Khoá `open`** (`Patch::Open(Vec<OpenDef>)`), `Serialize` cho `OpenDef`, `OpenGift`, `GearGift`.
2. **Kiểm** (`open/config.rs::problems`, bổ sung nếu thiếu): món hộp có trong `[[item]]` và không trùng giữa hai hộp;
   mỗi quà đúng một trong `item`/`gear`; món quà có thật; `weight > 0`; `1 ≤ min ≤ max` và `max` ≤ xếp chồng của món;
   `currency` 0–2; `fee` ≤ 10⁹; quà trang bị có cấp, cấp +, phẩm chất hợp lệ (0..=3, + ≤ `PLUS_MAX`); hộp có ít nhất
   một quà.
3. **Màn "Mở hộp"** (nhóm Kinh tế):
   - Danh sách 11 hộp: tên hộp, phí, tiền, cấp, số quà.
   - Chi tiết: phí, tiền, cấp; bảng quà sửa tại chỗ: trọng số và cột **"% ra"** (trọng số ÷ tổng), món (`ItemSelect`),
     min–max, quà trang bị.
   - **Kỳ vọng mỗi lần mở:** Σ % × (min+max)/2 × giá bán lại (Xu khóa tính thẳng), so với phí mở. Quà trang bị
     tính theo giá bán lại của món mẫu, ghi "ước".
   - Cảnh báo (vàng, không chặn): % ra của một quà hiếm (trứng, đá cấp ≥ 5, trang bị Sử Thi) tăng quá 3 lần so với
     mặc định; kỳ vọng vượt phí.
4. **Test:** core lưu/đọc lại, từng lỗi kiểm; router: dry run, áp dụng, mở hộp thật trong test thấy bảng mới, về mặc
   định; `UPDATE_OPENAPI=1`; `admin/src/api/sample.ts` có dữ liệu mẫu; `tsc`.
5. **Sau (tuỳ chọn):** tab "Thống kê mở hộp" từ `item_log` nguồn mở hộp trong N ngày: số lần, % ra thật so với % đặt
   (như Thống kê rơi). Kiểm trước `item_log` có ghi đủ không.

### Việc 2. `[gear]` (S–M)

**Xong 04/12 (chưa commit).** Đã kiểm client Unity: không tự tính số nào của `[gear]` (`ItemDef` không có chỉ số, chỉ số
đến từ bản ghi món, CharacterInfo, GearBonus), nên mọi cột sửa được; màn chỉ khoá vị trí, bậc, tên chỉ số của dòng
`kinds`. Áp dụng / về mặc định / quay lại thì mọi kết nối đang trong game nhận lại CharacterInfo, Equipment, Bag,
Durability (sự kiện `Refresh` trong hàng đẩy của `Presence`, chạy trong vòng xử lý gói của kết nối). Cảnh báo khi đổi
`kinds`, `quality_percent`, `plus` (đổi chỉ số mọi món đã có).

`quality_percent`, `shop_quality`, `element_match_percent`, `[[gear.sets]]` (`need`, `attack_percent`, ...),
`[[gear.plus]]`, `[[gear.kinds]]`. `drop_quality` đã có khoá riêng, giữ nguyên.

- Khoá `gear` thay `[gear]` trừ `drop_quality`. Kiểm bằng `gear/config.rs::problems`.
- Client nhận chỉ số món và dòng đúng hệ / bộ cùng hệ từ server (protocol 3, `GearBonus` 152): đổi ở server là đủ.
  **Kiểm lại trước khi làm:** chỗ nào client còn tự tính từ `ItemCatalog.txt` (chỉ số theo +?) thì cột đó chỉ xem.
- Đổi xong gửi lại CharacterInfo cho mọi người online (như `resend_mobs`).
- Màn "Trang bị": 4 ô % theo phẩm chất, phẩm chất đồ cửa hàng, % đúng hệ, bảng bộ cùng hệ, bảng cộng theo +.

### Việc 3. Quà lên cấp (`level_mail`) (S)

**Xong 04/12 (chưa commit).** `LevelMail` chỉ có `level` và quà (`xu_khoa`, `items`): tiêu đề, nội dung thư là bản dịch
của server (`Quà đạt cấp N`), Xu/Lượng không có trong luật hiện tại, nên không thêm trường. Kiểm bằng `level::problems`.

- Khoá `level_mail`: bảng cấp → tiêu đề, nội dung, Xu/Xu khóa/Lượng, món. Kiểm: cấp không trùng, món có thật.
- Màn: bảng theo cấp, ô món như Phúc lợi. Người đã qua cấp đó không nhận lại.

### Việc 4. Số Pháp sư ra world.toml (S)

**Xong 04/12 (chưa commit).** `tools/smith-to-toml.py` chạy `cargo run -p game-core --example smith-defaults` và ghi
`[smith]` giữa hai dòng đánh dấu trong world.toml; test `the_world_smith_table_equals_the_code_defaults`. Hằng trong code
giữ nguyên (`serde(default)` vẫn dùng chúng).

- Ghi `DEFAULT_STEPS` và các số mặc định khác của `SmithRules` ra `[smith]` trong `world.toml` (sinh bằng script, không
  gõ tay). `serde(default)` giữ nguyên để file cũ vẫn chạy.
- Test: `world.toml` mới đọc ra đúng bằng `SmithRules::default()` cũ (so trước khi xoá hằng).
- Không đổi cách tính, không đổi tỉ lệ người chơi thấy.

### Việc 5. Vật phẩm (để sau)

Client vẽ và mô tả món theo `ItemCatalog.txt` (tên, mô tả, icon, chỉ số). Đổi các số đó ở server mà không phát hành
bản game mới thì người chơi thấy sai.

- **5a. Màn "Vật phẩm" chỉ xem** (S): tìm món (`GET /items` đã có), xem giá, giá bán lại, xếp chồng, công dụng, chỉ số;
  món đó có ở cửa hàng, hộp, công thức chế tạo, quái rơi nào. Làm lúc nào cũng được.
- **5b. Sửa trường chỉ server dùng** (M): giá bán lại, xếp chồng (≤ số client chịu), `use`, bán Chợ trời được không.
  Chốt danh sách sau khi đối chiếu client hiện số nào.
- **5c. Sửa tên, mô tả, chỉ số** (L): cần server gửi danh mục món cho client tải lúc vào game (cùng đường tải nội dung
  sau khi cài, roadmap việc 13). Chưa làm.

### Thứ tự, kiểm tra

0 → 1 → 2 → 3 → 4; 5a xen vào được; 5b, 5c để sau. Mỗi việc một commit (khi người dùng bảo). Kiểm như "Thứ tự, kiểm
tra" của đợt 2: test core, router, `UPDATE_OPENAPI=1`, `packets/snapshots.rs` và `tests/vectors/protocol.txt` không
đổi, `cargo fmt`, `clippy`, `tsc`, ảnh mẫu màn mới. Tài liệu: `docs/rules/admin.md` (khoá mới, cờ `default_changed`),
luật từng mục (`open.md`, `items.md` cho `[gear]`, `mail.md` cho quà lên cấp, `smith.md`: "số trong `world.toml` là mặc định, admin sửa được").

Bản sửa trên dev và production nằm ở hai database riêng: sửa xong trên dev, chốt số thì Xuất TOML, chép vào
`world.toml`, commit, rồi "Về mặc định" trên dev; production nhận qua deploy tay.
