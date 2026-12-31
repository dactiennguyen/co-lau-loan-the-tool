//! Cấu hình sửa được lúc chạy (`docs/rules/admin.md#cấu-hình`): bản đồ, NPC, cổng, quái, nhiệm vụ, đồ rơi, cửa hàng, Đổi
//! Kim, boss bản đồ, mã quà tặng, Lật hình, Pháp sư, Chế tạo, Phúc lợi, nhiệm vụ hằng ngày, boss thế giới, Mở hộp,
//! `[gear]` (gồm cánh), quà lên cấp, bảng EXP lên cấp, Chợ trời, Ủng hộ, luật trận, chỉ số nhân vật, giờ tự động, Điểm năng
//! động, Đấu Trường, Doanh Trại, Tiễu phỉ, đồ rơi trên đất, độ khôn quái (`mob_ai`), hệ số theo hệ (`elements`) và nhóm vật
//! phẩm (`item_groups`). `world.toml` là mặc định; bản sửa lưu trong `config_versions` (thay cả mục), áp dụng
//! ngay vào `CatalogCell`, còn sau khi khởi động lại.
//! Mọi lệnh ghi có `dryRun=true` (kiểm và xem khác biệt, không lưu) và `version` (409 khi có người vừa sửa).

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::{AdminError, AdminText};
use game_core::data::Catalog;
use game_core::gear;
use game_core::snow::SnowRules;
use game_core::spend::SpendRules;
use game_core::topup::TopupRules;
use game_core::tuning::{self, Change, Patch};
use game_storage::{ConfigVersion, SpendNeed};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse, Page, PageQ};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg, QueryArg};
use super::Admin;

pub const NOTE_MAX: usize = 200;

/// Tên mục cấu hình trên trang quản trị; mục lạ thì rỗng.
pub fn label(key: &str) -> String {
    use AdminText as T;
    let t = match key {
        tuning::DROP_BANDS => T::ConfigDropBands,
        tuning::MOB_DROPS => T::ConfigMobDrops,
        tuning::DROP_QUALITY => T::ConfigDropQuality,
        tuning::SHOPS => T::ConfigShops,
        tuning::KIM_EXCHANGE => T::ConfigKimExchange,
        tuning::MAP_BOSSES => T::ConfigMapBosses,
        tuning::MAPS => T::ConfigMaps,
        tuning::NPCS => T::ConfigNpcs,
        tuning::PORTALS => T::ConfigPortals,
        tuning::MOBS => T::ConfigMobs,
        tuning::SPAWNS => T::ConfigSpawns,
        tuning::QUESTS => T::ConfigQuests,
        tuning::GIFT_CODES => T::ConfigGiftCodes,
        tuning::LUCKY_FLIP => T::ConfigLuckyFlip,
        tuning::SPEND_EVENT => T::ConfigSpendEvent,
        tuning::TOPUP_EVENT => T::ConfigTopupEvent,
        tuning::SNOW_EVENT => T::ConfigSnowEvent,
        tuning::SMITH => T::ConfigSmith,
        tuning::CRAFTS => T::ConfigCrafts,
        tuning::WELFARE => T::ConfigWelfare,
        tuning::DAILY => T::ConfigDaily,
        tuning::WORLD_BOSSES => T::ConfigWorldBosses,
        tuning::OPEN => T::ConfigOpen,
        tuning::GEAR => T::ConfigGear,
        tuning::LEVEL_MAIL => T::ConfigLevelMail,
        tuning::LEVEL_EXP => T::ConfigLevelExp,
        tuning::MARKET => T::ConfigMarket,
        tuning::ALERTS => T::ConfigAlerts,
        tuning::DONATE => T::ConfigDonate,
        tuning::BATTLE => T::ConfigBattle,
        tuning::CHARACTER => T::ConfigCharacter,
        tuning::AUTO => T::ConfigAuto,
        tuning::ACTIVITY => T::ConfigActivity,
        tuning::ARENA => T::ConfigArena,
        tuning::CLAN_CAMP => T::ConfigClanCamp,
        tuning::CLAN_RAID => T::ConfigClanRaid,
        tuning::CLAN_SIEGE => T::ConfigClanSiege,
        tuning::CLAN_WAR => T::ConfigClanWar,
        tuning::PROFILE => T::ConfigProfile,
        tuning::SITE => T::ConfigSite,
        tuning::LOGIN_NOTICE => T::ConfigLoginNotice,
        tuning::PACKAGE_GUARD => T::ConfigPackageGuard,
        tuning::NPC_MENU => T::ConfigNpcMenu,
        tuning::TRIALS => T::ConfigTrials,
        tuning::GROUND => T::ConfigGround,
        tuning::LUYEN_NGUC => T::ConfigLuyenNguc,
        tuning::GOLD_BAR => T::ConfigGoldBar,
        tuning::PIN_LOCK => T::ConfigPinLock,
        tuning::REFERRAL => T::ConfigReferral,
        tuning::CLAN_RULES => T::ConfigClanRules,
        tuning::MOB_AI => T::ConfigMobAi,
        tuning::ELEMENTS => T::ConfigElements,
        tuning::ITEM_GROUPS => T::ConfigItemGroups,
        tuning::CLAN_CORE => T::ConfigClanCore,
        tuning::PETS => T::ConfigPets,
        tuning::EXP_POTIONS => T::ConfigExpPotions,
        _ => return String::new(),
    };
    game_i18n::vi(&t)
}

