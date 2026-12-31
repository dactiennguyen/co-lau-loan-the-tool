//! Lời của API quản trị (docs/rules/admin.md#lỗi). Câu: `crates/i18n/locales/admin/vi.toml`. Mã lỗi cho máy đọc và
//! mã HTTP: `crates/admin/src/error.rs` (`ErrorCode`).

use strum::EnumIter;

use crate::action::{List, Msg};

use super::perms::Perm;

/// Câu báo lỗi của API quản trị (trường `error` của response).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum AdminError {
    // Request sai dạng, đường dẫn, method
    /// Thân request không đọc được (JSON sai, trường lạ, thiếu trường); `reason` là câu của serde.
    BadBody {
        reason: String,
    },
    BadPath {
        reason: String,
    },
    BadQuery {
        reason: String,
    },
    BodyTooLarge {
        kb: u64,
    },
    NeedJson,
    MethodNotAllowed,
    NoRoute,
    NoUi,
    /// Lỗi ngoài handler mà mã HTTP không có tên chuẩn.
    Other,
    TooManyRequests,
    // Đăng nhập
    NotLoggedIn,
    WrongLogin,
    AccountLocked,
    /// Access token sai, hết hạn, hay tài khoản đã khoá/đổi mật khẩu: trang quản trị gọi `/auth/refresh`.
    TokenExpired,
    /// Refresh token không dùng được nữa: phải đăng nhập lại.
    LoginAgain,
    BasicGone,
    LoginThrottled {
        wait: u64,
    },
    SamePassword,
    WrongCurrentPassword,
    // Tài khoản quản trị
    BadUsername {
        min: u64,
        max: u64,
    },
    BadPassword {
        min: u64,
        max: u64,
    },
    NoAdminAccount {
        id: u64,
    },
    UsernameTaken {
        username: String,
    },
    CannotLockSelf,
    LastOpenAdmin,
    /// Đổi loại tài khoản hay khoá làm không còn Super admin nào đang mở.
    LastAccountManager,
    UnknownRole {
        role: String,
    },
    UnknownPerm {
        perm: String,
    },
    /// Tài khoản không có quyền cần cho lệnh này (403, docs/rules/admin.md#vai-trò-và-quyền).
    Forbidden {
        need: List<Perm>,
    },
    OwnPasswordElsewhere,
    // Người chơi, tài khoản game
    NoCharacter {
        id: i64,
    },
    NoAccount {
        username: String,
    },
    NoPinLock,
    /// Hôm nay nhân vật chưa leo Thập Nhị Ải.
    NoTrialToday,
    /// Nhân vật chưa nhập mã giới thiệu của ai.
    NoReferral,
    PlayerOnline,
    PlayerOffline,
    KickPending,
    LockUntilPast,
    NeedLockReason,
    ReasonTooLong {
        max: u64,
    },
    PasswordSpaces,
    ListingGone,
    // Thư, thông báo
    NeedTitle,
    TitleTooLong {
        max: u64,
    },
    BodyTooLong {
        max: u64,
    },
    BadDedupKey {
        max: u64,
    },
    /// `currency`: tên tiền (`vi(&Currency)`).
    MoneyPerMail {
        currency: String,
        max: u64,
    },
    TooManyItems {
        max: u64,
    },
    NoItem {
        id: u64,
    },
    ItemQty {
        item: String,
        max: u64,
    },
    /// `value`: chuỗi đã gửi, dạng Debug (có ngoặc kép).
    BadRecipients {
        value: String,
    },
    NoRecipients,
    TooManyRecipients {
        max: u64,
    },
    /// `ids`: danh sách mã, dạng Debug (`[3, 9]`).
    MissingCharacters {
        ids: String,
    },
    NeedAnnouncement,
    // Sửa nhân vật
    NothingToEdit,
    LevelRange {
        max: u64,
    },
    /// EXP cộng thêm: 1 tới tổng EXP từ cấp 1 lên cấp tối đa.
    ExpRange {
        max: u64,
    },
    NoMap {
        id: u64,
    },
    NeedXY,
    OutsideMapSize {
        map: String,
        width: u64,
        height: u64,
    },
    NoQuest {
        id: u64,
    },
    QuestSteps {
        quest: String,
        steps: u64,
    },
    ProgressMax {
        max: u64,
    },
    MoneyTooLarge {
        currency: String,
    },
    /// Danh vọng quá `titles::FAME_MAX`.
    FameRange {
        max: u64,
    },
    /// Mã danh hiệu không phải `title` của thẻ nào trong `[[arena.titles]]` (0 là tháo danh hiệu đang đeo).
    NoTitle {
        id: u64,
    },
    /// Đeo hay cấp một danh hiệu Sổ danh hiệu của nhân vật chưa có mà không gửi hạn (hay hạn 0).
    NeedTitleUntil,
    /// Chỉ gửi `titleUntil` (đổi hạn danh hiệu đang đeo) mà nhân vật không đeo danh hiệu nào.
    NoWornTitle,
    /// Bỏ một danh hiệu Sổ danh hiệu của nhân vật không có.
    TitleNotInBook {
        id: u64,
    },
    /// Hạn danh hiệu lớn hơn số database giữ được (i64 ms).
    TitleUntilTooLarge,
    OutsideMap,
    // Túi đồ
    QtyRange {
        max: u64,
    },
    NotGearNoStats {
        item: String,
    },
    PetPlus {
        item: String,
    },
    /// Cải trang quá trần cường hoá riêng (`gear.costume.plus_cap`).
    CostumePlus {
        item: String,
        max: u64,
    },
    /// Cải trang đang đếm hạn hay đã hết hạn: mở khoá thì bán lại được.
    TermKeepsLock {
        item: String,
    },
    /// Chỉ cải trang có hạn dùng (docs/rules/items.md#hạn-cải-trang).
    NoTerm {
        item: String,
    },
    TermDays {
        max: u64,
    },
    PlusRange {
        max: u64,
    },
    /// Tặng bảo thạch: cấp (trường `plus`) ngoài 1..`max_level` (0 là cấp 1).
    GemLevel {
        max: u64,
    },
    BagElement,
    BagQuality,
    BagNoRoom {
        free: u64,
    },
    SlotChanged,
    /// `slot` đếm từ 1 như trên trang quản trị.
    BagSlotEmpty {
        slot: u64,
    },
    RemoveQty {
        qty: u64,
    },
    EquipSlotEmpty {
        slot: u64,
    },
    EquipWhole,
    // Cấu hình, đồ rơi
    NoConfigKey {
        key: String,
        keys: String,
    },
    NoteTooLong {
        max: u64,
    },
    StaleConfig {
        current: u64,
        yours: u64,
    },
    /// `first`: lỗi đầu tiên (câu kiểm dữ liệu `{at}: …`); mọi lỗi ở `details.problems`.
    ConfigProblems {
        count: u64,
        first: String,
    },
    NoConfigVersion {
        id: u64,
        key: String,
    },
    /// Một dòng của `problems`.
    ResetFailed,
    /// "Giữ bản sửa" (báo lệch world.toml) cần ghi chú.
    KeepNeedsNote,
    /// "Giữ bản sửa" khi mục đang chạy mặc định (chưa sửa, đã về mặc định, hay bản sửa lỗi lúc khởi động).
    NothingToKeep {
        key: String,
    },
    /// Một dòng của `problems`; `spawns` dạng Debug (`[7]`), `reason` là `boss::BOSS_OPEN`.
    WorldBossOpen {
        spawns: String,
        reason: String,
    },
    /// Bảng EXP mới hạ cấp tối đa xuống dưới cấp của nhân vật cao nhất (`name`, cấp `level`).
    LevelBelowPlayers {
        max: u64,
        level: u64,
        name: String,
    },
    /// Một dòng của `problems`: bản sửa `item_groups` (hay về mặc định, quay lại bản cũ) bỏ hoặc đổi mã nhóm `key` mà bảng
    /// rơi đang trỏ tới (`places`: các chỗ nối bằng ", ", `ground::item_group_uses`).
    ItemGroupInUse {
        key: String,
        places: String,
    },
    DraftProblems {
        first: String,
    },
    NoMob {
        id: u64,
    },
    // Lô mã quà tặng
    BatchName {
        max: u64,
    },
    BatchCount {
        max: u64,
    },
    BatchGone,
    BatchShort {
        count: u64,
        id: i64,
    },
    NoBatch {
        id: i64,
    },
    /// Trang Sứ quân (docs/rules/admin.md#sứ-quân).
    NoClan {
        id: u64,
    },
    // Xếp hạng, lịch sử
    NoTab {
        tab: u64,
    },
    NoSource {
        source: String,
    },
    DaysRange {
        max: u64,
    },
    /// Khoảng `from`–`to` của thống kê theo lịch sử: bắt đầu trước `days` ngày gần nhất hay dài hơn `days` ngày.
    HistoryRange {
        days: u64,
    },
    BadMobList,
    /// Thống kê dòng tiền: `currency` lạ (`value` là chuỗi đã gửi).
    BadCurrency {
        value: String,
    },
    /// Tham số số của thống kê ngoài khoảng.
    StatRange {
        field: String,
        min: u64,
        max: u64,
    },
    // Boss, sự kiện, mô phỏng
    NoBoss {
        spawn: u64,
    },
    /// Lịch sử phiên boss thế giới: không có phiên mang mã này.
    NoBossSession {
        id: u64,
    },
    BossOpen,
    NoWorldFile,
    SimElement,
    NotGear {
        id: u64,
    },
    SimGearRange,
    NoSkill {
        id: u64,
    },
    RunsRange {
        max: u64,
    },
    BadPolicy,
    CharacterOrPlayer,
    NeedCharacterOrPlayer,
    SimBusy,
    StaleEvents {
        current: u64,
        yours: u64,
    },
    NoEvent {
        id: u64,
    },
    NotMapBoss {
        spawn: u64,
    },
    NothingToChange,
    MapBossRemoved {
        spawn: u64,
    },
    BossDisabled,
    BossFull,
    // Tìm, lọc
    SearchTooLong {
        max: u64,
    },
    LevelOrder,
    /// `options`: các giá trị nhận được, cách nhau dấu phẩy.
    BadSort {
        sort: String,
        options: String,
    },
    FieldTooLong {
        field: String,
        max: u64,
    },
    FromBeforeTo,
    SellerTooLong {
        max: u64,
    },
    PriceOrder,
    /// Khoảng số `min…`/`max…` ngược (`field`: tên tham số, ví dụ `xu`).
    AmountOrder {
        field: String,
    },
    // Lịch sử đập mở, đăng nhập, nhật ký
    /// Giá trị lọc không có (`field`: tên tham số; `options`: các giá trị nhận được, cách nhau dấu phẩy).
    BadFilter {
        field: String,
        value: String,
        options: String,
    },
    /// `/logins/ips` cần tên tài khoản.
    NeedUsername,
    // Hoàn đồ
    /// `source` của lệnh hoàn không phải `item`, `action`.
    RestoreSource {
        value: String,
    },
    NoItemRow {
        id: u64,
    },
    NoActionRow {
        id: u64,
    },
    /// Dòng lịch sử đồ là được (+), không mất gì.
    RestoreGain,
    /// Việc đập, mở thành công: không mất gì.
    RestoreSucceeded,
    /// Dòng mất đồ do đập, mở, chế tạo, lật thẻ: hoàn ở dòng "Đập, mở" của việc đó, không thì hoàn hai lần.
    RestoreUseAction,
    /// Không có món, tiền nào để gửi (thất bại không tốn nguyên liệu mà không chọn hoàn phí).
    RestoreNothing,
    /// Món đã mất không còn trong dữ liệu.
    RestoreNoItem {
        id: u64,
    },
    /// Cần nhiều hơn số món một thư nhận được.
    RestoreTooMany {
        max: u64,
    },
    NeedRestoreReason,
    /// Dòng đã hoàn rồi (`at`: giờ Việt Nam `HH:mm dd/MM/yyyy`).
    RestoreDone {
        at: String,
        actor: String,
    },
    // Cảnh báo bất thường
    NoAlert {
        id: u64,
    },
    /// `PATCH /alerts/{id}` không có trạng thái hay ghi chú.
    AlertPatchEmpty,
}

