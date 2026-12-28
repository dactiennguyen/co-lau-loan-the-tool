//! Server TCP: mỗi kết nối một task đọc gói và một vòng chính (`router`); README.md, mục "Giao thức".

pub mod accounts;
pub mod alerts;
pub mod catalog_cell;
pub mod characters;
pub mod client;
pub mod donate;
pub mod email;
mod error;
pub mod events;
mod handlers;
pub mod history;
pub mod limits;
mod net;
mod packets;
mod prelude;
mod presence;
pub mod referral;
pub mod register_guard;
mod router;
mod session;
pub mod shutdown;
mod tasks;
mod text;
pub mod verify;

pub use catalog_cell::CatalogCell;
pub use error::{SessionError, SessionResult};
pub use net::{handle, serve, Incoming};
pub use presence::{Hp, PlayerInfo, Presence};
pub use session::{
    Shared, IDLE, MAX_CAPTCHA_FAILS, MAX_CAPTCHA_REQUESTS, MAX_LOGIN_FAILS, SERVER_NAME,
    WRITE_TIMEOUT,
};
pub use shutdown::{Shutdown, Stop};
pub use tasks::announce::fire as fire_announcements;
pub use tasks::boss::Bosses;
pub use tasks::events::announce as announce_events;
pub use tasks::history::days as history_days;
pub use tasks::snow::{needs as snow_needs, settle as settle_snow};
pub use tasks::spend::settle as settle_spend;
pub use tasks::topup::settle as settle_topup;

/// Những gì bên trong server mà API quản trị (crate `game-admin`, `crates/admin/`) cần: đẩy thư mới cho người
/// online, tên boss, thả nhân vật xuống chỗ đứng được, câu đẩy ra. Đẩy ra và giữ chỗ là `Presence::kick`, `claim`.
pub mod admin_support {
    pub use crate::handlers::boss::names as boss_names;
    pub use crate::handlers::clan::admin::{
        clan_admin, clan_get, clan_list, clan_ranking, clan_reload, ClanAdminAct,
    };
    pub use crate::handlers::clan::war::{live as clan_war_live, Live as ClanWarLive};
    pub use crate::handlers::mail::push as push_mail;
    pub use crate::presence::{BUSY, KICK_ADMIN};
    pub use crate::session::land;
    pub use crate::tasks::announce::{send as send_announcement, Sent as AnnouncementSent};
    pub use crate::tasks::map_boss::refresh as map_boss_refresh;
    pub use crate::tasks::map_boss::resend_mobs;

    /// Bản `[gear]` vừa đổi: mọi người online đọc lại nhân vật và nhận lại CharacterInfo, Equipment, Bag, Durability
    /// (chỉ số món, chỉ số nhân vật tính theo bản mới). Trả số người.
    pub fn resend_gear(shared: &crate::Shared) -> usize {
        shared.presence.refresh_all()
    }

    /// Bản `[character]` vừa đổi: như `resend_gear`, mỗi người online đọc lại nhân vật và nhận CharacterInfo với chỉ số
    /// tính theo công thức mới. Trả số người.
    pub fn resend_character(shared: &crate::Shared) -> usize {
        shared.presence.refresh_all()
    }

    /// Bảng EXP vừa đổi (khoá `level_exp`): như `resend_gear`, mỗi người online đọc lại nhân vật, nhận CharacterInfo với
    /// EXP cần lên cấp mới; ai có EXP vượt mốc mới thì lên cấp ngay (`handlers::gear::refresh`). Trả số người.
    pub fn resend_level_exp(shared: &crate::Shared) -> usize {
        shared.presence.refresh_all()
    }

    /// Bản `market` vừa đổi: mọi người online nhận lại MarketInfo (câu luật, phí, giờ, khoảng giá; client giữ gói này từ
    /// lần mở chợ trước). Lỗi database khi đếm món thì không gửi (lần mở chợ sau nhận bản mới). Trả số người.
    pub async fn resend_market_info(shared: &crate::Shared) -> usize {
        let now = game_core::common::time::now_ms();
        let counts = match shared.store.market_counts(now).await {
            Ok(c) => c,
            Err(e) => {
                tracing::error!("không gửi lại được luật Chợ trời: {e:?}");
                return 0;
            }
        };
        let body = crate::packets::market::info_body(&shared.cat(), &counts);
        shared
            .presence
            .send_everyone(game_protocol::s2c::MARKET_INFO, &body)
    }