fn check_key(key: &str) -> Result<(), ApiError> {
    if tuning::is_key(key) {
        Ok(())
    } else {
        Err(ApiError::not_found(AdminError::NoConfigKey {
            key: key.to_string(),
            keys: tuning::KEYS.join(", "),
        }))
    }
}

/// Dòng mới nhất của mỗi mục.
async fn latest(a: &Admin) -> Result<Vec<ConfigVersion>, ApiError> {
    Ok(a.shared.store.config_latest().await?)
}

async fn version_of(a: &Admin, key: &str) -> Result<Option<ConfigVersion>, ApiError> {
    Ok(latest(a).await?.into_iter().find(|v| v.key == key))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ConfigKeyOut {
    #[schema(example = "shops")]
    pub key: &'static str,
    #[schema(example = "Cửa hàng")]
    pub label: String,
    /// Bản đang chạy khác `world.toml`.
    pub overridden: bool,
    /// Mã dòng mới nhất trong lịch sử (0 khi chưa sửa lần nào); gửi lại khi sửa để biết có ai vừa sửa không.
    pub version: u64,
    pub at: Option<u64>,
    pub actor: Option<String>,
    pub note: Option<String>,
    /// Bản đã lưu không áp dụng được lúc khởi động (đang chạy mặc định): các lỗi.
    pub invalid: Option<Vec<String>>,
    /// Đang chạy bản sửa, và mục này trong `world.toml` đã đổi sau lúc lưu bản sửa (hash mặc định khác `base_hash`
    /// của dòng đó). Bản sửa vẫn chạy; `DELETE` để về mặc định mới, hay `POST /config/{key}/keep` để giữ.
    pub default_changed: bool,
    /// Đang chạy bản sửa lưu trước khi có dấu mặc định (`base_hash` NULL): không biết `world.toml` có đổi sau đó không.
    pub base_unknown: bool,
}

fn key_out(a: &Admin, key: &'static str, row: Option<&ConfigVersion>) -> ConfigKeyOut {
    let cat = a.shared.cat();
    let def = a.shared.catalog.default_catalog();
    let overridden = match (
        Patch::current(key, &cat, &def),
        Patch::current(key, &def, &def),
    ) {
        // Số bảng dòng và các bảng cũ (server tự giữ) không làm `gear` thành "đã sửa".
        (Some(now), Some(base)) if key == tuning::GEAR => {
            tuning::diff(&now.to_json(), &base.to_json())
                .iter()
                .any(|c| !gear::kept_by_server(&c.path))
        }
        (now, base) => now != base,
    };
    let invalid = a.shared.catalog.invalid().remove(key);
    // Bản đang chạy là bản sửa: dòng mới nhất có giá trị và đã áp dụng được (bản lỗi thì đang chạy mặc định).
    let running = row.filter(|r| r.value.is_some() && invalid.is_none());
    ConfigKeyOut {
        key,
        label: label(key),
        overridden,
        version: row.map_or(0, |r| r.id),
        at: row.map(|r| r.at),
        actor: row.map(|r| r.actor.clone()),
        note: row.and_then(|r| r.note.clone()),
        invalid,
        default_changed: running.is_some_and(|r| a.shared.catalog.default_changed(r)),
        base_unknown: running.is_some_and(|r| r.base_hash.is_none()),
    }
}

/// Các mục sửa được: có bản sửa không, phiên bản, ai sửa lúc nào, bản lỗi lúc khởi động.
#[utoipa::path(get, path = "/config", tag = "Cấu hình",
    responses((status = 200, body = ApiResponse<Vec<ConfigKeyOut>>)))]
pub(crate) async fn list(State(a): State<Admin>) -> ApiResult<Vec<ConfigKeyOut>> {
    let rows = latest(&a).await?;
    Ok(Json(
        tuning::KEYS
            .iter()
            .map(|k| key_out(&a, k, rows.iter().find(|r| r.key == *k)))
            .collect(),
    ))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ConfigValueOut {
    #[serde(flatten)]
    pub info: ConfigKeyOut,
    /// Bản đang chạy (cùng dạng gửi lên khi sửa). `mob_drops` chỉ gồm quái khác mặc định.
    #[schema(value_type = Object)]
    pub value: Value,
    /// Bản của `world.toml`.
    #[schema(value_type = Object)]
    pub default: Value,
}

fn value_of(key: &str, cat: &Catalog, def: &Catalog) -> Value {
    Patch::current(key, cat, def).map_or(Value::Null, |p| p.to_json())
}

/// Một mục: bản đang chạy và bản mặc định.
#[utoipa::path(get, path = "/config/{key}", tag = "Cấu hình",
    params(("key" = String, Path, description = "Một trong `tuning::KEYS`: level_exp, maps, npcs, portals, mobs, spawns, quests, drop_bands, mob_drops, drop_quality, shops, kim_exchange, map_bosses, gift_codes, lucky_flip, smith, crafts, open, gear, welfare, daily, level_mail, world_bosses, market, alerts, donate, battle, character, auto, activity, arena, clan_camp, clan_raid, clan_siege, ground, luyen_nguc, clan_rules, gold_bar, mob_ai, elements, item_groups, clan_core, pets, spend_event, topup_event, snow_event, pin_lock, referral, clan_war, profile, site, login_notice, package_guard, npc_menu, trials")),
    responses(
        (status = 200, body = ApiResponse<ConfigValueOut>),
        (status = 404, description = "Không có mục này", body = ApiErrorBody),
    ))]