impl Msg for AdminError {
    fn key(&self) -> &'static str {
        match self {
            Self::BadBody { .. } => "admin.bad_body",
            Self::BadPath { .. } => "admin.bad_path",
            Self::BadQuery { .. } => "admin.bad_query",
            Self::BodyTooLarge { .. } => "admin.body_too_large",
            Self::NeedJson => "admin.need_json",
            Self::MethodNotAllowed => "admin.method_not_allowed",
            Self::NoRoute => "admin.no_route",
            Self::NoUi => "admin.no_ui",
            Self::Other => "admin.other",
            Self::TooManyRequests => "admin.too_many_requests",
            Self::NotLoggedIn => "admin.not_logged_in",
            Self::WrongLogin => "admin.wrong_login",
            Self::AccountLocked => "admin.account_locked",
            Self::TokenExpired => "admin.token_expired",
            Self::LoginAgain => "admin.login_again",
            Self::BasicGone => "admin.basic_gone",
            Self::LoginThrottled { .. } => "admin.login_throttled",
            Self::SamePassword => "admin.same_password",
            Self::WrongCurrentPassword => "admin.wrong_current_password",
            Self::BadUsername { .. } => "admin.bad_username",
            Self::BadPassword { .. } => "admin.bad_password",
            Self::NoAdminAccount { .. } => "admin.no_admin_account",
            Self::UsernameTaken { .. } => "admin.username_taken",
            Self::CannotLockSelf => "admin.cannot_lock_self",
            Self::LastOpenAdmin => "admin.last_open_admin",
            Self::LastAccountManager => "admin.last_account_manager",
            Self::UnknownRole { .. } => "admin.unknown_role",
            Self::UnknownPerm { .. } => "admin.unknown_perm",
            Self::Forbidden { .. } => "admin.forbidden",
            Self::OwnPasswordElsewhere => "admin.own_password_elsewhere",
            Self::NoCharacter { .. } => "admin.no_character",
            Self::NoAccount { .. } => "admin.no_account",
            Self::NoPinLock => "admin.no_pin_lock",
            Self::NoTrialToday => "admin.no_trial_today",
            Self::NoReferral => "admin.no_referral",
            Self::PlayerOnline => "admin.player_online",
            Self::PlayerOffline => "admin.player_offline",
            Self::KickPending => "admin.kick_pending",
            Self::LockUntilPast => "admin.lock_until_past",
            Self::NeedLockReason => "admin.need_lock_reason",
            Self::ReasonTooLong { .. } => "admin.reason_too_long",
            Self::PasswordSpaces => "admin.password_spaces",
            Self::ListingGone => "admin.listing_gone",
            Self::NeedTitle => "admin.need_title",
            Self::TitleTooLong { .. } => "admin.title_too_long",
            Self::BodyTooLong { .. } => "admin.body_too_long",
            Self::BadDedupKey { .. } => "admin.bad_dedup_key",
            Self::MoneyPerMail { .. } => "admin.money_per_mail",
            Self::TooManyItems { .. } => "admin.too_many_items",
            Self::NoItem { .. } => "admin.no_item",
            Self::ItemQty { .. } => "admin.item_qty",
            Self::BadRecipients { .. } => "admin.bad_recipients",
            Self::NoRecipients => "admin.no_recipients",
            Self::TooManyRecipients { .. } => "admin.too_many_recipients",
            Self::MissingCharacters { .. } => "admin.missing_characters",
            Self::NeedAnnouncement => "admin.need_announcement",
            Self::NothingToEdit => "admin.nothing_to_edit",
            Self::LevelRange { .. } => "admin.level_range",
            Self::ExpRange { .. } => "admin.exp_range",
            Self::NoMap { .. } => "admin.no_map",
            Self::NeedXY => "admin.need_xy",
            Self::OutsideMapSize { .. } => "admin.outside_map_size",
            Self::NoQuest { .. } => "admin.no_quest",
            Self::QuestSteps { .. } => "admin.quest_steps",
            Self::ProgressMax { .. } => "admin.progress_max",
            Self::MoneyTooLarge { .. } => "admin.money_too_large",
            Self::FameRange { .. } => "admin.fame_range",
            Self::NoTitle { .. } => "admin.no_title",
            Self::NeedTitleUntil => "admin.need_title_until",
            Self::NoWornTitle => "admin.no_worn_title",
            Self::TitleNotInBook { .. } => "admin.title_not_in_book",
            Self::TitleUntilTooLarge => "admin.title_until_too_large",
            Self::OutsideMap => "admin.outside_map",
            Self::QtyRange { .. } => "admin.qty_range",
            Self::NotGearNoStats { .. } => "admin.not_gear_no_stats",
            Self::PetPlus { .. } => "admin.pet_plus",
            Self::CostumePlus { .. } => "admin.costume_plus",
            Self::TermKeepsLock { .. } => "admin.term_keeps_lock",
            Self::NoTerm { .. } => "admin.no_term",
            Self::TermDays { .. } => "admin.term_days",
            Self::PlusRange { .. } => "admin.plus_range",
            Self::GemLevel { .. } => "admin.gem_level",
            Self::BagElement => "admin.bag_element",
            Self::BagQuality => "admin.bag_quality",
            Self::BagNoRoom { .. } => "admin.bag_no_room",
            Self::SlotChanged => "admin.slot_changed",
            Self::BagSlotEmpty { .. } => "admin.bag_slot_empty",
            Self::RemoveQty { .. } => "admin.remove_qty",
            Self::EquipSlotEmpty { .. } => "admin.equip_slot_empty",
            Self::EquipWhole => "admin.equip_whole",
            Self::NoConfigKey { .. } => "admin.no_config_key",
            Self::NoteTooLong { .. } => "admin.note_too_long",
            Self::StaleConfig { .. } => "admin.stale_config",
            Self::ConfigProblems { .. } => "admin.config_problems",
            Self::NoConfigVersion { .. } => "admin.no_config_version",
            Self::ResetFailed => "admin.reset_failed",
            Self::KeepNeedsNote => "admin.keep_needs_note",
            Self::NothingToKeep { .. } => "admin.nothing_to_keep",
            Self::WorldBossOpen { .. } => "admin.world_boss_open",
            Self::LevelBelowPlayers { .. } => "admin.level_below_players",
            Self::ItemGroupInUse { .. } => "admin.item_group_in_use",
            Self::DraftProblems { .. } => "admin.draft_problems",
            Self::NoMob { .. } => "admin.no_mob",
            Self::BatchName { .. } => "admin.batch_name",
            Self::BatchCount { .. } => "admin.batch_count",
            Self::BatchGone => "admin.batch_gone",
            Self::BatchShort { .. } => "admin.batch_short",
            Self::NoBatch { .. } => "admin.no_batch",
            Self::NoClan { .. } => "admin.no_clan",
            Self::NoTab { .. } => "admin.no_tab",
            Self::NoSource { .. } => "admin.no_source",
            Self::DaysRange { .. } => "admin.days_range",
            Self::HistoryRange { .. } => "admin.history_range",
            Self::BadMobList => "admin.bad_mob_list",
            Self::BadCurrency { .. } => "admin.bad_currency",
            Self::StatRange { .. } => "admin.stat_range",
            Self::NoBoss { .. } => "admin.no_boss",
            Self::NoBossSession { .. } => "admin.no_boss_session",
            Self::BossOpen => "admin.boss_open",
            Self::NoWorldFile => "admin.no_world_file",
            Self::SimElement => "admin.sim_element",
            Self::NotGear { .. } => "admin.not_gear",
            Self::SimGearRange => "admin.sim_gear_range",
            Self::NoSkill { .. } => "admin.no_skill",
            Self::RunsRange { .. } => "admin.runs_range",
            Self::BadPolicy => "admin.bad_policy",
            Self::CharacterOrPlayer => "admin.character_or_player",
            Self::NeedCharacterOrPlayer => "admin.need_character_or_player",
            Self::SimBusy => "admin.sim_busy",
            Self::StaleEvents { .. } => "admin.stale_events",
            Self::NoEvent { .. } => "admin.no_event",
            Self::NotMapBoss { .. } => "admin.not_map_boss",
            Self::NothingToChange => "admin.nothing_to_change",
            Self::MapBossRemoved { .. } => "admin.map_boss_removed",
            Self::BossDisabled => "admin.boss_disabled",
            Self::BossFull => "admin.boss_full",
            Self::SearchTooLong { .. } => "admin.search_too_long",
            Self::LevelOrder => "admin.level_order",
            Self::BadSort { .. } => "admin.bad_sort",
            Self::FieldTooLong { .. } => "admin.field_too_long",
            Self::FromBeforeTo => "admin.from_before_to",
            Self::BadFilter { .. } => "admin.bad_filter",
            Self::NeedUsername => "admin.need_username",
            Self::RestoreSource { .. } => "admin.restore_source",
            Self::NoItemRow { .. } => "admin.no_item_row",
            Self::NoActionRow { .. } => "admin.no_action_row",
            Self::RestoreGain => "admin.restore_gain",
            Self::RestoreSucceeded => "admin.restore_succeeded",
            Self::RestoreUseAction => "admin.restore_use_action",
            Self::RestoreNothing => "admin.restore_nothing",
            Self::RestoreNoItem { .. } => "admin.restore_no_item",
            Self::RestoreTooMany { .. } => "admin.restore_too_many",
            Self::NeedRestoreReason => "admin.need_restore_reason",
            Self::RestoreDone { .. } => "admin.restore_done",
            Self::NoAlert { .. } => "admin.no_alert",
            Self::AlertPatchEmpty => "admin.alert_patch_empty",
            Self::SellerTooLong { .. } => "admin.seller_too_long",
            Self::PriceOrder => "admin.price_order",
            Self::AmountOrder { .. } => "admin.amount_order",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BadBody { reason } => vec![("reason", reason.to_string())],
            Self::BadPath { reason } => vec![("reason", reason.to_string())],
            Self::BadQuery { reason } => vec![("reason", reason.to_string())],
            Self::BodyTooLarge { kb } => vec![("kb", kb.to_string())],
            Self::LoginThrottled { wait } => vec![("wait", wait.to_string())],
            Self::BadUsername { min, max } => {
                vec![("min", min.to_string()), ("max", max.to_string())]
            }
            Self::BadPassword { min, max } => {
                vec![("min", min.to_string()), ("max", max.to_string())]
            }
            Self::NoAdminAccount { id } => vec![("id", id.to_string())],
            Self::UsernameTaken { username } => vec![("username", username.to_string())],
            Self::UnknownRole { role } => vec![("role", role.to_string())],
            Self::UnknownPerm { perm } => vec![("perm", perm.to_string())],
            Self::NoCharacter { id } => vec![("id", id.to_string())],
            Self::NoAccount { username } => vec![("username", username.to_string())],
            Self::ReasonTooLong { max } => vec![("max", max.to_string())],
            Self::TitleTooLong { max } => vec![("max", max.to_string())],
            Self::BodyTooLong { max } => vec![("max", max.to_string())],
            Self::BadDedupKey { max } => vec![("max", max.to_string())],
            Self::MoneyPerMail { currency, max } => {
                vec![("currency", currency.to_string()), ("max", max.to_string())]
            }
            Self::TooManyItems { max } => vec![("max", max.to_string())],
            Self::NoItem { id } => vec![("id", id.to_string())],
            Self::ItemQty { item, max } => {
                vec![("item", item.to_string()), ("max", max.to_string())]
            }
            Self::BadRecipients { value } => vec![("value", value.to_string())],
            Self::TooManyRecipients { max } => vec![("max", max.to_string())],
            Self::MissingCharacters { ids } => vec![("ids", ids.to_string())],
            Self::LevelRange { max } => vec![("max", max.to_string())],
            Self::ExpRange { max } => vec![("max", max.to_string())],
            Self::NoMap { id } => vec![("id", id.to_string())],
            Self::OutsideMapSize { map, width, height } => vec![
                ("map", map.to_string()),
                ("width", width.to_string()),
                ("height", height.to_string()),
            ],
            Self::NoQuest { id } => vec![("id", id.to_string())],
            Self::QuestSteps { quest, steps } => {
                vec![("quest", quest.to_string()), ("steps", steps.to_string())]
            }
            Self::ProgressMax { max } => vec![("max", max.to_string())],
            Self::MoneyTooLarge { currency } => vec![("currency", currency.to_string())],
            Self::FameRange { max } => vec![("max", max.to_string())],
            Self::NoTitle { id } | Self::TitleNotInBook { id } => vec![("id", id.to_string())],
            Self::QtyRange { max } => vec![("max", max.to_string())],
            Self::NotGearNoStats { item } => vec![("item", item.to_string())],
            Self::PetPlus { item } | Self::NoTerm { item } | Self::TermKeepsLock { item } => {
                vec![("item", item.to_string())]
            }
            Self::CostumePlus { item, max } => {
                vec![("item", item.to_string()), ("max", max.to_string())]
            }
            Self::TermDays { max } => vec![("max", max.to_string())],
            Self::PlusRange { max } | Self::GemLevel { max } => vec![("max", max.to_string())],
            Self::BagNoRoom { free } => vec![("free", free.to_string())],
            Self::BagSlotEmpty { slot } => vec![("slot", slot.to_string())],
            Self::RemoveQty { qty } => vec![("qty", qty.to_string())],
            Self::EquipSlotEmpty { slot } => vec![("slot", slot.to_string())],
            Self::NoConfigKey { key, keys } => {
                vec![("key", key.to_string()), ("keys", keys.to_string())]
            }
            Self::NoteTooLong { max } => vec![("max", max.to_string())],
            Self::RestoreSource { value } => vec![("value", value.clone())],
            Self::NoItemRow { id } | Self::NoActionRow { id } | Self::NoAlert { id } => {
                vec![("id", id.to_string())]
            }
            Self::RestoreNoItem { id } => vec![("id", id.to_string())],
            Self::RestoreTooMany { max } => vec![("max", max.to_string())],
            Self::RestoreDone { at, actor } => vec![("at", at.clone()), ("actor", actor.clone())],
            Self::StaleConfig { current, yours } => vec![
                ("current", current.to_string()),
                ("yours", yours.to_string()),
            ],
            Self::ConfigProblems { count, first } => {
                vec![("count", count.to_string()), ("first", first.to_string())]
            }
            Self::NoConfigVersion { id, key } => {
                vec![("id", id.to_string()), ("key", key.to_string())]
            }
            Self::NothingToKeep { key } => vec![("key", key.to_string())],
            Self::WorldBossOpen { spawns, reason } => vec![
                ("spawns", spawns.to_string()),
                ("reason", reason.to_string()),
            ],
            Self::ItemGroupInUse { key, places } => {
                vec![("key", key.to_string()), ("places", places.to_string())]
            }
            Self::LevelBelowPlayers { max, level, name } => vec![
                ("max", max.to_string()),
                ("level", level.to_string()),
                ("name", name.to_string()),
            ],
            Self::DraftProblems { first } => vec![("first", first.to_string())],
            Self::NoMob { id } => vec![("id", id.to_string())],
            Self::BatchName { max } => vec![("max", max.to_string())],
            Self::BatchCount { max } => vec![("max", max.to_string())],
            Self::BatchShort { count, id } => {
                vec![("count", count.to_string()), ("id", id.to_string())]
            }
            Self::NoBatch { id } => vec![("id", id.to_string())],
            Self::NoClan { id } => vec![("id", id.to_string())],
            Self::NoTab { tab } => vec![("tab", tab.to_string())],
            Self::NoSource { source } => vec![("source", source.to_string())],
            Self::DaysRange { max } => vec![("max", max.to_string())],
            Self::HistoryRange { days } => vec![("days", days.to_string())],
            Self::BadCurrency { value } => vec![("value", value.clone())],
            Self::StatRange { field, min, max } => vec![
                ("field", field.clone()),
                ("min", min.to_string()),
                ("max", max.to_string()),
            ],
            Self::BadFilter {
                field,
                value,
                options,
            } => vec![
                ("field", field.clone()),
                ("value", value.clone()),
                ("options", options.clone()),
            ],
            Self::NoBoss { spawn } => vec![("spawn", spawn.to_string())],
            Self::NoBossSession { id } => vec![("id", id.to_string())],
            Self::NotGear { id } => vec![("id", id.to_string())],
            Self::NoSkill { id } => vec![("id", id.to_string())],
            Self::RunsRange { max } => vec![("max", max.to_string())],
            Self::StaleEvents { current, yours } => vec![
                ("current", current.to_string()),
                ("yours", yours.to_string()),
            ],
            Self::NoEvent { id } => vec![("id", id.to_string())],
            Self::NotMapBoss { spawn } => vec![("spawn", spawn.to_string())],
            Self::MapBossRemoved { spawn } => vec![("spawn", spawn.to_string())],
            Self::SearchTooLong { max } => vec![("max", max.to_string())],
            Self::BadSort { sort, options } => {
                vec![("sort", sort.to_string()), ("options", options.to_string())]
            }
            Self::AmountOrder { field } => vec![("field", field.clone())],
            Self::FieldTooLong { field, max } => {
                vec![("field", field.to_string()), ("max", max.to_string())]
            }
            Self::SellerTooLong { max } => vec![("max", max.to_string())],
            Self::NeedJson
            | Self::MethodNotAllowed
            | Self::NoRoute
            | Self::NoUi
            | Self::Other
            | Self::TooManyRequests
            | Self::NotLoggedIn
            | Self::WrongLogin
            | Self::AccountLocked
            | Self::TokenExpired
            | Self::LoginAgain
            | Self::BasicGone
            | Self::SamePassword
            | Self::WrongCurrentPassword
            | Self::CannotLockSelf
            | Self::LastOpenAdmin
            | Self::LastAccountManager
            | Self::Forbidden { .. }
            | Self::OwnPasswordElsewhere
            | Self::NoPinLock
            | Self::NoTrialToday
            | Self::NoReferral
            | Self::PlayerOnline
            | Self::PlayerOffline
            | Self::KickPending
            | Self::LockUntilPast
            | Self::NeedLockReason
            | Self::PasswordSpaces
            | Self::ListingGone
            | Self::NeedTitle
            | Self::NoRecipients
            | Self::NeedAnnouncement
            | Self::NothingToEdit
            | Self::NeedTitleUntil
            | Self::NoWornTitle
            | Self::TitleUntilTooLarge
            | Self::NeedXY
            | Self::OutsideMap
            | Self::BagElement
            | Self::BagQuality
            | Self::SlotChanged
            | Self::EquipWhole
            | Self::ResetFailed
            | Self::KeepNeedsNote
            | Self::BatchGone
            | Self::BadMobList
            | Self::BossOpen
            | Self::NoWorldFile
            | Self::SimElement
            | Self::SimGearRange
            | Self::BadPolicy
            | Self::CharacterOrPlayer
            | Self::NeedCharacterOrPlayer
            | Self::SimBusy
            | Self::NothingToChange
            | Self::BossDisabled
            | Self::BossFull
            | Self::LevelOrder
            | Self::FromBeforeTo
            | Self::NeedUsername
            | Self::RestoreGain
            | Self::RestoreSucceeded
            | Self::RestoreUseAction
            | Self::RestoreNothing
            | Self::NeedRestoreReason
            | Self::AlertPatchEmpty
            | Self::PriceOrder => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Forbidden { need } => vec![("need", Box::new(need))],
            _ => Vec::new(),
        }
    }
}

