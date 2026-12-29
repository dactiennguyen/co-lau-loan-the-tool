# Quy tắc viết code server

Áp dụng cho mọi code mới và mọi chỗ sửa trong `game-server/`. Mục "Thêm một tính năng mới" của README là các bước cụ thể;
file này là các luật mà các bước đó phải theo. Lời cho người chơi: [i18n.md](i18n.md).

## Tầng và hướng phụ thuộc

```
protocol (đọc/ghi gói) → core (luật game) → storage (Store) → server / admin → bin
                                └→ i18n (câu theo ngôn ngữ) → server / admin
```

| Crate | Được làm | Không được làm |
|---|---|---|
| `core` | Luật, công thức, kiểm dữ liệu world.toml, enum lời | Mạng, database, đọc đồng hồ hệ thống trong hàm luật, ghép câu cho người chơi |
| `i18n` | File câu `locales/`, hàm `tr`, test câu | Luật game |
| `storage` | Đọc/ghi database trong transaction | Luật game (gọi hàm của `core` thay vì viết lại) |
| `server` | Đọc gói, gọi luật qua `act()`, dịch lời, gửi gói | Luật game, câu viết thẳng trong code |
| `admin` | API quản trị | Như `server` |

## Hàm nghiệp vụ trong `core`

- Dạng chuẩn: `fn(cat: &Catalog, p: &mut Player, …, out: &mut Outcome) -> Result<T, GameError>`.
- Giờ là tham số (`now: u64`, mili giây Unix), không gọi `common::time::now_ms()` trong hàm luật, để test truyền được giờ cố định.
  Được có một hàm bọc mỏng gọi `now_ms()` cho server, như `inventory::use_item` bọc `use_item_at`.
- Từ chối thì trả lỗi và **không cần tự hoàn tác**: `act()` của server bỏ mọi thay đổi khi hàm trả `Err`.
- Đánh dấu phần đã đổi trong `out` (`bag_changed`, `character_changed`…) để server chỉ gửi lại các gói đó.
- Mỗi module chỉ để `pub` những hàm server hoặc nghiệp vụ khác cần; phần còn lại `pub(crate)` hay riêng.
- Đầu `mod.rs` có một dòng doc trỏ tới `docs/rules/<nghiệp vụ>.md`.

## Lời cho người chơi: enum, không viết câu

- Mỗi nghiệp vụ có `XxxError` (lỗi, từ chối) và `XxxNotice` (thông báo sau khi làm được) trong
  `crates/core/src/<nghiệp vụ>/messages.rs`. Mẫu: [inventory/messages.rs](../../crates/core/src/inventory/messages.rs).
- Mỗi enum cài trait `Msg` (`core::action`): `key()` trả khoá i18n `"<nghiệp vụ>.<tên>"`, `args()` trả tham số. Câu nằm ở
  `crates/i18n/locales/<nghiệp vụ>/vi.toml`.
- Biến thể mang **dữ liệu**, không mang câu: `NeedHammers { need: u32 }`, không phải `NeedHammers(String)`. Tên món, NPC, kỹ
  năng lấy từ world.toml nên là `String`.
- Một câu có hai dạng (ví dụ có số lượng và không có) thì hai biến thể (`Dropped`, `DroppedMany`), không chọn khoá theo giá trị
  của trường, vì test i18n chỉ thấy được biến thể.
- Lỗi dùng ở từ hai nghiệp vụ trở lên (chưa vào game, đang trong trận, ô túi trống, món không còn trong dữ liệu…) là
  `CommonError`. Chỉ gom câu **giống hệt từng ký tự**; câu gần giống thì để riêng (nhiều câu là lời đo từ game gốc).
- Thêm `XxxError` mới thì thêm biến thể vào `GameError` (`core/src/action/error.rs`) và `impl From<XxxError> for GameError`;
  thêm `XxxNotice` thì thêm vào `Notice` (`core/src/action/message.rs`). Thêm cả hai vào `all_messages()` trong
  `crates/i18n/src/tests.rs`.
- Server dịch ở biên: `notice_with(w, &msg)`, `refuse_with(w, conn, &msg)`, `fail_with(w, &msg)`, `bad_layout(w, "TênGói")`,
  hoặc `crate::text::tr(&msg)` khi câu nằm trong thân một gói. `act()` tự dịch lỗi và `send_outcome` tự dịch `out.notices`.
