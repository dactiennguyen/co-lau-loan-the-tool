//! `Shared`, `Conn` và việc dùng chung `act`, `plain`, `send_outcome` (`docs/rules/storage.md`).

use tokio::sync::Semaphore;

use crate::limits::{Guard, Limits};
use crate::packets::character::{
    bag_body, bag_slots_body, costume_body, durability_body, effects_body, equipment_body,
    info_body, skills_body, BAG_SLOTS_MAX,
};
use crate::packets::map::map_graph_body;
use crate::packets::quests::{
    notice_body, npc_say_body, quest_done_body, quest_goals_body, quest_maps_body, quests_body,
    request_refused_body,
};
use crate::prelude::*;
use crate::presence::Presence;
use game_core::history::{self, Holdings};
use game_core::npc_menu;

/// Không nhận gói nào trong chừng này thì đóng kết nối. Client gốc gửi gói giữ kết nối mỗi 30 giây và tự coi là mất kết nối
/// sau 3 gói không trả lời (`docs/rules/limits.md#kết-nối`); 120 giây là 3 × 30 giây cộng thêm một nhịp, để máy tắt màn hình
/// một lúc vẫn còn phiên.
pub const IDLE: Duration = Duration::from_secs(120);

pub const MAX_LOGIN_FAILS: u32 = 5;
/// Gói Login bị chặn vì mã xác nhận (thiếu, sai, bản game cũ) quá chừng này lần trên một kết nối: server đóng kết nối
/// (docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập). Rộng hơn `MAX_LOGIN_FAILS` vì gõ nhầm mã là chuyện thường.
pub const MAX_CAPTCHA_FAILS: u32 = 20;
/// Gói Captcha (xin ảnh mã, cho đăng ký hay đăng nhập) quá chừng này lần trên một kết nối: server đóng kết nối. Người
/// thật bấm Đổi mã vài lần; một kết nối xin dồn dập là đang đốt số ảnh của cả IP.
pub const MAX_CAPTCHA_REQUESTS: u32 = 60;

pub const SERVER_NAME: &str = "game-server";

/// Ghi một gói lâu hơn thế này (client không đọc) thì đóng kết nối.
pub const WRITE_TIMEOUT: Duration = Duration::from_secs(10);

#[derive(Clone)]
pub struct Shared {
    pub store: Arc<dyn Store>,
    pub today: fn() -> Date,
    /// Số lần băm mật khẩu cùng lúc, tối đa bằng số nhân CPU: Login dồn dập chỉ xếp hàng, không chiếm hết CPU.
    pub hashing: Arc<Semaphore>,
    /// Dữ liệu thế giới đang chạy (đổi được lúc chạy); đọc bằng `cat()`.
    pub catalog: Arc<crate::CatalogCell>,
    pub layouts: Arc<Layouts>,
    pub walk_speed: u32,
    pub mobs: Arc<Mobs>,
    pub next_conn: Arc<AtomicU64>,
    pub seed: Option<u64>,
    pub presence: Arc<Presence>,
    pub limits: Arc<Guard>,
    pub bosses: Arc<crate::tasks::boss::Bosses>,
    /// Boss bản đồ máu chung (`[[map_boss]]`); `tasks::map_boss` đồng bộ theo cấu hình đang chạy.
    pub map_bosses: Arc<std::sync::Mutex<game_core::boss::MapBosses>>,
    pub ground: Arc<game_core::ground::Ground>,
    /// Sự kiện đổi được lúc chạy (% Xu rơi); mặc định theo `[ground]` của world.toml.
    pub events: Arc<crate::events::Events>,
    /// Top 100 của Bảng xếp hạng đã đọc, theo tab (`handlers/ranking.rs`).
    pub(crate) ranking: Arc<crate::handlers::ranking::Cache>,
    /// ms Unix của Phúc lợi (ngày, phút online); test thay bằng đồng hồ giả (`with_clock`).
    pub clock: fn() -> u64,
    /// Lịch sử trận và nhận, mất đồ (`history.rs`); `serve` chạy task ghi.
    pub history: Arc<crate::history::Recorder>,
    /// Đổi Xu của Điểm năng động đếm suất rồi đổi dưới khoá này (một server), nên cả server không quá `slots` mỗi tuần
    /// (`handlers/elder.rs`, docs/rules/activity.md).
    pub(crate) activity: Arc<tokio::sync::Mutex<()>>,
    /// Lời mời và trận Khiêu chiến đang đánh của cả server (`handlers/arena/`, docs/rules/arena.md).
    pub(crate) duels: Arc<crate::handlers::arena::Duels>,
    /// Quét cảnh báo bất thường (`alerts.rs`): một lần quét mỗi lúc, kết quả lần gần nhất.
    pub alerts: Arc<crate::alerts::Scanner>,
    /// Sổ sứ quân và lời mời (`handlers/clan.rs`, docs/rules/clan.md); `serve` nạp từ database.
    pub(crate) clans: Arc<crate::handlers::clan::Clans>,
    /// Tranh Bá Sứ Quân: sổ của buổi đang chạy, miễn PK, chỗ giữ (`handlers/clan/war.rs`, docs/rules/clan.md#tranh-bá-sứ-quân).
    pub(crate) clan_war: Arc<crate::handlers::clan::war::War>,
    /// Khoá webhook ủng hộ (trang quản trị hay `GAME_PUBLIC_DONATE_SECRET`): API công khai kiểm, trang quản trị đặt và
    /// xem (`donate.rs`); `apply_saved` nạp khoá đã lưu.
    pub donate_keys: Arc<crate::donate::WebhookKeys>,
    /// Gửi email và Quên mật khẩu (`email.rs`): cấu hình đặt trên trang quản trị, mã đặt lại; `apply_saved` nạp cấu hình.
    pub email: Arc<crate::email::Email>,
    /// Xác minh Gmail (`verify.rs`): luật đặt trên trang quản trị, mã đang chờ; `apply_saved` nạp luật.
    pub verify: Arc<crate::verify::Verify>,
    /// Chống lập nick (`register_guard.rs`): luật đặt trên trang quản trị, mã xác nhận đang chờ; `apply_saved` nạp luật.
    pub guard: Arc<crate::register_guard::Guard>,
    /// Lần gõ sai mật khẩu hiện tại khi đổi mật khẩu trong game, theo tài khoản (`handlers/security.rs`).
    pub(crate) wrong_passwords: Arc<std::sync::Mutex<game_core::verify::HourlySends<String>>>,
    /// Công tắc dừng server (`shutdown.rs`): `stop` thì `serve` thôi nhận kết nối, mọi kết nối rời game, lịch sử ghi nốt.
    pub shutdown: Arc<crate::shutdown::Shutdown>,
    /// Nhân vật vừa có giao dịch gửi Kim: phiên của họ đọc lại tổng tiền nạp của Mốc nạp (`handlers::topup::stale`).
    pub(crate) topup_stale: Arc<std::sync::Mutex<std::collections::HashSet<i64>>>,
}