/// Chữ trong dữ liệu API quản trị trả về (nhãn, tên thay thế).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum AdminText {
    // Tên mục cấu hình (`GET /config`, `label`)
    ConfigDropBands,
    ConfigMobDrops,
    ConfigDropQuality,
    ConfigShops,
    ConfigKimExchange,
    ConfigMapBosses,
    ConfigMaps,
    ConfigNpcs,
    ConfigPortals,
    ConfigMobs,
    ConfigSpawns,
    ConfigQuests,
    ConfigGiftCodes,
    ConfigLuckyFlip,
    ConfigSpendEvent,
    ConfigTopupEvent,
    ConfigSnowEvent,
    ConfigSmith,
    ConfigCrafts,
    ConfigWelfare,
    ConfigDaily,
    ConfigWorldBosses,
    ConfigOpen,
    ConfigGear,
    ConfigLevelMail,
    ConfigLevelExp,
    ConfigMarket,
    ConfigAlerts,
    ConfigDonate,
    ConfigBattle,
    ConfigCharacter,
    ConfigAuto,
    ConfigActivity,
    ConfigArena,
    ConfigClanCamp,
    ConfigClanRaid,
    ConfigClanSiege,
    ConfigClanWar,
    ConfigGround,
    ConfigLuyenNguc,
    ConfigGoldBar,
    ConfigPinLock,
    ConfigReferral,
    ConfigProfile,
    ConfigSite,
    ConfigLoginNotice,
    ConfigPackageGuard,
    ConfigNpcMenu,
    ConfigTrials,
    ConfigClanRules,
    ConfigMobAi,
    ConfigElements,
    ConfigItemGroups,
    ConfigClanCore,
    ConfigPets,
    ConfigExpPotions,
    // Loại vật phẩm (`GET /items`, `kind`)
    KindMoney,
    KindGear,
    KindStone,
    KindCharm,
    KindUsable,
    KindOther,
    // Tên thay thế, nhãn
    /// Quái không còn trong dữ liệu.
    MobNumber {
        id: u64,
    },
    SkillNumber {
        id: u64,
    },
    QuestNumber {
        id: u64,
    },
    /// Nhóm quái theo cấp (thống kê rơi).
    LevelBand {
        lo: u64,
        hi: u64,
    },
    /// Nhiệm vụ kẹt: đã qua bước cuối.
    QuestAwaitingReward,
    /// Ghi chú mặc định khi quay lại một bản cấu hình cũ.
    Restored {
        id: u64,
    },
    /// Chỗ của lỗi kiểm phần quà của lô mã (`{at}: …`).
    Batch,
    /// Thư hoàn đồ (docs/rules/admin.md#hoàn-đồ): tiêu đề, nội dung (`when`: giờ Việt Nam của dòng đã mất).
    RestoreTitle,
    RestoreBody {
        when: String,
        reason: String,
    },
}