pub(crate) async fn get(
    State(a): State<Admin>,
    PathArg(key): PathArg<String>,
) -> ApiResult<ConfigValueOut> {
    check_key(&key)?;
    let k = tuning::KEYS.into_iter().find(|x| *x == key).unwrap_or("");
    let row = version_of(&a, k).await?;
    let (cat, def) = (a.shared.cat(), a.shared.catalog.default_catalog());
    let (mut value, mut default) = (value_of(k, &cat, &def), value_of(k, &def, &def));
    // Bảng cũ của cánh không gửi ra: admin không sửa, server tự giữ khi lưu (`gear::carry`).
    if k == tuning::GEAR {
        gear::hide_former(&mut value);
        gear::hide_former(&mut default);
    }
    Ok(Json(ConfigValueOut {
        info: key_out(&a, k, row.as_ref()),
        value,
        default,
    }))
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct DryRunQ {
    /// `true`: chỉ kiểm và trả khác biệt, không lưu, không áp dụng.
    #[serde(default)]
    pub(crate) dry_run: bool,
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct SetReq {
    /// Cả mục, cùng dạng `GET /config/{key}` trả trong `value`.
    #[schema(value_type = Object)]
    value: Value,
    /// `version` lúc đọc; khác bản mới nhất thì 409 (có người vừa sửa). Bỏ trống thì không kiểm.
    version: Option<u64>,
    /// Ghi chú cho lịch sử (tối đa 200 ký tự).
    #[serde(default)]
    note: String,
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ResetQ {
    /// `true`: chỉ kiểm và trả khác biệt.
    #[serde(default)]
    dry_run: bool,
    /// `version` lúc đọc; khác bản mới nhất thì 409.
    version: Option<u64>,
    /// Ghi chú cho lịch sử.
    #[serde(default)]
    note: String,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ApplyOut {
    pub(crate) key: String,
    /// `false` khi `dryRun` hay khi có lỗi (chỉ ở dry run; áp dụng mà có lỗi thì 400).
    pub(crate) applied: bool,
    /// Phiên bản mới (khi đã lưu) hay phiên bản đang có.
    pub(crate) version: u64,
    /// Lỗi kiểm tra; rỗng là áp dụng được.
    pub(crate) problems: Vec<String>,
    /// Cảnh báo, không chặn (giá đổi quá 50%/200% so với mặc định…).
    pub(crate) warnings: Vec<String>,
    /// Khác biệt so với bản đang chạy, từng ô.
    #[schema(value_type = Vec<Object>)]
    pub(crate) changes: Vec<Change>,
}

/// Dựng bản mới của một mục từ catalog đang chạy.
pub(crate) type EditFn = Box<dyn FnOnce(&Catalog) -> Result<Value, ApiError> + Send>;

/// Bản mới của một mục.
pub(crate) enum Next {
    /// Cả mục.
    Value(Value),
    /// Về mặc định `world.toml`.
    Reset,
    /// Sửa từ bản đang chạy, đọc trong khoá sửa cấu hình (không ghi đè lần sửa của người khác vừa lưu).
    Edit(EditFn),
    /// Áp dụng lại một bản cũ, giữ dấu mặc định của bản đó: bản làm trên `world.toml` cũ vẫn báo lệch.
    Restore {
        value: Value,
        base_hash: Option<String>,
    },
    /// "Giữ bản sửa": lưu lại đúng bản đang chạy với dấu `world.toml` hiện tại (tắt báo lệch).
    Keep,
}

/// Mốc tiêu Kim: bỏ các đợt đã đóng từ lâu mà không còn ai chờ quà (`SpendRules::spare_closed`). Còn người chờ, hay không
/// đọc được database, thì giữ: bỏ là mất quà của họ.
async fn drop_paid_events(a: &Admin, rules: &mut SpendRules) {
    let mut paid = Vec::new();
    for c in rules.spare_closed() {
        let needs: Vec<SpendNeed> = c.milestones.iter().map(|m| (m.id, m.need as u64)).collect();
        match a.shared.store.spend_owed(c.event_id, &needs).await {
            Ok(owed) if owed.is_empty() => paid.push(c.event_id),
            Ok(_) => {}
            Err(e) => tracing::error!(
                "mốc tiêu Kim: không đọc được người còn quà của đợt {}: {e:?}",
                c.event_id
            ),
        }
    }
    rules.closed.retain(|c| !paid.contains(&c.event_id));
}

/// Mốc nạp: như [`drop_paid_events`], người còn quà tính theo tiền nạp trong khoảng giờ của đợt.
async fn drop_paid_topup(a: &Admin, rules: &mut TopupRules) {
    let mut paid = Vec::new();
    for c in rules.spare_closed() {
        let needs: Vec<SpendNeed> = c.milestones.iter().map(|m| (m.id, m.need as u64)).collect();
        match a
            .shared
            .store
            .topup_owed(c.event_id, c.start, c.end, &needs)
            .await
        {
            Ok(owed) if owed.is_empty() => paid.push(c.event_id),
            Ok(_) => {}
            Err(e) => tracing::error!(
                "mốc nạp: không đọc được người còn quà của đợt {}, giữ đợt này: {e:?}",
                c.event_id
            ),
        }
    }
    rules.closed.retain(|c| !paid.contains(&c.event_id));
}

/// Sự kiện Noel: như [`drop_paid_events`], xét cả hai bảng mốc.
async fn drop_paid_snow(a: &Admin, rules: &mut SnowRules) {
    let mut paid = Vec::new();
    for c in rules.spare_closed() {
        let needs = game_server::snow_needs([&c.box_milestones, &c.build_milestones]);
        match a.shared.store.snow_owed(c.event_id, &needs).await {
            Ok(ids) if ids.is_empty() => paid.push(c.event_id),
            Ok(_) => {}
            Err(e) => tracing::error!(
                "sự kiện Noel: không đọc được người còn quà của đợt {}, giữ đợt này: {e:?}",
                c.event_id
            ),
        }
    }
    rules.closed.retain(|c| !paid.contains(&c.event_id));
}

/// Kiểm `next`, so với bản đang chạy, lưu và áp dụng khi không phải dry run.
/// `detail` (như một dòng `PATCH /map-bosses/{spawn}`) ghi thêm vào lịch sử thao tác.
#[allow(clippy::too_many_arguments)]
pub(crate) async fn apply(
    a: &Admin,
    actor: &Actor,
    key: &str,
    next: Next,
    version: Option<u64>,
    note: &str,
    dry_run: bool,
    action: &str,
    detail: Option<Value>,
) -> ApiResult<ApplyOut> {
    check_key(key)?;
    let note = note.trim();
    if note.chars().count() > NOTE_MAX {
        return Err(ApiError::invalid(AdminError::NoteTooLong {
            max: NOTE_MAX as u64,
        }));
    }
    // Một lần sửa mỗi lúc: đọc phiên bản, kiểm, lưu, thay bản đang chạy liền một mạch.
    let _guard = a.config_lock.lock().await;
    let current = version_of(a, key).await?;
    let current_version = current.as_ref().map_or(0, |r| r.id);
    // Dấu mặc định của bản sửa đang chạy (bản lỗi lúc khởi động thì đang chạy mặc định: không có).
    let running_base = current
        .filter(|r| r.value.is_some() && !a.shared.catalog.invalid().contains_key(key))
        .map(|r| r.base_hash);
    let reset = matches!(next, Next::Reset);
    let keep = matches!(next, Next::Keep);
    // Bản gửi lên: ô chỉ sửa trong world.toml (`tuning::locked`) phải giữ số world.toml. Quay lại bản cũ thì các ô đó tự
    // lấy theo world.toml đang nạp (`Patch::apply`).
    let strict = matches!(next, Next::Value(_));
    let r = async move {
        if let Some(v) = version.filter(|v| *v != current_version) {
            return Err(ApiError::new(
                ErrorCode::StaleVersion,
                &AdminError::StaleConfig {
                    current: current_version,
                    yours: v,
                },
            ));
        }
        let (cat, def) = (a.shared.cat(), a.shared.catalog.default_catalog());
        // Dấu mặc định lưu kèm: bản cũ đem lại thì giữ dấu của nó, còn lại là dấu world.toml đang nạp.
        let mut kept_base = None;
        // Sửa tiếp một bản sửa đang chạy (cả mục hay một ô) giữ dấu của bản đó: `world.toml` đổi sau lúc lưu thì vẫn
        // báo lệch, các ô không đụng tới vẫn là số cũ. Chỉ "Giữ bản sửa" hay về mặc định mới tắt báo lệch.
        let edit_base = running_base;
        let next = match next {
            Next::Value(v) => {
                kept_base = edit_base;
                Some(v)
            }
            // Lật hình, Mốc tiêu, Mốc nạp, Sự kiện Noel về mặc định vẫn lưu thành một bản: mã đợt, id mốc lớn nhất, các đợt
            // đã đóng (`lucky::carry`, `spend::carry`, `topup::carry`) phải còn sau khi khởi động lại (`world.toml` không có
            // các số này: đợt đang chạy sẽ thành đợt khác, quà mốc gửi lại).
            Next::Reset
                if matches!(
                    key,
                    tuning::LUCKY_FLIP
                        | tuning::SPEND_EVENT
                        | tuning::TOPUP_EVENT
                        | tuning::SNOW_EVENT
                ) =>
            {
                Some(value_of(key, &def, &def))
            }
            // Cánh, cải trang bốc theo bảng khác bảng của `world.toml` vẫn cần bảng đó (`gear::carry`).
            Next::Reset if key == tuning::GEAR && !gear::resets_clean(&cat.gear, &def.gear) => {
                Some(value_of(key, &def, &def))
            }
            Next::Reset => None,
            Next::Edit(f) => {
                kept_base = edit_base;
                Some(f(&cat)?)
            }
            Next::Restore { value, base_hash } => {
                kept_base = Some(base_hash);
                Some(value)
            }
            Next::Keep => Some(value_of(key, &cat, &def)),
        };
        let result = match &next {
            Some(v) => Patch::from_json(key, v).map_err(|e| vec![e]).and_then(|p| {
                if let Patch::ItemGroups(g) = &p {
                    groups_in_use(&cat, g)?;
                }
                match tuning::locked(&p, &def) {
                    l if strict && !l.is_empty() => Err(l),
                    _ => tuning::patched(&cat, &def, &p),
                }
            }),
            None => match key == tuning::ITEM_GROUPS {
                true => groups_in_use(&cat, &def.item_groups),
                false => Ok(()),
            }
            .and_then(|()| {
                tuning::reset(&cat, &def, key).map_err(|p| match p.is_empty() {
                    true => vec![game_i18n::vi(&AdminError::ResetFailed)],
                    false => p,
                })
            }),
        };
        // Boss thế giới đang mở phiên: chờ phiên kết thúc (máu, bảng thưởng của phiên đang đánh không đổi giữa chừng).
        let result = match result {
            // "Giữ bản sửa" không đổi số nào: không cần chờ phiên boss.
            Ok(n) if key == tuning::WORLD_BOSSES && !keep => match a.shared.bosses.busy(&n)[..] {
                [] => Ok(n),
                ref busy => Err(vec![game_i18n::vi(&AdminError::WorldBossOpen {
                    spawns: format!("{busy:?}"),
                    reason: game_core::boss::BOSS_OPEN.to_string(),
                })]),
            },
            r => r,
        };
        // Bảng EXP: không hạ cấp tối đa xuống dưới cấp nhân vật cao nhất (cả về mặc định, quay lại bản cũ). Nhân vật trên
        // cấp tối đa không vỡ gì (`gain_exp` giữ cấp, EXP chặn ở thanh cấp cao nhất) nhưng không còn lên cấp, thanh EXP
        // sai; quái, nhiệm vụ, quà theo cấp do `Catalog::problems` kiểm.
        let result = match result {
            Ok(n) if key == tuning::LEVEL_EXP && n.max_level() < cat.max_level() => {
                let top = a
                    .shared
                    .store
                    .ranking_top(game_core::ranking::Source::Level(None), 1)
                    .await?;
                match top.first().filter(|r| r.value > n.max_level() as u32) {
                    Some(r) => Err(vec![game_i18n::vi(&AdminError::LevelBelowPlayers {
                        max: n.max_level().into(),
                        level: r.value.into(),
                        name: r.name.clone(),
                    })]),
                    None => Ok(n),
                }
            }
            r => r,
        };
        // Lật hình: mã đợt và id mốc lớn nhất do server đặt theo bản đang chạy (docs/rules/lucky.md#mã-đợt-và-mã-mốc).
        let result = match result {
            Ok(mut n) if key == tuning::LUCKY_FLIP => {
                game_core::lucky::carry(&cat.lucky_flip, &mut n.lucky_flip, a.now());
                Ok(n)
            }
            // Mốc tiêu: như trên, và các đợt vừa đóng để trả quà chưa nhận (docs/rules/spend.md#hết-đợt).
            Ok(mut n) if key == tuning::SPEND_EVENT => {
                game_core::spend::carry(&cat.spend_event, &mut n.spend_event, a.now());
                drop_paid_events(a, &mut n.spend_event).await;
                Ok(n)
            }
            // Mốc nạp: như Mốc tiêu; đợt đóng ghi khoảng giờ đã đếm tiền nạp (docs/rules/topup.md#hết-đợt).
            Ok(mut n) if key == tuning::TOPUP_EVENT => {
                game_core::topup::carry(&cat.topup_event, &mut n.topup_event, a.now());
                drop_paid_topup(a, &mut n.topup_event).await;
                Ok(n)
            }
            Ok(mut n) if key == tuning::SNOW_EVENT => {
                game_core::snow::carry(&cat.snow_event, &mut n.snow_event, a.now());
                drop_paid_snow(a, &mut n.snow_event).await;
                Ok(n)
            }
            // Cánh, cải trang đã có giữ dòng của bảng lúc bốc (docs/rules/items.md#sửa-bảng-dòng).
            Ok(mut n) if key == tuning::GEAR => {
                gear::carry(&cat.gear, &mut n.gear);
                Ok(n)
            }
            r => r,
        };
        // Không qua kiểm tra vẫn trả khác biệt (so bản gửi lên, hay `world.toml` khi về mặc định), để màn "So với mặc
        // định" không báo "giống hệt" chỉ vì bản đó đang bị chặn (boss đang mở phiên, bản sửa khác tham chiếu tới…).
        let cur_value = value_of(key, &cat, &def);
        let mut changes = match (&result, &next) {
            (Ok(n), _) => tuning::diff(&cur_value, &value_of(key, n, &def)),
            (Err(_), Some(v)) => tuning::diff(&cur_value, v),
            (Err(_), None) => tuning::diff(&cur_value, &value_of(key, &def, &def)),
        };
        // Số bảng dòng và các bảng cũ do server tự giữ, không phải ô admin sửa.
        if key == tuning::GEAR {
            changes.retain(|c| !gear::kept_by_server(&c.path));
        }
        let problems = result.as_ref().err().cloned().unwrap_or_default();
        let mut warnings = match &result {
            Ok(n) => tuning::warnings(key, n, &def),
            Err(_) => Vec::new(),
        };
        // Bảng EXP đang chạy đã khác world.toml: so thêm với bản đang chạy (người chơi đang theo bản này).
        if let Ok(n) = &result {
            if key == tuning::LEVEL_EXP && cat.level_exp != def.level_exp {
                for w in tuning::levels::warnings(n, &cat, "bản đang chạy") {
                    if !warnings.contains(&w) {
                        warnings.push(w);
                    }
                }
            }
        }
        if let Ok(n) = &result {
            if key == tuning::LUCKY_FLIP {
                warnings.extend(game_core::lucky::save_warnings(
                    &cat.lucky_flip,
                    &n.lucky_flip,
                    a.now(),
                ));
            }
            if key == tuning::ARENA {
                // Mục Phần thưởng của hộp Khiêu chiến hiện, ẩn, đổi mức ngay với mọi người online.
                game_server::admin_support::resend_duel_prize(&a.shared);
            }
            if key == tuning::SPEND_EVENT {
                warnings.extend(game_core::spend::save_warnings(
                    &cat.spend_event,
                    &n.spend_event,
                    a.now(),
                ));
            }
            if key == tuning::TOPUP_EVENT {
                warnings.extend(game_core::topup::save_warnings(
                    &cat.topup_event,
                    &n.topup_event,
                    a.now(),
                ));
            }
            if key == tuning::SNOW_EVENT {
                warnings.extend(game_core::snow::save_warnings(&cat.snow_event, n, a.now()));
            }
        }
        let mut out = ApplyOut {
            key: key.to_string(),
            applied: false,
            version: current_version,
            problems,
            warnings,
            changes,
        };
        let next_cat = match result {
            Ok(n) if !dry_run => n,
            Ok(_) => return Ok(out),
            Err(p) if dry_run => {
                out.problems = p;
                return Ok(out);
            }
            Err(p) => {
                return Err(ApiError::new(
                    ErrorCode::ConfigInvalid,
                    &AdminError::ConfigProblems {
                        count: p.len() as u64,
                        first: p.first().cloned().unwrap_or_default(),
                    },
                )
                .with_details(json!({ "problems": p })))
            }
        };
        // Lưu bản chuẩn hoá (đã đọc lại), để lịch sử và lần khởi động sau đọc đúng như vừa kiểm.
        let saved = next
            .as_ref()
            .map(|_| value_of(key, &next_cat, &def).to_string());
        let id = a
            .shared
            .store
            .config_save(ConfigVersion {
                id: 0,
                key: key.to_string(),
                value: saved,
                at: a.now(),
                actor: actor.0.clone(),
                note: (!note.is_empty()).then(|| note.to_string()),
                base_hash: next
                    .as_ref()
                    .and(kept_base.unwrap_or_else(|| a.shared.catalog.default_hash(key))),
            })
            .await?;
        a.shared.catalog.replace(next_cat, key);
        if out.changes.is_empty() {
            // Không số nào đổi ("Giữ bản sửa", lưu lại y nguyên): khỏi gửi lại cho người chơi.
            out.applied = true;
            out.version = id;
            return Ok(out);
        }
        if key == tuning::OPEN {
            // Phí mở trứng/rương: client chỉ hỏi một lần lúc vào game, gửi lại cho mọi người đang online.
            game_server::admin_support::resend_open_fees(&a.shared);
        }
        if key == tuning::MAP_BOSSES {
            // Đồng hồ boss bản đồ cũng tự đồng bộ mỗi 0,5 s; gọi luôn để bảng trạng thái đúng ngay.
            game_server::admin_support::map_boss_refresh(&a.shared);
        }
        if key == tuning::WORLD_BOSSES {
            // Mỗi phiên boss giữ bản cấu hình riêng: đưa về bản vừa lưu ngay (đã kiểm không boss nào đang mở). Boss vừa
            // mở xen vào giữa thì đồng hồ boss đưa về sau khi phiên đó hết (`tasks::boss::run`).
            a.shared
                .bosses
                .reconfigure(&a.shared.cat(), game_core::common::time::now_ms(), false);
        }
        if key == tuning::MOBS || key == tuning::SPAWNS {
            // Tên, cấp quái và chỗ đứng nằm trong gói Mobs: gửi lại cho mọi khu đang có người.
            game_server::admin_support::resend_mobs(&a.shared);
        }
        if key == tuning::LEVEL_EXP {
            // EXP cần lên cấp nằm trong CharacterInfo: mỗi người online đọc lại nhân vật (như `gear`), ai có EXP vượt mốc
            // mới thì lên cấp ngay; đang trong trận thì khi trận xong.
            game_server::admin_support::resend_level_exp(&a.shared);
        }
        if key == tuning::MARKET {
            // Câu luật, phí, giờ trong MarketInfo: client giữ gói từ lần mở chợ trước, gửi lại cho mọi người online.
            game_server::admin_support::resend_market_info(&a.shared).await;
        }
        if key == tuning::CHARACTER || key == tuning::ELEMENTS {
            // Chỉ số nhân vật tính lại theo `[character]` và `[[element]]`: mỗi người online nhận lại CharacterInfo (như
            // `gear`).
            game_server::admin_support::resend_character(&a.shared);
        }
        if key == tuning::GROUND {
            // `Ground` giữ bản `[ground]` riêng (dọn đồ hết hạn chạy ngoài mọi việc): đặt lại ngay, lần nhặt, rơi, dọn sau
            // theo số mới.
            a.shared.ground.set_rules(a.shared.cat().ground);
        }
        if key == tuning::CLAN_CORE {
            // Sổ sứ quân dùng luật mới ngay (không đuổi, không hạ chức ai); Config (phí, cấp lập, số góp) gửi lại cho mọi người
            // online, client tự xin lại Mine (quân số, duy trì, cấp kế).
            game_server::admin_support::clan_core_changed(&a.shared).await;
        }
        if key == tuning::DONATE {
            // Nút Nạp Kim trong game hiện, ẩn ngay với mọi người online (bật tắt nền tảng, mở hay đóng donate).
            game_server::admin_support::resend_donate_button(&a.shared);
        }
        if key == tuning::REFERRAL {
            // Tab Mã giới thiệu trong Phúc lợi hiện, ẩn ngay với mọi người online.
            game_server::admin_support::resend_referral(&a.shared);
        }
        if key == tuning::SPEND_EVENT {
            // Tab Mốc tiêu của mọi người online: giờ, mốc, quà mới (docs/rules/spend.md).
            game_server::admin_support::resend_spend(&a.shared);
        }
        if key == tuning::TOPUP_EVENT {
            // Tab Mốc nạp của mọi người online: giờ, mốc, quà mới, tổng tiền nạp theo khoảng giờ mới (docs/rules/topup.md).
            game_server::admin_support::resend_topup(&a.shared);
        }
        if key == tuning::SNOW_EVENT {
            // NPC, giờ, công thức, mốc của Sự kiện Noel (docs/rules/snow.md): người online thấy ngay.
            game_server::admin_support::resend_snow(&a.shared);
        }
        if key == tuning::SMITH {
            // Luật Bảo thạch (`[smith.gem]`): GemRules gửi lại cho mọi người online; chỉ số đá, % sao nằm trong bản ghi món và
            // CharacterInfo nên các gói đó cũng gửi lại (như `gear`).
            game_server::admin_support::resend_gem_rules(&a.shared);
            game_server::admin_support::resend_gear(&a.shared);
        }
        if key == tuning::GEAR || key == tuning::PETS {
            // Chỉ số món (bản ghi món), chỉ số nhân vật (CharacterInfo) tính lại theo `[gear]` và dòng gốc của thú cưng:
            // mỗi người online nhận lại các gói đó, phiên của họ tự đọc nhân vật nên không lẫn với gói đang xử lý.
            game_server::admin_support::resend_gear(&a.shared);
        }
        out.applied = true;
        out.version = id;
        Ok(out)
    }
    .await;
    if dry_run {
        return r.map(Json);
    }
    let mut request = json!({ "version": version, "note": note, "reset": reset });
    if let Some(d) = detail {
        request["patch"] = d;
    }
    done(a, actor, action, Some(format!("config:{key}")), request, r).await
}

/// Nhóm vật phẩm bảng rơi đang trỏ tới (`ground::item_group_uses` của bản đang chạy) mà `groups` không có: mỗi nhóm một
/// câu kèm các chỗ dùng. Đổi mã nhóm cũng là bỏ mã cũ.
fn groups_in_use(
    cat: &Catalog,
    groups: &[game_core::ground::ItemGroup],
) -> Result<(), Vec<String>> {
    let bad: Vec<String> = game_core::ground::item_group_uses(cat)
        .into_iter()
        .filter(|(k, _)| !groups.iter().any(|g| g.key == *k))
        .map(|(key, places)| {
            game_i18n::vi(&AdminError::ItemGroupInUse {
                key,
                places: places.join(", "),
            })
        })
        .collect();
    if bad.is_empty() {
        Ok(())
    } else {
        Err(bad)
    }
}

/// Thay cả mục (kiểm như lúc khởi động). `dryRun=true` chỉ kiểm và trả khác biệt.
#[utoipa::path(put, path = "/config/{key}", tag = "Cấu hình",
    params(("key" = String, Path, description = "Mục cấu hình"), DryRunQ),
    request_body = SetReq,
    responses(
        (status = 200, body = ApiResponse<ApplyOut>),
        (status = 400, description = "Không qua kiểm tra; `details.problems` là các lỗi", body = ApiErrorBody),
        (status = 404, description = "Không có mục này", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa (version cũ)", body = ApiErrorBody),
    ))]
pub(crate) async fn set(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(key): PathArg<String>,
    QueryArg(q): QueryArg<DryRunQ>,
    Body(req): Body<SetReq>,
) -> ApiResult<ApplyOut> {
    let action = format!("config.{key}.set");
    apply(
        &a,
        &actor,
        &key,
        Next::Value(req.value),
        req.version,
        &req.note,
        q.dry_run,
        &action,
        None,
    )
    .await
}

/// Về mặc định `world.toml` (lưu một dòng `value = null`).
#[utoipa::path(delete, path = "/config/{key}", tag = "Cấu hình",
    params(("key" = String, Path, description = "Mục cấu hình"), ResetQ),
    responses(
        (status = 200, body = ApiResponse<ApplyOut>),
        (status = 404, description = "Không có mục này", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa (version cũ)", body = ApiErrorBody),
    ))]
pub(crate) async fn reset(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(key): PathArg<String>,
    QueryArg(q): QueryArg<ResetQ>,
) -> ApiResult<ApplyOut> {
    let action = format!("config.{key}.reset");
    apply(
        &a,
        &actor,
        &key,
        Next::Reset,
        q.version,
        &q.note,
        q.dry_run,
        &action,
        None,
    )
    .await
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct VersionOut {
    pub id: u64,
    pub at: u64,
    pub actor: String,
    pub note: Option<String>,
    /// Dòng "về mặc định".
    pub reset: bool,
    /// Bản đã lưu (`null` khi `reset`).
    #[schema(value_type = Option<Object>)]
    pub value: Option<Value>,
}

fn version_out(v: ConfigVersion) -> VersionOut {
    VersionOut {
        id: v.id,
        at: v.at,
        actor: v.actor,
        note: v.note,
        reset: v.value.is_none(),
        value: v.value.and_then(|t| serde_json::from_str(&t).ok()),
    }
}

/// Các bản đã lưu của một mục, mới nhất trước.
#[utoipa::path(get, path = "/config/{key}/history", tag = "Cấu hình",
    params(("key" = String, Path, description = "Mục cấu hình"), PageQ),
    responses(
        (status = 200, body = ApiResponse<Page<VersionOut>>),
        (status = 404, description = "Không có mục này", body = ApiErrorBody),
    ))]
pub(crate) async fn history(
    State(a): State<Admin>,
    PathArg(key): PathArg<String>,
    QueryArg(q): QueryArg<PageQ>,
) -> ApiResult<Page<VersionOut>> {
    check_key(&key)?;
    let (limit, offset) = (q.limit(game_storage::CONFIG_HISTORY_MAX), q.offset());
    let p = a.shared.store.config_history(&key, limit, offset).await?;
    Ok(Json(Page {
        items: p.rows.into_iter().map(version_out).collect(),
        total: p.total,
        limit,
        offset,
    }))
}

/// Áp dụng lại một bản cũ (kiểm như thường; bản "về mặc định" thì về mặc định).
#[utoipa::path(post, path = "/config/{key}/restore/{id}", tag = "Cấu hình",
    params(
        ("key" = String, Path, description = "Mục cấu hình"),
        ("id" = u64, Path, description = "Mã dòng trong lịch sử"),
        ResetQ,
    ),
    responses(
        (status = 200, body = ApiResponse<ApplyOut>),
        (status = 400, description = "Bản cũ không còn hợp lệ với dữ liệu hiện tại", body = ApiErrorBody),
        (status = 404, description = "Không có mục hay phiên bản này", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa (version cũ)", body = ApiErrorBody),
    ))]