impl Shared {
    pub fn new(store: Arc<dyn Store>) -> Self {
        Self::with_today(store, Date::today_vn).with_limits(Limits::default())
    }

    pub fn with_today(store: Arc<dyn Store>, today: fn() -> Date) -> Self {
        let cpus = std::thread::available_parallelism().map_or(2, |n| n.get());
        let catalog = Catalog::builtin();
        let email = Arc::new(crate::email::Email::with_store(store.clone()));
        Self {
            bosses: Arc::new(crate::tasks::boss::Bosses::new(
                &catalog,
                common::time::now_ms(),
            )),
            map_bosses: crate::tasks::map_boss::fresh(&catalog),
            ground: Arc::new(game_core::ground::Ground::new(catalog.ground)),
            events: Arc::new(crate::events::Events::new(catalog.ground.xu_percent)),
            store,
            today,
            hashing: Arc::new(Semaphore::new(cpus)),
            catalog: Arc::new(crate::CatalogCell::new(catalog)),
            // Thư mục data/maps lúc biên dịch; file chạy ở máy khác (Docker) không có thư mục đó thì để trống,
            // `main` nạp lại từ GAME_MAPS bằng `with_layouts`.
            layouts: Arc::new(Layouts::load(game_core::layout::DEFAULT_DIR).unwrap_or_default()),
            walk_speed: movement::WALK_SPEED,
            mobs: Arc::new(Mobs::default()),
            next_conn: Arc::new(AtomicU64::new(1)),
            seed: None,
            presence: Arc::new(Presence::default()),
            // Test dựng bằng hàm này: không giới hạn, trừ khi đặt bằng `with_limits`.
            limits: Arc::new(Guard::new(Limits::none())),
            ranking: Arc::new(crate::handlers::ranking::Cache::new(
                crate::handlers::ranking::CACHE_TTL,
            )),
            clock: common::time::now_ms,
            history: Arc::new(crate::history::Recorder::default()),
            activity: Arc::new(tokio::sync::Mutex::new(())),
            duels: Arc::default(),
            alerts: Arc::default(),
            clans: Arc::default(),
            clan_war: Arc::default(),
            donate_keys: Arc::default(),
            email,
            verify: Arc::default(),
            guard: Arc::default(),
            wrong_passwords: Arc::default(),
            shutdown: Arc::default(),
            topup_stale: Arc::default(),
        }
    }

    /// Chạy `job` ở task riêng như `tokio::spawn`, nhưng lúc dừng server `serve` chờ nó xong (tối đa
    /// `shutdown::FLUSH_WAIT`): việc ngắn mà bỏ dở là mất dữ liệu (thư quà đang gửi, lịch sử phiên boss).
    pub(crate) fn spawn_job<F>(&self, job: F)
    where
        F: std::future::Future<Output = ()> + Send + 'static,
    {
        let busy = self.shutdown.job();
        tokio::spawn(async move {
            job.await;
            drop(busy);
        });
    }

    /// Bảng xếp hạng đọc lại database sau chừng này (mặc định 30 giây; 0 là mỗi lần hỏi đều đọc).
    pub fn with_ranking_ttl(mut self, ttl: Duration) -> Self {
        self.ranking = Arc::new(crate::handlers::ranking::Cache::new(ttl));
        self
    }

    pub fn with_clock(mut self, clock: fn() -> u64) -> Self {
        self.clock = clock;
        self
    }

    pub fn with_limits(mut self, limits: Limits) -> Self {
        self.limits = Arc::new(Guard::new(limits));
        self
    }

    pub fn with_seed(mut self, seed: u64) -> Self {
        self.seed = Some(seed);
        self
    }

    pub fn with_walk_speed(mut self, speed: u32) -> Self {
        self.walk_speed = speed;
        self
    }

    pub fn with_layouts(mut self, layouts: Layouts) -> Self {
        self.layouts = Arc::new(layouts);
        self
    }

