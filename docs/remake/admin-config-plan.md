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