impl Msg for AdminText {
    fn key(&self) -> &'static str {
        match self {
            Self::ConfigDropBands => "admin.text.config.drop_bands",
            Self::ConfigMobDrops => "admin.text.config.mob_drops",
            Self::ConfigDropQuality => "admin.text.config.drop_quality",
            Self::ConfigShops => "admin.text.config.shops",
            Self::ConfigKimExchange => "admin.text.config.kim_exchange",
            Self::ConfigMapBosses => "admin.text.config.map_bosses",
            Self::ConfigMaps => "admin.text.config.maps",
            Self::ConfigNpcs => "admin.text.config.npcs",
            Self::ConfigPortals => "admin.text.config.portals",
            Self::ConfigMobs => "admin.text.config.mobs",
            Self::ConfigSpawns => "admin.text.config.spawns",
            Self::ConfigQuests => "admin.text.config.quests",
            Self::ConfigGiftCodes => "admin.text.config.gift_codes",
            Self::ConfigLuckyFlip => "admin.text.config.lucky_flip",
            Self::ConfigSpendEvent => "admin.text.config.spend_event",
            Self::ConfigTopupEvent => "admin.text.config.topup_event",
            Self::ConfigSnowEvent => "admin.text.config.snow_event",
            Self::ConfigSmith => "admin.text.config.smith",
            Self::ConfigCrafts => "admin.text.config.crafts",
            Self::ConfigWelfare => "admin.text.config.welfare",
            Self::ConfigDaily => "admin.text.config.daily",
            Self::ConfigWorldBosses => "admin.text.config.world_bosses",
            Self::ConfigOpen => "admin.text.config.open",
            Self::ConfigGear => "admin.text.config.gear",
            Self::ConfigLevelMail => "admin.text.config.level_mail",
            Self::ConfigLevelExp => "admin.text.config.level_exp",
            Self::ConfigMarket => "admin.text.config.market",
            Self::ConfigAlerts => "admin.text.config.alerts",
            Self::ConfigDonate => "admin.text.config.donate",
            Self::ConfigBattle => "admin.text.config.battle",
            Self::ConfigCharacter => "admin.text.config.character",
            Self::ConfigAuto => "admin.text.config.auto",
            Self::ConfigActivity => "admin.text.config.activity",
            Self::ConfigArena => "admin.text.config.arena",
            Self::ConfigClanCamp => "admin.text.config.clan_camp",
            Self::ConfigClanRaid => "admin.text.config.clan_raid",
            Self::ConfigClanSiege => "admin.text.config.clan_siege",
            Self::ConfigClanWar => "admin.text.config.clan_war",
            Self::ConfigGround => "admin.text.config.ground",
            Self::ConfigLuyenNguc => "admin.text.config.luyen_nguc",
            Self::ConfigGoldBar => "admin.text.config.gold_bar",
            Self::ConfigPinLock => "admin.text.config.pin_lock",
            Self::ConfigReferral => "admin.text.config.referral",
            Self::ConfigProfile => "admin.text.config.profile",
            Self::ConfigSite => "admin.text.config.site",
            Self::ConfigLoginNotice => "admin.text.config.login_notice",
            Self::ConfigPackageGuard => "admin.text.config.package_guard",
            Self::ConfigNpcMenu => "admin.text.config.npc_menu",
            Self::ConfigTrials => "admin.text.config.trials",
            Self::ConfigClanRules => "admin.text.config.clan_rules",
            Self::ConfigMobAi => "admin.text.config.mob_ai",
            Self::ConfigElements => "admin.text.config.elements",
            Self::ConfigItemGroups => "admin.text.config.item_groups",
            Self::ConfigClanCore => "admin.text.config.clan_core",
            Self::ConfigPets => "admin.text.config.pets",
            Self::ConfigExpPotions => "admin.text.config.exp_potions",
            Self::KindMoney => "admin.text.kind.money",
            Self::KindGear => "admin.text.kind.gear",
            Self::KindStone => "admin.text.kind.stone",
            Self::KindCharm => "admin.text.kind.charm",
            Self::KindUsable => "admin.text.kind.usable",
            Self::KindOther => "admin.text.kind.other",
            Self::MobNumber { .. } => "admin.text.mob_number",
            Self::SkillNumber { .. } => "admin.text.skill_number",
            Self::QuestNumber { .. } => "admin.text.quest_number",
            Self::LevelBand { .. } => "admin.text.level_band",
            Self::QuestAwaitingReward => "admin.text.quest_awaiting_reward",
            Self::Restored { .. } => "admin.text.restored",
            Self::Batch => "admin.text.batch",
            Self::RestoreTitle => "admin.text.restore_title",
            Self::RestoreBody { .. } => "admin.text.restore_body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MobNumber { id } => vec![("id", id.to_string())],
            Self::SkillNumber { id } => vec![("id", id.to_string())],
            Self::QuestNumber { id } => vec![("id", id.to_string())],
            Self::LevelBand { lo, hi } => vec![("lo", lo.to_string()), ("hi", hi.to_string())],
            Self::Restored { id } => vec![("id", id.to_string())],
            Self::RestoreBody { when, reason } => {
                vec![("when", when.clone()), ("reason", reason.clone())]
            }
            Self::ConfigDropBands
            | Self::ConfigMobDrops
            | Self::ConfigDropQuality
            | Self::ConfigShops
            | Self::ConfigKimExchange
            | Self::ConfigMapBosses
            | Self::ConfigMaps
            | Self::ConfigNpcs
            | Self::ConfigPortals
            | Self::ConfigMobs
            | Self::ConfigSpawns
            | Self::ConfigQuests
            | Self::ConfigGiftCodes
            | Self::ConfigLuckyFlip
            | Self::ConfigSpendEvent
            | Self::ConfigTopupEvent
            | Self::ConfigSnowEvent
            | Self::ConfigSmith
            | Self::ConfigCrafts
            | Self::ConfigWelfare
            | Self::ConfigDaily
            | Self::ConfigWorldBosses
            | Self::ConfigOpen
            | Self::ConfigGear
            | Self::ConfigLevelMail
            | Self::ConfigLevelExp
            | Self::ConfigMarket
            | Self::ConfigAlerts
            | Self::ConfigDonate
            | Self::ConfigBattle
            | Self::ConfigCharacter
            | Self::ConfigAuto
            | Self::ConfigActivity
            | Self::ConfigArena
            | Self::ConfigClanCamp
            | Self::ConfigClanRaid
            | Self::ConfigClanSiege
            | Self::ConfigClanWar
            | Self::ConfigGround
            | Self::ConfigLuyenNguc
            | Self::ConfigGoldBar
            | Self::ConfigPinLock
            | Self::ConfigReferral
            | Self::ConfigProfile
            | Self::ConfigSite
            | Self::ConfigLoginNotice
            | Self::ConfigPackageGuard
            | Self::ConfigNpcMenu
            | Self::ConfigTrials
            | Self::ConfigClanRules
            | Self::ConfigMobAi
            | Self::ConfigElements
            | Self::ConfigItemGroups
            | Self::ConfigClanCore
            | Self::ConfigPets
            | Self::ConfigExpPotions
            | Self::RestoreTitle
            | Self::KindMoney
            | Self::KindGear
            | Self::KindStone
            | Self::KindCharm
            | Self::KindUsable
            | Self::KindOther
            | Self::QuestAwaitingReward
            | Self::Batch => Vec::new(),
        }
    }
}