    /// Áp dụng cấu hình quản trị đã lưu (đồ rơi, cửa hàng…, sự kiện, khoá webhook ủng hộ) lúc khởi động; bản lỗi thì bỏ qua, trả câu cảnh
    /// báo để ghi log.
    pub async fn apply_saved(&self) -> Result<Vec<String>, game_storage::StoreError> {
        let mut w = self.catalog.apply_saved(self.store.as_ref()).await?;
        // `Ground` dựng từ world.toml trước khi có bản sửa: đưa về `[ground]` đang chạy (chưa có đồ nào trên đất).
        self.ground.set_rules(self.cat().ground);
        // Boss thế giới dựng phiên từ world.toml trước khi có bản sửa: đưa về bản đang chạy (chưa ai vào game).
        let (_, errors) = self
            .bosses
            .reconfigure(&self.cat(), common::time::now_ms(), true);
        w.extend(errors);
        w.extend(
            self.events
                .load_saved(self.store.as_ref(), (self.clock)())
                .await?,
        );
        crate::donate::load_webhook_key(self).await?;
        crate::email::load_settings(self).await?;
        crate::verify::load_settings(self).await?;
        crate::register_guard::load_settings(self).await?;
        Ok(w)
    }

    /// Bản dữ liệu đang chạy; giữ bản này tới hết việc đang làm (catalog_cell.rs).
    pub fn cat(&self) -> Arc<Catalog> {
        self.catalog.load()
    }

    pub fn with_catalog(mut self, catalog: Catalog) -> Self {
        self.bosses = Arc::new(crate::tasks::boss::Bosses::new(
            &catalog,
            common::time::now_ms(),
        ));
        self.map_bosses = crate::tasks::map_boss::fresh(&catalog);
        self.ground = Arc::new(game_core::ground::Ground::new(catalog.ground));
        self.events = Arc::new(crate::events::Events::new(catalog.ground.xu_percent));
        self.catalog = Arc::new(crate::CatalogCell::new(catalog));
        self
    }
}

#[derive(Default)]
pub(crate) struct Conn {
    pub(crate) id: u64,
    pub(crate) hello: bool,
    /// Giao thức client gửi trong Hello (lịch sử đăng nhập).
    pub(crate) protocol: Option<u16>,
    /// Máy client báo trong Hello (`docs/rules/device.md#mã-máy`): ghi vào mọi dòng lịch sử đăng nhập của kết nối, kể cả
    /// lần sai mật khẩu. `None`: client cũ không gửi.
    pub(crate) machine: Option<game_storage::LoginDevice>,
    /// Mã dòng lịch sử đăng nhập của lần đăng nhập đang dùng (`history::Recorder::new_session`): ghi thêm lúc vào game,
    /// lúc kết nối đóng.
    pub(crate) login_session: Option<i64>,
    pub(crate) user: Option<String>,
    /// Tài khoản vừa đăng nhập đúng trên kết nối này mà chưa xác minh Gmail (`handlers::verify`).
    pub(crate) verify: Option<String>,
    /// Client đã xin ảnh mã xác nhận trên kết nối này (bản game có ô mã, docs/rules/register-guard.md).
    pub(crate) captcha_asked: bool,
    /// Client có ô mã đăng nhập: đã xin ảnh đăng nhập hay đã gửi Login kèm mã, vé trên kết nối này.
    pub(crate) login_captcha_asked: bool,
    /// Số gói Login bị chặn vì mã xác nhận trên kết nối này.
    pub(crate) captcha_fails: u32,
    /// Số gói Captcha (xin ảnh) đã nhận trên kết nối này.
    pub(crate) captcha_requests: u32,
    /// Số ảnh mã riêng của kết nối đã cấp (`register_guard::FREE_IMAGES_PER_CONN`).
    pub(crate) free_images: u32,
    pub(crate) character_id: Option<i64>,
    pub(crate) pos: Option<Pos>,
    pub(crate) fight: Option<Fight>,
    /// Bản `[gear]` đổi lúc đang trong trận: gửi lại chỉ số khi trận xong (`handlers::gear::refresh`).
    pub(crate) gear_stale: bool,
    /// Lượt Tiễu phỉ kết thúc lúc đang trong trận: về Doanh Trại khi trận xong (`handlers::clan::raid::over`).
    pub(crate) raid_back: bool,
    pub(crate) login_fails: u32,
    /// Băm mật khẩu của tài khoản lúc đăng nhập hay đăng ký. EnterGame thấy khác (quản trị viên vừa đặt lại mật khẩu) thì
    /// bắt đăng nhập lại.
    pub(crate) login_hash: Option<[u8; 32]>,
    /// Mật khẩu vừa được chứng minh trên kết nối này (Login đúng, đăng ký xong, đổi mật khẩu trong game) và chưa đổi lấy mã
    /// ghi nhớ máy: RememberDevice được cấp đúng một mã (`handlers::remember`).
    pub(crate) can_remember: bool,
    /// Số gói ForgetDevice đã nhận trên kết nối này (`accounts::remember::FORGETS_PER_CONN`).
    pub(crate) forgets: u32,
    /// Ngày (`Date::days`) đã đánh dấu tài khoản vào game gần nhất (`tasks::metrics`).
    pub(crate) active_day: i64,
    pub(crate) session: Option<crate::presence::Session>,
    pub(crate) boss: Option<crate::handlers::boss::Link>,
    pub(crate) rng: Option<game_core::rng::Rng>,
    pub(crate) welfare: crate::handlers::welfare::Watch,
    pub(crate) spend: crate::handlers::spend::Watch,
    pub(crate) topup: crate::handlers::topup::Watch,
    pub(crate) snow: crate::handlers::snow::Watch,
    /// Hạn x2 EXP client đang đếm (`handlers::effects`).
    pub(crate) effects: crate::handlers::effects::Watch,
    /// Hạn sớm nhất trong Sổ danh hiệu (`handlers::titles`): tới hạn thì báo hết hạn ngay.
    pub(crate) titles: crate::handlers::titles::Watch,
    /// Đoạn tự động đang chạy (`handlers::auto`); None khi tắt hay tạm dừng.
    pub(crate) auto: Option<crate::handlers::auto::Run>,
    pub(crate) gift: game_core::giftcode::Guard,
    /// Lần đổi khu thành công gần nhất (`zones::SWITCH_GAP`).
    pub(crate) zone_switched: Option<std::time::Instant>,
    /// `CatalogCell::shop_version` lúc gửi gói Shop hay menu Đổi Kim gần nhất (0: chưa mở). Admin đổi cửa hàng sau
    /// đó thì Buy, Đổi Kim bị từ chối và client nhận bản mới (`handlers/smith.rs`).
    pub(crate) shop_version: u64,
    /// Mã gói đang xử lý (`router.rs`): nguồn của các dòng lịch sử đồ (`history::source`).
    pub(crate) op: u16,
    /// Opcode của gói client đang xử lý mà chưa báo Refused (`router.rs` đặt trước khi chuyển gói; `send_refused` lấy đi). `None`
    /// khi server tự làm việc (hết giờ lượt, các `watch`) hay gói này đã báo từ chối rồi: không gửi Refused nữa.
    pub(crate) request: Option<u16>,
    /// Đồ đang có sau lần `act` gần nhất. Lần sau thấy khác thì phần khác đã đổi ngoài `act` (Chợ trời, nhận thư
    /// đổi túi ngay trong database rồi mới gọi `act`), ghi lịch sử với nguồn của gói đang xử lý.
    pub(crate) held: Option<Holdings>,
    /// Hộp thoại NPC đang mở (`npc_menu`): TalkNpc đặt, NpcChoose đi tiếp hay xoá.
    pub(crate) npc_menu: Option<game_core::npc_menu::Open>,
    /// Trận Khiêu chiến đang đánh (`handlers/arena/`); trận với quái ở `fight`.
    pub(crate) duel: Option<crate::handlers::arena::Link>,
    /// Trận khiêu chiến của người khác đang xem (`handlers/arena/spectate.rs`).
    pub(crate) watch: Option<crate::handlers::arena::Viewing>,
    /// Bước đi bị chặn chưa ghi Nhật ký (`handlers::world::rejected`).
    pub(crate) rejects: movement::Rejects,
    pub(crate) run_meter: movement::pace::RunMeter,
    pub(crate) clock_meter: movement::pace::ClockMeter,
    /// Kiểm tra thiết bị của phiên vào game đang dùng (`handlers::device`): nhịp DeviceReport, cờ đã ghi cảnh báo, đã nhắc.
    pub(crate) device: game_core::device::Guard,
    /// App nguy hiểm (`handlers::package_guard`): đã mời so gói chưa, gói client báo, lần ghi `package_hits` gần nhất.
    pub(crate) packages: crate::handlers::package_guard::State,
    /// Mã máy đã băm trong DeviceReport đầu tiên của phiên vào game, rỗng khi client không đọc được; chưa báo thì là mã tạm của
    /// phiên (khoá đồ chỉ mở trên máy đã nhập mã: docs/rules/pin-lock.md).
    pub(crate) device_id: String,
}