pub(crate) async fn restore(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg((key, id)): PathArg<(String, u64)>,
    QueryArg(q): QueryArg<ResetQ>,
) -> ApiResult<ApplyOut> {
    check_key(&key)?;
    let Some(row) = a
        .shared
        .store
        .config_get(id)
        .await?
        .filter(|r| r.key == key)
    else {
        return Err(ApiError::not_found(AdminError::NoConfigVersion {
            id,
            key: key.clone(),
        }));
    };
    let value = match row.value {
        Some(t) => Next::Restore {
            value: serde_json::from_str(&t).map_err(ApiError::server)?,
            base_hash: row.base_hash,
        },
        None => Next::Reset,
    };
    let note = if q.note.trim().is_empty() {
        game_i18n::vi(&AdminText::Restored { id })
    } else {
        q.note
    };
    let action = format!("config.{key}.restore");
    apply(
        &a, &actor, &key, value, q.version, &note, q.dry_run, &action, None,
    )
    .await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct KeepReq {
    /// `version` lúc đọc; khác bản mới nhất thì 409. Bỏ trống thì lấy bản sửa đang chạy lúc gọi.
    version: Option<u64>,
    /// Ghi chú cho lịch sử, bắt buộc khi áp dụng (vì sao vẫn chạy bản sửa khi world.toml đã đổi); dry run thì bỏ trống
    /// được.
    #[serde(default)]
    note: String,
}

/// "Giữ bản sửa" (báo lệch world.toml): lưu lại đúng bản đang chạy với dấu `world.toml` hiện tại, nên
/// `defaultChanged` và `baseUnknown` tắt. Không đổi gì của game; ghi chú bắt buộc; có lịch sử và audit
/// `config.<key>.keep`.
#[utoipa::path(post, path = "/config/{key}/keep", tag = "Cấu hình",
    params(("key" = String, Path, description = "Mục cấu hình"), DryRunQ),
    request_body = KeepReq,
    responses(
        (status = 200, body = ApiResponse<ApplyOut>),
        (status = 400, description = "Thiếu ghi chú, hay mục đang chạy mặc định (không có bản sửa để giữ)", body = ApiErrorBody),
        (status = 404, description = "Không có mục này", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa (version cũ)", body = ApiErrorBody),
    ))]
pub(crate) async fn keep(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(key): PathArg<String>,
    QueryArg(q): QueryArg<DryRunQ>,
    Body(req): Body<KeepReq>,
) -> ApiResult<ApplyOut> {
    check_key(&key)?;
    let invalid = a.shared.catalog.invalid().contains_key(&key);
    let Some(row) = version_of(&a, &key)
        .await?
        .filter(|r| r.value.is_some() && !invalid)
    else {
        return Err(ApiError::invalid(AdminError::NothingToKeep { key }));
    };
    if !q.dry_run && req.note.trim().is_empty() {
        return Err(ApiError::invalid(AdminError::KeepNeedsNote));
    }
    let action = format!("config.{key}.keep");
    apply(
        &a,
        &actor,
        &key,
        Next::Keep,
        req.version.or(Some(row.id)),
        &req.note,
        q.dry_run,
        &action,
        None,
    )
    .await
}