    /// Bản `clan_core` vừa đổi: sổ sứ quân dùng luật mới ngay (`Book::set_core`, không đuổi, không hạ chức ai), mọi người
    /// online nhận lại Config của sứ quân (phí, cấp lập, số góp; client giữ gói từ lúc vào game) rồi tự xin lại Mine (quân
    /// số, duy trì, cấp kế). Trả số người.
    pub async fn clan_core_changed(shared: &crate::Shared) -> usize {
        let cat = shared.cat();
        crate::handlers::clan::set_core(shared, &cat.clan_core).await;
        let body =
            crate::packets::clan::config_body(&cat.clan_core, &cat.clan_camp, cat.clan_war.map);
        shared
            .presence
            .send_everyone(game_protocol::s2c::CLAN, &body)
    }

    /// Bản `donate` vừa đổi: mọi người online nhận lại các nền tảng hiện nút Donate (0 là ẩn hết). Trả số người.
    pub fn resend_donate_button(shared: &crate::Shared) -> usize {
        let body = crate::packets::donate::button_body(&shared.cat().donate);
        shared
            .presence
            .send_everyone(game_protocol::s2c::DONATE_BUTTON, &body)
    }

    /// Bản `referral` vừa đổi: tab Mã giới thiệu của mọi người online hiện hay ẩn. Trả số người.
    pub fn resend_referral(shared: &crate::Shared) -> usize {
        let body = crate::packets::referral::state_body(&shared.cat().referral);
        shared
            .presence
            .send_everyone(game_protocol::s2c::REFERRAL_STATE, &body)
    }

    /// Bản `arena` vừa đổi: mọi người online nhận lại luật phần thưởng khiêu chiến (hiện, ẩn mục Phần thưởng). Trả số người.
    pub fn resend_duel_prize(shared: &crate::Shared) -> usize {
        let body = crate::packets::arena::prize_rules_body(&shared.cat().arena.prize);
        shared
            .presence
            .send_everyone(game_protocol::s2c::DUEL_PRIZE_RULES, &body)
    }

    /// Bản `smith` vừa đổi: mọi người online nhận lại luật Bảo thạch (GemRules 113, rồi GemStars 115). Trả số người.
    pub fn resend_gem_rules(shared: &crate::Shared) -> usize {
        let cat = shared.cat();
        let body = crate::packets::smith::gem_rules_body(&cat);
        let n = shared
            .presence
            .send_everyone(game_protocol::s2c::GEM_RULES, &body);
        let body = crate::packets::smith::gem_stars_body(&cat);
        shared
            .presence
            .send_everyone(game_protocol::s2c::GEM_STARS, &body);
        n
    }

    /// Quản trị viên vừa gỡ khoá đồ của nhân vật: client đang online thôi hỏi mã.
    pub fn pin_lock_removed(shared: &crate::Shared, id: i64) {
        let now = (shared.clock)();
        let body =
            crate::packets::pin_lock::state_body(&shared.cat(), None, (now, ""), None, ("", 0));
        shared
            .presence
            .send_to(&[id], game_protocol::s2c::PIN_LOCK, &body);
    }

    /// Bản `spend_event` vừa đổi: phiên của mọi người online dựng lại SpendInfo ngay (`handlers::spend::watch`), không chờ
    /// Ping 30 s của client. Trả số người.
    pub fn resend_spend(shared: &crate::Shared) -> usize {
        shared.presence.wake_all()
    }

    /// Bản `topup_event` vừa đổi: phiên của mọi người online đọc lại tổng tiền nạp và dựng lại TopupInfo ngay
    /// (`handlers::topup::watch`). Trả số người.
    pub fn resend_topup(shared: &crate::Shared) -> usize {
        shared.presence.wake_all()
    }

    /// Bản `snow_event` vừa đổi: phiên của mọi người online dựng lại SnowInfo ngay (NPC hiện, mất, đổi chỗ). Trả số người.
    pub fn resend_snow(shared: &crate::Shared) -> usize {
        shared.presence.wake_all()
    }

    /// Bản `open` vừa đổi: mọi người online nhận lại bảng phí đập trứng, mở rương, danh sách hộp chọn loại đồ và hộp chọn
    /// món (client chỉ hỏi một lần lúc vào game). Trả số người.
    pub fn resend_open_fees(shared: &crate::Shared) -> usize {
        let cat = shared.cat();
        let everyone = |opcode, body: Vec<u8>| shared.presence.send_everyone(opcode, &body);
        everyone(
            game_protocol::s2c::OPEN_FEES,
            crate::packets::open::fees_body(&cat),
        );
        everyone(
            game_protocol::s2c::OPEN_CHOOSERS,
            crate::packets::open::choosers_body(&cat),
        );
        everyone(
            game_protocol::s2c::OPEN_PICKERS,
            crate::packets::open::pickers_body(&cat),
        )
    }
}