impl Conn {
    /// Đang trong một trận: với quái, Khiêu chiến, hay đang xem trận của người khác (người xem bận như người đánh: không đi,
    /// không qua cổng, không được mời; docs/rules/arena.md#xem-trận).
    pub(crate) fn in_battle(&self) -> bool {
        self.fight.is_some() || self.duel.is_some() || self.watch.is_some()
    }

    /// Dòng lịch sử đăng nhập trong game của kết nối này: giao thức và máy lấy từ Hello.
    pub(crate) fn login_row(
        &self,
        at: u64,
        username: String,
        result: game_core::history::LoginResult,
        ip: std::net::IpAddr,
        session: Option<i64>,
    ) -> game_storage::LoginRow {
        let mut row = crate::history::login_row(
            at,
            username,
            game_core::history::LoginChannel::Game,
            result,
            ip,
            self.protocol,
            session,
        );
        row.device = self.machine.clone();
        row
    }
}

/// Quái và vé của một trận trong ải Tiễu phỉ hay ở khu Công thành (12 châu).
pub(crate) struct RaidFight {
    pub(crate) mob: game_core::data::MobDef,
    pub(crate) ticket: ClanTicket,
}

/// Vé của trận sứ quân: ải Tiễu phỉ / Phỉ tướng hay quái thủ thành của 12 châu.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) enum ClanTicket {
    Raid(game_core::clan::RaidTicket),
    Siege(game_core::clan::SiegeTicket),
}

pub(crate) struct Fight {
    pub(crate) battle: Battle,
    /// Hết giờ lượt của người chơi (chỉ có khi tới lượt người chơi).
    pub(crate) deadline: Option<Instant>,
    /// Giây mỗi lượt của trận này (`[battle] turn_secs` lúc vào trận): client đếm theo số gửi trong BattleStart, nên
    /// admin đổi `turn_secs` giữa trận thì trận đang đánh giữ số cũ, không mất lượt sớm hơn đồng hồ trên màn hình.
    pub(crate) turn: Duration,
    /// Số thứ tự gói trận server gửi gần nhất (0 lúc BattleStart, +1 mỗi BattleTurn, BattleCast, BattleItem, BattleSkip);
    /// nước, kỹ năng, bình của người chơi phải gửi lại đúng số này (docs/app/battle-screen.md#số-thứ-tự-gói-trận).
    pub(crate) seq: u32,
    pub(crate) boss: Option<u32>,
    /// Boss bản đồ máu chung: lần xuất hiện (`Instance::gen`) của con đang đánh ở khu `zone`.
    pub(crate) map_boss: Option<u32>,
    /// Khu của con quái (thả đúng bản của khu đó).
    pub(crate) zone: u8,
    /// Lúc vào trận (lịch sử trận).
    pub(crate) started: Instant,
    /// Lúc tới lượt người chơi (server gửi xong gói cuối); nước, kỹ năng, bình tới thì đo nhịp tay rồi xoá.
    pub(crate) ready: Option<Instant>,
    /// Nhịp tay đã đo, ms (tối đa `alerts::PACE_SAMPLES`; luật cảnh báo `fast_actions`).
    pub(crate) reacts: Vec<u32>,
    /// Hoạt cảnh tối thiểu (ms, `alerts::shown`) của từng lần đo trong `reacts`, cùng độ dài (luật `too_early`).
    pub(crate) floors: Vec<u32>,
    /// Tick hoạt cảnh tối thiểu đã gửi từ lần tới lượt trước; `ready` chuyển thành `floor`.
    pub(crate) shown: u32,
    /// Hoạt cảnh tối thiểu của lượt đang chờ, ms.
    pub(crate) floor: u32,
    /// Trận ở ải Tiễu phỉ: quái mang cấp người đánh (`clan::raid::mob_for`), thưởng theo `[clan_raid]`; vé lúc thách
    /// đấu (lượt, ải, quái) để trận thắng chỉ trừ đúng ải đã thách đấu.
    pub(crate) raid: Option<Box<RaidFight>>,
    pub(crate) trial: Option<Box<TrialFight>>,
}