- Từ chối gói đang xử lý (gói của client không được làm và không có gói kết quả nào của nó) là `refuse_with`, không phải
  `notice_with`: Notice rồi gói Refused mang opcode, để client biết chắc đó là lời từ chối của gói nó gửi
  ([protocol.md](protocol.md#từ-chối-một-yêu-cầu)). `act()` tự làm khi luật trả lỗi. `notice_with` chỉ còn cho thông báo.

### Nghiệp vụ chưa chuyển

`GameError::Text(String)` và `Notice::Text(String)` giữ câu ghép sẵn của nghiệp vụ chưa chuyển, để chuyển dần từng nghiệp vụ mà
code vẫn chạy. **Code mới không dùng hai biến thể này.** Hàm cũ trả `Result<_, String>` vẫn gọi được trong closure của `act()`
bằng `?` hoặc `.map_err(GameError::from)`.

Chuyển một nghiệp vụ (mỗi nghiệp vụ một commit):
1. Tạo `messages.rs` với `XxxError`, `XxxNotice` cho mọi câu của nghiệp vụ; câu cũ chép **nguyên văn** vào `vi.toml`.
2. Đổi các hàm sang `Result<_, GameError>`, `Err(XxxError::… .into())`, `out.notices.push(XxxNotice::…)`.
3. Thêm enum vào `GameError` / `Notice`, `all_messages()` và một dòng vào `texts_unchanged` cho mỗi câu, với giá trị mẫu và câu
   cũ: test này chứng minh người chơi thấy y như trước.
4. Test của nghiệp vụ so enum (`assert_eq!(r, Err(E::HpFull.into()))`), không so câu.
5. `cargo test --workspace`: test TCP vẫn so câu qua gói tin và phải qua nguyên.

Câu có trong một lời khác (lý do bên trong một thông báo): để lời con là trường của biến thể và trả nó ở `Msg::nested()`;
`tr` dịch lời con cùng ngôn ngữ rồi đặt vào `%{tên}` (ví dụ `WelfareNotice::ClaimedSome { reason }`).

Tên tiền là `wallet::Currency` (lời `names.currency.*`), không phải chuỗi: trường `currency: Currency` trả ở `nested()`. Danh
sách nối bằng ", " (quà nhận được, kết quả lật thẻ) là `action::List<T>` dựng bằng `vec.into()`; tên là món trong world.toml
hay tên tiền thì dùng `action::Name`. Chữ phải ghi vào database (thư Hệ Thống: người gửi, tiêu đề, nội dung) thì hàm core
nhận `text: Translate` từ biên (server `crate::text::translate()`, admin `game_i18n::translate_vi()`) và dịch lúc tạo thư.

Đã chuyển: `CommonError` (gồm lỗi máy chủ, túi đầy, thiếu tiền, tiền đầy, đi gặp NPC), `CommonNotice` (lên cấp, kinh
nghiệm, chức năng chưa mở), `ProtocolError` (gồm opcode lạ), inventory, smith, gear (`Stat`, `StatLower`), mail, giftcode,
friends, chat, zones, shops (gồm tên cửa hàng, menu Đổi Kim), market (gồm lỗi, thư, storage `market::Done`), craft, ground,
open, ranking (gồm tên tab), battle/fight, boss, luyen_nguc, auto, mobs, daily, welfare, activity, lucky, quests, travel,
movement, helper dùng chung (`wallet`, `items`, `model::STATS`, `npc_menu::reach`), accounts và đăng ký/đăng nhập
(`AccountError`, `WebError` của `crates/public`), tạo nhân vật (`CharactersError`, tiêu đề hàng `OptionRow`), API quản trị
(`AdminError`, `AdminText`, mã lỗi `ErrorCode`: docs/rules/admin.md#lỗi).
Chưa là lời (cố ý): chữ dự phòng khi dữ liệu thiếu (`cat.map_name` "bản đồ {id}", `npc_menu::OK`), tên nút so với
world.toml (`npc_menu::KIM`, `GIFT`, `DAILY_LABEL`), tên lựa chọn trong `characters::options()` (dữ liệu như Unity
`CharacterOptionSet`), `presence::BUSY`/`KICK_*`, tên dòng NPC mặc định của `clan::camp::CampRules` ("Vào doanh trại",
"Rời doanh trại", "Binh pháp", "Quân nhu") và `clan::raid::RaidRules` ("Tiễu phỉ", "Vào ải") khi world.toml không khai (so
với dòng NPC như `npc_menu::KIM`).

## Số có nghĩa nghiệp vụ là enum

- Mã hệ, phẩm chất, vị trí món, tiền tệ, kênh chat… là enum (`core::common::{Element, Quality, ItemPlace}`,
  `wallet::Currency`, `chat::Channel`). Database, gói tin và world.toml vẫn lưu số: chỉ đổi `from_id` / `id()` ở chỗ đọc vào
  và ghi ra, trong luật luôn dùng enum.
- Kiểm cấu hình dùng enum (`Quality::is_valid_id(q)`), không viết `q > 3`.
- Enum có `#[derive(EnumIter)]` (strum) khi cần liệt kê mọi giá trị cho test.
- Tên hiển thị: có trong world.toml thì lấy từ `Catalog` (`cat.element_name(id)`, `cat.item_name(id)`); không có thì khoá
  `names.*` trong i18n (`names.quality.*`).
- Hằng số đo từ game gốc giữ là `const` trong code, kèm nhãn nguồn (`[Đo CR1]`); số cân bằng game đặt trong world.toml.

## Hàm dùng chung

Đặt ở **tầng thấp nhất** mà mọi chỗ dùng đều đã phụ thuộc vào. Chỉ tách khi đã có **từ ba chỗ** dùng giống nhau. Không tạo
crate hay module `utils`.

| Cần | Dùng | Ở |
|---|---|---|
| Đọc danh sách trong gói | `rd.list_u8(\|rd\| …)`, `rd.list_u16(…)` | `protocol/src/codec.rs` |
| Đọc cờ 0/1 | `rd.flag()` (giá trị khác là gói sai) | `protocol/src/codec.rs` |
| Gói sai bố cục | `bad_layout(w, "TênGói")` | `server/src/net.rs` |
| Báo lỗi rồi đóng kết nối | `fail_with(w, &msg)` | `server/src/net.rs` |
| Notice (thông báo) | `notice_with(w, &msg)` | `server/src/session.rs` |
| Từ chối gói đang xử lý (Notice + Refused) | `refuse_with(w, conn, &msg)`; `act()` tự gọi | `server/src/session.rs` |
| Chạy thao tác trong transaction | `act()`, `plain()` | `server/src/session.rs` |
| Ngày theo lịch, ngày giờ Việt Nam | `common::{Date, days_in_month}`, `Date::today_vn` | `core/src/common/date.rs` |
| Giờ, hằng mili giây | `common::time::{now_ms, SECOND_MS, MINUTE_MS, HOUR_MS, hours_minutes}` | `core/src/common/time.rs` |
| Mã hệ, phẩm chất, vị trí món | `common::{Element, Quality, ItemPlace}` | `core/src/common/kinds.rs` |
| Kết quả, lỗi, lời | `action::{Outcome, GameError, CommonError, Notice, Msg}` | `core/src/action/` |
| Dịch lời | `game_i18n::tr`, `crate::text::tr` (server) | `i18n/src/lib.rs` |

## Sự kiện

Một việc mà nghiệp vụ khác cần biết (thắng trận, dùng bình trong trận, nhặt Xu, nâng cấp thành công, nhận thưởng
nhiệm vụ ngày, vào Bạch Hổ, cộng điểm, học kỹ năng, mở bảng, tới bản đồ) là một biến thể của `core::events::GameEvent`.
Nơi làm ra việc gọi `events::apply(cat, p, &GameEvent::…, out)`, **không** gọi thẳng `quests::…`, `daily::…`,
`activity::…`. Không nhầm với `server::events` (lịch sự kiện của admin, docs/rules/admin.md#sự-kiện).

- Thứ tự gọi các bên theo dõi chỉ nằm ở `match` trong `events::apply` (core/src/events/mod.rs). Sau trận thắng:
  nhiệm vụ → nhiệm vụ ngày → điểm năng động (ngày lấy theo `welfare::day_of`). Lời vào `out` theo đúng thứ tự đó, sau lời
  của chính trận; test `a_win_reports_battle_then_quests_then_daily_then_activity` giữ thứ tự này.
- Sự kiện mang đủ dữ liệu cho mọi bên (`mob`, `dealt`, `rewarded`…); giờ (`now`, `today`) nằm trong biến thể cần nó.
- Thêm một bên theo dõi: thêm lời gọi vào nhánh của sự kiện trong `apply`, ở đúng chỗ trong thứ tự. Thêm một việc mới: thêm
  biến thể (có doc một dòng) rồi cho nơi làm ra việc gọi `apply`. Không gọi `apply` lồng vòng tròn (bên theo dõi chỉ được
  báo sự kiện khác, như nhiệm vụ ngày báo `DailyRewarded`).
- Còn gọi thẳng, có lý do: `activity::boss_due` (server hỏi trước, chỉ đọc, để khỏi ghi database khi đã tính),
  `quests::talk` và `quests::refresh` lúc đăng nhập (chính là thao tác của nhiệm vụ, không phải việc của nghiệp vụ khác).

## Test

- Unit test ở `tests.rs` cạnh module; test qua TCP ở crate `tests/`.
- Test nghiệp vụ so enum. Câu chữ chỉ được kiểm ở crate `i18n` (`texts_unchanged`) và ở test TCP.
- Không đổi byte của gói cũ: `packets/snapshots.rs` và `tests/vectors/protocol.txt` (test C# của Unity đọc cùng file) phải qua
  nguyên.
- Trước khi xong: `cargo fmt --all --check`, `cargo clippy --workspace --all-targets -- -D warnings`, `cargo test --workspace`
  (thêm `TEST_DATABASE_URL` nếu đụng database).

## Log

Log chỉ cho người vận hành, không dịch, không đưa vào i18n. Dùng `tracing` (`crates/bin` bật `tracing_subscriber`, ghi ra
stderr, mức theo `RUST_LOG`, mặc định `info`), không dùng `eprintln!`/`println!` trong crate thư viện (trừ test, `examples/`):

| Mức | Khi nào | Ví dụ |
|---|---|---|
| `error!` | thao tác hỏng, cần người xem: lỗi database, không ghi/lưu/gửi được, cổng dừng | `tracing::error!("[{peer}] lỗi database: {e:?}")` |
| `warn!` | lạ nhưng server vẫn chạy: cấu hình đáng ngờ, IP mở quá nhiều kết nối | `tracing::warn!("[{peer}] đóng: quá nhiều kết nối từ một IP")` |
| `info!` | việc bình thường đáng ghi: đăng ký, đăng nhập, vào game, trận, kết nối đóng, khởi động | `tracing::info!("[{peer}] đăng nhập {}", a.username)` |
| `debug!` | chi tiết chỉ cần khi dò lỗi (`RUST_LOG=debug`) | |

Dòng của một kết nối bắt đầu bằng `[{peer}]`, của API web `[web {ip}]`, của quản trị `[admin]`.

### Phiên dừng: `SessionError`

Hàm xử lý gói trong phiên trả `SessionResult` (`Result<(), SessionError>`, `crates/server/src/error.rs`); `Err` là đóng
kết nối, `net::serve` ghi lý do một dòng `info!`. `SessionError` không phải lời cho người chơi: câu cho client đi trong gói
Error trước (`fail_with(w, &ProtocolError::…)` → `SessionError::Refused`) hoặc gói Kicked (`Kicked`). Các lý do khác:
`Io` (socket lỗi), `WriteTimeout` (client không đọc), `Idle` (hết `IDLE`). Server đang dừng: phiên trả `Kicked` với câu
`ProtocolError::Maintenance` nhưng không gửi gói nào (câu chỉ vào lịch sử đăng nhập; đóng không kèm câu để client tự nối
lại; README.md, mục "Dừng server"). Lỗi database giữa phiên: ghi `error!`, gửi
`CommonError::ServerError` qua `fail_with`. Câu gửi client trước khi đóng (gói sai, quá nhanh, chưa Hello, chưa đăng
nhập, quá nhiều kết nối) là `ProtocolError`, không viết chuỗi trong `net.rs`, `router.rs`.

## Việc nền

- Việc chạy suốt đời server (vòng `loop` có đồng hồ) khởi động ở `net::start_tasks` bằng `Supervisor::forever("tên", …)`,
  không `tokio::spawn` trần: việc panic hay tự thoát thì server ghi `error!` có tên việc, dừng có trật tự và thoát mã khác
  0 để Docker chạy lại (README.md, mục "Dừng server"). Vì vậy hàm `run` của việc nền **không được `return`**: tính năng
  đang tắt thì bỏ qua vòng đó (`continue`), không thoát; việc không có gì để chạy với dữ liệu hiện tại (đồng hồ boss thế
  giới khi world.toml không có boss nào) thì `start_tasks` không khởi động nó.
- Việc ngắn chạy ở task riêng mà bỏ dở là mất dữ liệu (gửi thư quà, ghi một dòng lịch sử có thử lại) dùng
  `Shared::spawn_job`, không `tokio::spawn`: lúc dừng `serve` chờ nó xong. Task chỉ để báo tin, hẹn giờ thì `tokio::spawn`
  như thường.
- Việc đó bắt đầu bằng một bước **không làm lại được** (ghi dấu "đã gửi" trong database, lấy phần quà khỏi bộ nhớ) thì
  giữ dấu việc (`shared.shutdown.job()`) từ **trước** bước đó tới khi việc gửi đã là `spawn_job`: không thì server dừng
  đúng giữa hai bước sẽ thấy không còn việc nào và bỏ hẳn phần đó (`tasks/announce.rs`, `tasks/map_boss.rs::flush`).
- Việc nền chạy suốt đời server không `.lock().unwrap()` trên khoá `std::sync::Mutex` dùng chung với kết nối: một kết nối
  panic lúc giữ khoá làm khoá "nhiễm độc", việc nền panic theo và cả server dừng. Dùng
  `.lock().unwrap_or_else(|e| e.into_inner())` như các khoá khác của server.
- Dữ liệu chỉ nằm trong bộ nhớ của việc nền phải có đường ghi lúc dừng (`net::wind_down`) hay ghi rõ trong tài liệu là mất
  khi tắt ([storage.md](storage.md#dừng-server-và-sao-lưu)).