/// Trận của Thập Nhị Ải.
#[derive(Clone)]
pub(crate) struct TrialFight {
    /// Sứ quân của ải (không có trong danh sách quái).
    pub(crate) mob: game_core::data::MobDef,
    /// `trials::Run::started` của lượt leo đã mở trận này.
    pub(crate) run: u64,
}

impl Fight {
    /// Tới lượt người chơi: bắt đầu đếm nhịp tay; hoạt cảnh đã gửi từ lần trước thành sàn của lượt này. Trận tính giờ
    /// không có sàn (đòn quái theo đồng hồ, không chờ lượt).
    pub(crate) fn ready(&mut self) {
        self.ready = Some(Instant::now());
        let ticks = std::mem::take(&mut self.shown);
        self.floor = if self.battle.timed {
            0
        } else {
            ticks.saturating_mul(game_core::alerts::shown::TICK_MS)
        };
    }

    /// Đã gửi xuống thêm chừng này tick hoạt cảnh tối thiểu (`alerts::shown`) trước lượt kế của người chơi.
    pub(crate) fn shown(&mut self, ticks: u32) {
        self.shown = self.shown.saturating_add(ticks);
    }

    /// Người chơi vừa đi (nước, kỹ năng, bình đúng `seq`): ghi nhịp tay từ lúc tới lượt và sàn của lượt đó.
    pub(crate) fn acted(&mut self) {
        if let Some(t) = self.ready.take() {
            if self.reacts.len() < game_core::alerts::PACE_SAMPLES {
                self.reacts
                    .push(t.elapsed().as_millis().min(u32::MAX as u128) as u32);
                self.floors.push(self.floor);
            }
        }
        self.floor = 0;
    }

    /// Nhịp tay của trận để ghi `battle_log`, đếm lần tới sớm với lề `margin_ms` (`[alerts] too_early_margin_ms`).
    pub(crate) fn pace(
        reacts: &[u32],
        floors: &[u32],
        margin_ms: u32,
    ) -> Option<game_core::alerts::Pace> {
        game_core::alerts::Pace::of(reacts).map(|p| p.with_early(reacts, floors, margin_ms))
    }
}

#[derive(Clone, Copy)]
pub(crate) struct Pos {
    pub(crate) map: u16,
    pub(crate) x: u16,
    pub(crate) y: u16,
    pub(crate) at: Instant,
    pub(crate) dirty: bool,
    /// Trạng thái di chuyển (`movement::state`) và hướng nhìn (0 trái, 1 phải) client gửi gần nhất.
    pub(crate) state: u8,
    pub(crate) facing: u8,
    /// Chân lúc đứng hay ở thang gần nhất (giới hạn độ cao nhảy).
    pub(crate) ground_y: u16,
    pub(crate) budget: movement::Budget,
    /// Lúc bắt đầu nhảy (giới hạn thời gian ở trạng thái nhảy lên).
    pub(crate) jump_at: Option<Instant>,
    pub(crate) lag: movement::pace::LagRun,
}

impl Pos {
    pub(crate) fn arrive(map: u16, x: u16, y: u16) -> Self {
        let now = Instant::now();
        Self {
            map,
            x,
            y,
            at: now,
            dirty: false,
            state: movement::state::STAND,
            facing: 1,
            ground_y: y,
            budget: movement::Budget::default(),
            jump_at: None,
            lag: movement::pace::LagRun::arrived(now),
        }
    }
}

/// Chỉ khi cỡ lưới khớp cỡ bản đồ trong `world.toml`; không thì chỉ kiểm biên và tốc độ.
pub(crate) fn physics<'a>(cat: &Catalog, layouts: &'a Layouts, map: u16) -> Option<&'a MapLayout> {
    let m = cat.map(map)?;
    layouts
        .get(map)
        .filter(|l| l.size() == (m.width as u32, m.height as u32))
}

pub fn land(cat: &Catalog, layouts: &Layouts, c: &mut Character) {
    if let Some(l) = physics(cat, layouts, c.map) {
        c.y = movement::drop_to_ground(l, c.x, c.y);
    }
}

/// Lúc đăng nhập, như game gốc: giữ x, đặt y ở mép trên bản đồ để client rơi xuống mặt đứng đầu tiên của cột (chỗ lưu
/// ở đáy bản đồ dưới nền, hay giữa không trung, không làm kẹt). Nhân vật chưa rời chỗ xuất hiện, hay vừa được quản trị
/// viên dời chỗ (`keep_spot`, chỉ một lần), thì vẫn đứng ở đó.
/// docs/rules/movement.md#đáy-bản-đồ-vào-bản-đồ
pub fn enter(cat: &Catalog, layouts: &Layouts, c: &mut Character) {
    land(cat, layouts, c);
    if std::mem::take(&mut c.keep_spot) {
        return;
    }
    let s = cat.start;
    let start_y =
        physics(cat, layouts, s.map).map_or(s.y, |l| movement::drop_to_ground(l, s.x, s.y));
    if (c.map, c.x, c.y) == (s.map, s.x, start_y) {
        return;
    }
    if physics(cat, layouts, c.map).is_some() && cat.inside(c.map, c.x, movement::ENTER_FEET_Y) {
        c.y = movement::ENTER_FEET_Y;
    }
}

pub(crate) async fn leave_game(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
    let char_id = conn.character_id;
    crate::handlers::world::flush_rejects(shared, conn);
    crate::handlers::fight::abandon(shared, conn, peer).await;
    crate::handlers::arena::abandon(shared, conn, peer).await;
    if let (Some(id), Some(pos)) = (conn.character_id, conn.pos) {
        if pos.dirty {
            let r = shared
                .store
                .update_player(
                    id,
                    Box::new(move |p| {
                        let c = &mut p.character;
                        (c.map, c.x, c.y) = (pos.map, pos.x, pos.y);
                    }),
                )
                .await;
            if let Err(e) = r {
                tracing::error!("[{peer}] không lưu được vị trí: {e:?}");
            }
        }
    }
    crate::handlers::welfare::leave(shared, conn, peer).await;
    conn.spend = Default::default();
    conn.topup = Default::default();
    conn.snow = Default::default();
    conn.effects = Default::default();
    conn.titles = Default::default();
    crate::handlers::auto::leave(shared, conn, peer).await;
    conn.character_id = None;
    conn.pos = None;
    conn.held = None;
    // Bỏ phiên sau khi đã lưu: kết nối mới của cùng nhân vật chờ việc này mới đọc nhân vật.
    conn.session = None;
    if let Some(id) = char_id {
        crate::handlers::arena::left(shared, id);
    }
}

/// `f` từ chối thì bỏ thay đổi của nó, gửi Notice với câu từ chối (rồi Refused, xem `refuse_with`) và trả `None`.
/// Lỗi của `f` là `GameError`. `Err` của `act`: phiên dừng (`SessionError`).
/// Lên cấp thì gửi thư quà các mốc vừa qua (docs/rules/mail.md#thư-quà-đạt-cấp).
pub(crate) async fn act<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    f: F,
) -> SessionResult<Option<(Player, Outcome)>>
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Catalog, &mut Player, &mut Outcome) -> Result<(), GameError> + Send,
{
    act_with(w, shared, conn, peer, true, f).await
}

/// Như `act`; `level_mail = false`: lên cấp không gửi thư quà mốc (lên cấp vì bảng EXP vừa đổi, như lúc vào game).
pub(crate) async fn act_with<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    level_mail: bool,
    f: F,
) -> SessionResult<Option<(Player, Outcome)>>
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Catalog, &mut Player, &mut Outcome) -> Result<(), GameError> + Send,
{
    let source = crate::history::source(conn.op);
    act_inner(w, shared, conn, peer, level_mail, source, f).await
}

/// Như `act`, ghi lịch sử đồ với nguồn `source` thay cho nguồn theo gói đang xử lý (việc của một menu NPC server tự làm,
/// như Điểm năng động, đi qua NpcChoose).
pub(crate) async fn act_as<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    source: &'static str,
    f: F,
) -> SessionResult<Option<(Player, Outcome)>>
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Catalog, &mut Player, &mut Outcome) -> Result<(), GameError> + Send,
{
    act_inner(w, shared, conn, peer, true, source, f).await
}

async fn act_inner<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    level_mail: bool,
    source: &'static str,
    f: F,
) -> SessionResult<Option<(Player, Outcome)>>
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Catalog, &mut Player, &mut Outcome) -> Result<(), GameError> + Send,
{
    let (Some(id), Some(pos)) = (conn.character_id, conn.pos) else {
        return fail_with(w, &CommonError::NotInGame).await.map(|()| None);
    };
    let cat = &*shared.cat();
    let layouts = shared.layouts.as_ref();
    let mut out = Outcome::default();
    let mut snap: Option<Player> = None;
    let mut refused: Option<GameError> = None;
    let mut deltas = Vec::new();
    let mut journal = Vec::new();
    let mut held = conn.held.take();
    shared.duels.recount(id, held.as_mut());
    let mut now_held = None;
    let mut from_level = 0;
    // Thư quà đợt cũ mà `spend::count` vừa trả, thư của Sự kiện Noel: báo ngay, như lần quét `tasks::spend`.
    let mut event_mails: Vec<String> = Vec::new();
    let r = shared
        .store
        .update_player(
            id,
            Box::new(|p| {
                let c = &mut p.character;
                (c.map, c.x, c.y) = (pos.map, pos.x, pos.y);
                let before = p.clone();
                from_level = before.character.level;
                let start = Holdings::of_player(&before);
                if let Some(h) = &held {
                    deltas = history::diff(h, &start);
                }
                if let Err(e) = f(cat, p, &mut out) {
                    *p = before;
                    out = Outcome::default();
                    refused = Some(e);
                    now_held = Some(start);
                } else {
                    // Gộp chồng dở sau cả thao tác (docs/rules/items.md#gộp-chồng).
                    if out.bag_changed {
                        items::compact(cat, &mut p.bag);
                    }
                    // Mốc tiêu Kim: Kim vừa trừ ở việc được tính, cùng transaction (docs/rules/spend.md#đếm). Cấu hình đọc
                    // lại dưới khoá nhân vật: bản lấy trước khi chờ khoá có thể là đợt cũ, đếm theo nó sẽ xoá số của đợt mới.
                    let spent = before.character.kim.saturating_sub(p.character.kim);
                    let queued = p.outbox.len();
                    game_core::spend::count(
                        &shared.cat(),
                        p,
                        (shared.clock)(),
                        source,
                        spent,
                        crate::text::translate(),
                    );
                    let snow = |key: &str| key.starts_with(game_core::snow::MAIL_PREFIX);
                    event_mails = p
                        .outbox
                        .iter()
                        .enumerate()
                        .filter_map(|(i, q)| Some((i, q.mail.key.clone()?)))
                        .filter(|(i, key)| *i >= queued || snow(key))
                        .map(|(_, key)| key)
                        .collect();
                    let end = Holdings::of_player(p);
                    deltas.extend(history::diff(&start, &end));
                    // Lên cấp giữa bước "Đạt cấp N": quái gợi ý có thể đổi, gửi lại đích (docs/rules/quests.md#bước-đạt-cấp).
                    if p.character.level != before.character.level
                        && game_core::quests::waits_for_level(cat, p)
                    {
                        out.quests_changed = true;
                    }
                    // EXP của trận đã ở lịch sử trận; lên cấp vẫn ghi.
                    let with_exp = source != crate::history::BATTLE;
                    journal = history::journal(cat, &before, p, with_exp, Some(&out));
                    now_held = Some(end);
                    if out.bag_changed && before.character.bag_extra == p.character.bag_extra {
                        out.bag_before = Some(before.bag);
                    }
                }
                let c = &mut p.character;
                if (c.map, c.x, c.y) != (pos.map, pos.x, pos.y) {
                    land(cat, layouts, c);
                }
                snap = Some(p.clone());
            }),
        )
        .await;
    if r == Err(game_storage::StoreError::NameTaken) {
        // Đổi tên trùng người khác (docs/rules/profile.md): database bỏ cả transaction, không mất Kim, phiên chơi tiếp.
        conn.held = held;
        return notice_with(w, &game_core::characters::CharactersError::NameTaken)
            .await
            .map(|()| None);
    }
    let Some(p) = snap.filter(|_| r.is_ok()) else {
        tracing::error!("[{peer}] lỗi database: {r:?}");
        return fail_with(w, &CommonError::ServerError).await.map(|()| None);
    };
    conn.held = now_held;
    let at = (shared.clock)();
    shared.history.items(id, source, at, deltas);
    shared.history.journal(id, source, at, journal);
    let c = &p.character;
    let moved = (c.map, c.x, c.y) != (pos.map, pos.x, pos.y);
    conn.pos = Some(if moved {
        Pos::arrive(c.map, c.x, c.y)
    } else {
        Pos {
            dirty: false,
            ..pos
        }
    });
    let look = items::look_of(&shared.cat(), &p, (shared.clock)());
    let hp = presence::Hp::of(&shared.cat(), &p);
    presence::update(shared, conn, Some(c.level), Some(look), Some(hp));
    crate::handlers::welfare::seen(shared, conn, &p);
    crate::handlers::spend::seen(conn, &p);
    crate::handlers::topup::seen(conn, &p);
    crate::handlers::snow::seen(conn, &p);
    crate::tasks::spend::notify(shared, id, &event_mails).await;
    crate::handlers::effects::seen(conn, &p.character, common::time::now_ms());
    crate::handlers::titles::seen(conn, &p);
    if let Some(e) = refused {
        refuse_with(w, conn, &e).await?;
        return Ok(None);
    }
    if level_mail {
        crate::handlers::mail::level_up(shared, peer, id, from_level, p.character.level).await;
    }
    // Điểm năng động vừa nhận: mục tiêu tuần 2 của sứ quân (docs/rules/clan.md#mục-tiêu-tuần).
    crate::handlers::clan::activity(shared, id, out.activity).await;
    Ok(Some((p, out)))
}

pub(crate) async fn plain<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    f: F,
) -> SessionResult
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Catalog, &mut Player, &mut Outcome) -> Result<(), GameError> + Send,
{
    if let Some((p, out)) = act(w, shared, conn, peer, f).await? {
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}

pub(crate) async fn notice<W: AsyncWrite + Unpin>(w: &mut W, text: &str) -> SessionResult {
    send(w, s2c::NOTICE, &notice_body(text)).await
}

/// Notice với câu của enum lời (dịch bằng `crate::text::tr`).
pub(crate) async fn notice_with<W: AsyncWrite + Unpin, M: Msg + ?Sized>(
    w: &mut W,
    msg: &M,
) -> SessionResult {
    notice(w, &crate::text::tr(msg)).await
}

/// Từ chối gói đang xử lý (`docs/rules/protocol.md#từ-chối-một-yêu-cầu`): Notice với câu từ chối, rồi gói Refused. Dùng
/// thay `notice_with` khi gói của client không được làm và không có gói kết quả nào của nó; `act` tự gọi khi luật trả lỗi.
pub(crate) async fn refuse_with<W: AsyncWrite + Unpin, M: Msg + ?Sized>(
    w: &mut W,
    conn: &mut Conn,
    msg: &M,
) -> SessionResult {
    notice_with(w, msg).await?;
    send_refused(w, conn).await
}

/// Gói Refused cho gói đang xử lý, ngay sau Notice từ chối của nó. Nhiều nhất một lần cho mỗi gói của client; không gửi
/// khi server tự làm việc (không có gói nào đang xử lý), cho client cũ hơn `REFUSED_PROTOCOL` (nhận đúng các gói như
/// trước), hay cho gói có gói trả lời riêng mang lời từ chối (`answers_itself`).
async fn send_refused<W: AsyncWrite + Unpin>(w: &mut W, conn: &mut Conn) -> SessionResult {
    let Some(opcode) = conn.request.take() else {
        return Ok(());
    };
    if conn.protocol.unwrap_or(0) < game_protocol::REFUSED_PROTOCOL || answers_itself(opcode) {
        return Ok(());
    }
    send(w, s2c::REFUSED, &request_refused_body(opcode)).await
}

/// Gói mà bị từ chối vẫn có gói trả lời riêng tới sau Notice (client hết chờ nhờ gói đó), nên không báo Refused kẻo báo
/// hai lần: LuckyFlip (LuckyResult mang lời từ chối), Stash (gói Stash), MailSend (MailSendResult), SpendClaim (SpendInfo),
/// Snow (SnowInfo), Referral (ReferralInfo).
fn answers_itself(opcode: u16) -> bool {
    matches!(
        opcode,
        c2s::LUCKY_FLIP
            | c2s::STASH
            | c2s::MAIL_SEND
            | c2s::SPEND_CLAIM
            | c2s::TOPUP_CLAIM
            | c2s::SNOW
            | c2s::REFERRAL
    )
}

pub(crate) async fn send_bag<W: AsyncWrite + Unpin>(
    w: &mut W,
    cat: &Catalog,
    before: Option<&[BagItem]>,
    cap: u8,
    bag: &[BagItem],
) -> SessionResult {
    if let Some(old) = before {
        let slots = items::changed_slots(old, bag);
        if slots.len() <= BAG_SLOTS_MAX {
            if !slots.is_empty() {
                send(w, s2c::BAG_SLOTS, &bag_slots_body(cat, &slots)).await?;
            }
            return Ok(());
        }
    }
    send(w, s2c::BAG, &bag_body(cat, cap, bag)).await
}

/// Gói Costume đi trước CharacterInfo, Bag, Equipment để client vẽ một lần; ai không có cải trang thì không gửi.
pub(crate) async fn send_costume<W: AsyncWrite + Unpin>(
    w: &mut W,
    cat: &Catalog,
    p: &Player,
) -> SessionResult {
    if game_core::costume::any(cat, p) {
        send(w, s2c::COSTUME, &costume_body(p)).await?;
    }
    Ok(())
}

/// Thứ tự ở README, mục "Giao thức"; lúc vào game (`resend = false`) không gửi lại gói nhân vật. `now`: đồng hồ của
/// `Shared` (hạn danh hiệu trong CharacterInfo, giờ máy chủ và các hạn trong Titles).
pub(crate) async fn send_outcome<W: AsyncWrite + Unpin>(
    w: &mut W,
    now: u64,
    cat: &Catalog,
    p: &Player,
    out: &Outcome,
    resend: bool,
) -> SessionResult {
    for (npc, say) in &out.says {
        let name = cat.npc(*npc).map_or("", |n| n.name.as_str());
        let text = match say {
            quests::Say::Content(s) => s.clone(),
            quests::Say::Quest(n) => crate::text::tr(n),
        };
        send(
            w,
            s2c::NPC_SAY,
            &npc_say_body(*npc, name, &text, &npc_menu::ok()),
        )
        .await?;
    }
    if let Some(n) = out.greeted.and_then(|id| cat.npc(id)) {
        let (text, rows) = npc_menu::root(cat, n);
        send(w, s2c::NPC_SAY, &npc_say_body(n.id, &n.name, &text, &rows)).await?;
    }
    for (id, lines) in &out.completed {
        let name = cat.quest(*id).map_or("", |q| q.name.as_str());
        let lines: Vec<String> = lines.iter().map(crate::text::tr).collect();
        send(w, s2c::QUEST_DONE, &quest_done_body(*id, name, &lines)).await?;
    }
    for n in &out.notices {
        send(w, s2c::NOTICE, &notice_body(&crate::text::tr(n))).await?;
    }
    for d in &out.daily {
        send(
            w,
            s2c::DAILY_QUEST,
            &crate::packets::daily::news_body(cat, d),
        )
        .await?;
    }
    if resend {
        if out.bag_changed || out.equipment_changed {
            send_costume(w, cat, p).await?;
        }
        if out.character_changed {
            send(w, s2c::CHARACTER_INFO, &info_body(cat, p, now)).await?;
        }
        if out.titles_changed {
            let body = crate::packets::titles::titles_body(p, now);
            send(w, s2c::TITLES, &body).await?;
        }
        if out.bag_changed {
            let cap = items::capacity(&p.character);
            send_bag(w, cat, out.bag_before.as_deref(), cap, &p.bag).await?;
        }
        if out.stash_changed {
            let body = crate::packets::stash::stash_body(cat, false, &p.stash);
            send(w, s2c::STASH, &body).await?;
        }
        if out.equipment_changed {
            send(w, s2c::EQUIPMENT, &equipment_body(cat, p)).await?;
        }
        if out.skills_changed {
            send(w, s2c::SKILLS, &skills_body(cat, p)).await?;
        }
        if out.quests_changed {
            send(w, s2c::QUESTS, &quests_body(cat, p)).await?;
            send(w, s2c::QUEST_GOALS, &quest_goals_body(cat, p)).await?;
            send(w, s2c::QUEST_MAPS, &quest_maps_body(cat, p)).await?;
            send(w, s2c::MAP_GRAPH, &map_graph_body(cat, p)).await?;
        }
        if out.bag_changed || out.equipment_changed || out.durability_changed {
            send(w, s2c::DURABILITY, &durability_body(cat, p)).await?;
        }
        if out.effects_changed {
            let body = effects_body(&p.character, common::time::now_ms());
            send(w, s2c::EFFECTS, &body).await?;
        }
    }
    Ok(())
}
