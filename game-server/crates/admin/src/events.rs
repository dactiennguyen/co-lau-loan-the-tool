//! Boss, kiểm `world.toml`, mô phỏng trận (`docs/rules/admin.md`). Sự kiện ở `server_events.rs`.

use game_core::common::Quality;
use std::time::Duration;

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use utoipa::ToSchema;

use game_core::admin::AdminError;
use game_core::boss::{End, Phase};
use game_core::data::Catalog;
use game_core::model::{Character, Equipped, Player, SkillLevel};
use game_core::sim::{self, Policy, RUNS_MAX};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg};
use super::Admin;

pub use game_server::events::Events;

/// Mô phỏng dừng sau chừng này và báo phần đã chạy.
pub const SIM_TIMEOUT: Duration = Duration::from_secs(10);

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct BossOut {
    pub spawn: u32,
    pub name: String,
    pub map: u16,
    pub map_name: String,
    /// "waiting", "open", "killed", "escaped".
    #[schema(example = "waiting")]
    pub phase: &'static str,
    pub session: u32,
    pub hp: u32,
    pub max_hp: u32,
    pub fighting: u16,
    pub players: u16,
    pub started: u64,
    pub ends_at: Option<u64>,
    pub next_open: u64,
    pub daily: Option<String>,
    pub open_mins: u32,
}

fn boss_rows(a: &Admin) -> Vec<BossOut> {
    let cat = &a.shared.cat();
    a.shared
        .bosses
        .spawns()
        .into_iter()
        .filter_map(|spawn| {
            let pool = a.shared.bosses.get(spawn)?;
            let (name, map, map_name) = game_server::admin_support::boss_names(cat, spawn);
            let s = pool.snapshot();
            Some(BossOut {
                spawn,
                name,
                map,
                map_name,
                phase: match pool.phase {
                    Phase::Waiting => "waiting",
                    Phase::Open => "open",
                    Phase::Over(End::Killed) => "killed",
                    Phase::Over(End::Escaped) => "escaped",
                },
                session: pool.session,
                hp: pool.hp,
                max_hp: pool.def.hp,
                fighting: s.fighting,
                players: s.players,
                started: pool.started,
                ends_at: pool.ends_at(),
                next_open: pool.next_open,
                daily: pool.def.daily.clone(),
                open_mins: pool.def.open_mins,
            })
        })
        .collect()
}

/// Trạng thái từng boss: phiên, máu, người đang đánh, giờ mở tiếp theo.
#[utoipa::path(get, path = "/bosses", tag = "Boss và sự kiện",
    responses((status = 200, body = ApiResponse<Vec<BossOut>>)))]
pub(crate) async fn bosses(State(a): State<Admin>) -> Json<Vec<BossOut>> {
    Json(boss_rows(&a))
}

/// Một dòng của bảng sát thương: hạng trong bậc (sát thương giảm dần, bằng nhau thì ai vào trước đứng trên).
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct BossBoardRow {
    rank: u32,
    id: i64,
    name: String,
    level: u16,
    damage: u64,
}

/// Một bậc (khung cấp nhân vật) của phiên.
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct BossBoardTier {
    tier: u8,
    min_level: u16,
    /// 0: không giới hạn trên.
    max_level: u16,
    /// Sát thương tối thiểu để có quà tham gia.
    threshold: u64,
    /// Số người đã gây sát thương trong bậc (bảng chỉ có 64 dòng đầu).
    count: u32,
    /// Số người đủ ngưỡng và tổng sát thương của cả bậc (không chỉ 64 dòng của bảng).
    reached: u32,
    total_damage: u64,
    rows: Vec<BossBoardRow>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct BossBoardKiller {
    id: i64,
    name: String,
    tier: u8,
    damage: u64,
}

/// Bảng công trạng của phiên đang mở hay vừa hết (như cửa sổ Bạch Hổ trong game).
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct BossBoardOut {
    spawn: u32,
    /// "waiting" (chưa có phiên nào), "open", "killed", "escaped".
    #[schema(example = "open")]
    phase: &'static str,
    session: u32,
    started: u64,
    hp: u32,
    max_hp: u32,
    killer: Option<BossBoardKiller>,
    tiers: Vec<BossBoardTier>,
}

/// Bảng sát thương từng bậc của boss thế giới (tối đa 64 người mỗi bậc).
#[utoipa::path(get, path = "/bosses/{spawn}/board", tag = "Boss và sự kiện",
    params(("spawn" = u32, Path, description = "Mã spawn của boss (`GET /bosses`)")),
    responses(
        (status = 200, body = ApiResponse<BossBoardOut>),
        (status = 404, description = "Không có boss ở spawn này", body = ApiErrorBody),
    ))]
pub(crate) async fn boss_board(
    State(a): State<Admin>,
    PathArg(spawn): PathArg<u32>,
) -> ApiResult<BossBoardOut> {
    let Some(mut pool) = a.shared.bosses.get(spawn) else {
        return Err(ApiError::not_found(AdminError::NoBoss {
            spawn: spawn.into(),
        }));
    };
    pool.advance(a.now());
    let b = pool.board(spawn, 0);
    let (phase, totals) = (pool.phase, pool.tier_totals());
    drop(pool);
    Ok(Json(BossBoardOut {
        spawn,
        phase: match phase {
            Phase::Waiting => "waiting",
            Phase::Open => "open",
            Phase::Over(End::Killed) => "killed",
            Phase::Over(End::Escaped) => "escaped",
        },
        session: b.session,
        started: b.started,
        hp: b.hp,
        max_hp: b.max_hp,
        killer: b.killer.map(|k| BossBoardKiller {
            id: k.id,
            name: k.name,
            tier: k.tier,
            damage: k.damage,
        }),
        tiers: b
            .tiers
            .into_iter()
            .zip(totals)
            .map(|(t, sum)| BossBoardTier {
                tier: t.tier,
                reached: sum.reached,
                total_damage: sum.damage,
                min_level: t.min_level,
                max_level: t.max_level,
                threshold: t.threshold,
                count: t.count,
                rows: t
                    .rows
                    .into_iter()
                    .map(|r| BossBoardRow {
                        rank: r.rank,
                        id: r.id,
                        name: r.name,
                        level: r.level,
                        damage: r.damage,
                    })
                    .collect(),
            })
            .collect(),
    }))
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct BossQueued {
    spawn: u32,
    /// Việc chạy nền boss mở phiên trong vòng 100 ms và báo cả server.
    queued: bool,
}

/// Gọi boss ra ngay.
#[utoipa::path(post, path = "/bosses/{spawn}/start", tag = "Boss và sự kiện",
    params(("spawn" = u32, Path, description = "Mã spawn của boss (`GET /bosses`)")),
    responses(
        (status = 200, body = ApiResponse<BossQueued>),
        (status = 404, description = "Không có boss ở spawn này", body = ApiErrorBody),
        (status = 409, description = "Boss đang mở", body = ApiErrorBody),
    ))]
pub(crate) async fn boss_start(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(spawn): PathArg<u32>,
) -> ApiResult<BossQueued> {
    let r = (|| {
        let Some(mut pool) = a.shared.bosses.get(spawn) else {
            return Err(ApiError::not_found(AdminError::NoBoss {
                spawn: spawn.into(),
            }));
        };
        if !pool.open_now(a.now()) {
            return Err(ApiError::conflict(AdminError::BossOpen));
        }
        // Việc chạy nền boss (mỗi 100 ms) mở phiên và báo cả server như lúc tới giờ.
        Ok(BossQueued {
            spawn,
            queued: true,
        })
    })();
    done(
        &a,
        &actor,
        "boss.start",
        Some(format!("spawn:{spawn}")),
        json!({}),
        r,
    )
    .await
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct Validated {
    /// File đã đọc.
    path: String,
    ok: bool,
    /// Mỗi lỗi một dòng.
    problems: Vec<String>,
}

/// Đọc lại `world.toml` server đang dùng và kiểm; không nạp vào server.
#[utoipa::path(post, path = "/world/validate", tag = "Dữ liệu",
    responses(
        (status = 200, body = ApiResponse<Validated>),
        (status = 409, description = "Server chạy bằng dữ liệu đi kèm, không có file", body = ApiErrorBody),
    ))]
pub(crate) async fn validate(State(a): State<Admin>) -> ApiResult<Validated> {
    let Some(path) = a.data_path.clone() else {
        return Err(ApiError::conflict(AdminError::NoWorldFile));
    };
    let p = path.to_string();
    let r = tokio::task::spawn_blocking(move || Catalog::load(&p))
        .await
        .map_err(ApiError::server)?;
    let problems: Vec<String> = match r {
        Ok(_) => Vec::new(),
        Err(e) => e
            .lines()
            .map(str::to_string)
            .filter(|l| !l.trim().is_empty())
            .collect(),
    };
    Ok(Json(Validated {
        path: path.to_string(),
        ok: problems.is_empty(),
        problems,
    }))
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct GearReq {
    /// Mã trang bị.
    item: u32,
    #[serde(default)]
    plus: u8,
    #[serde(default)]
    quality: u8,
    #[serde(default)]
    roll: u64,
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct SkillReq {
    id: u32,
    level: u8,
}

/// Nhân vật giả để mô phỏng.
#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct PlayerSpec {
    level: u16,
    /// 1 Hỏa, 2 Lôi, 4 Thủy.
    element: u8,
    /// Điểm tiềm năng đã cộng (4 chỉ số).
    #[serde(default)]
    alloc: [u16; 4],
    #[serde(default)]
    equipment: Vec<GearReq>,
    #[serde(default)]
    skills: Vec<SkillReq>,
}

/// Cần đúng một trong `characterId` (nhân vật thật) hay `player` (nhân vật giả); gửi cả hai thì 400.
#[derive(Debug, Deserialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct SimReq {
    character_id: Option<i64>,
    player: Option<PlayerSpec>,
    /// Mã quái (`GET /mobs`).
    mob: u32,
    /// Số trận (1–10000, mặc định 1000); quá 10 giây thì dừng và trả phần đã chạy.
    #[serde(default = "default_runs")]
    runs: u32,
    #[serde(default = "default_seed")]
    seed: u64,
    /// `"greedy"` (mặc định) hay `"greedy_skill"`.
    #[serde(default)]
    policy: String,
}

fn default_runs() -> u32 {
    1_000
}

fn default_seed() -> u64 {
    1
}

pub(crate) fn spec_player(cat: &Catalog, s: &PlayerSpec) -> Result<Player, ApiError> {
    if s.level == 0 || s.level > cat.max_level() {
        return Err(ApiError::invalid(AdminError::LevelRange {
            max: cat.max_level().into(),
        }));
    }
    if cat.element(s.element).is_none() {
        return Err(ApiError::invalid(AdminError::SimElement));
    }
    let mut equipment = Vec::new();
    for (i, g) in s.equipment.iter().enumerate() {
        let Some((d, e)) = cat
            .item(g.item)
            .and_then(|d| d.equip.as_ref().map(|e| (d, e)))
        else {
            return Err(ApiError::invalid(AdminError::NotGear { id: g.item.into() }));
        };
        if !Quality::is_valid_id(g.quality) || g.plus > game_core::smith::slot_plus_max(e.slot) {
            return Err(ApiError::invalid(AdminError::SimGearRange));
        }
        equipment.push(Equipped {
            slot: i as u8,
            item_id: g.item,
            durability: d.max_durability(),
            locked: true,
            plus: g.plus,
            element: 0,
            quality: g.quality,
            roll: g.roll,
            term: Default::default(),
            gems: Default::default(),
        });
    }
    let mut skills = Vec::new();
    for k in &s.skills {
        if cat.skill(k.id).is_none() {
            return Err(ApiError::invalid(AdminError::NoSkill { id: k.id.into() }));
        }
        skills.push(SkillLevel {
            skill_id: k.id,
            level: k.level,
        });
    }
    Ok(Player {
        character: Character {
            level: s.level,
            element: s.element,
            alloc: s.alloc,
            ..Default::default()
        },
        equipment,
        skills,
        ..Default::default()
    })
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SimOut {
    pub mob: String,
    pub mob_level: u16,
    pub player_level: u16,
    pub player_hp: u32,
    pub player_attack: u32,
    pub policy: &'static str,
    pub seed: u64,
    /// Số trận đã chạy; ít hơn `asked` khi quá `SIM_TIMEOUT` (dừng sớm, báo phần đã chạy).
    pub runs: u32,
    pub asked: u32,
    pub wins: u32,
    pub losses: u32,
    pub timeouts: u32,
    pub win_rate: f64,
    pub avg_player_turns: f64,
    pub avg_player_damage: f64,
    pub avg_mob_damage: f64,
    pub crit_rate: f64,
    pub miss_rate: f64,
    pub mob_miss_rate: f64,
    pub avg_hp_left_percent: f64,
    pub casts_per_battle: f64,
    pub elapsed_ms: u64,
}

/// Mô phỏng nhân vật đánh một loại quái nhiều trận (AI tham lam; một mô phỏng mỗi lúc).
#[utoipa::path(post, path = "/sim/battle", tag = "Dữ liệu", request_body = SimReq,
    responses(
        (status = 200, body = ApiResponse<SimOut>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
        (status = 429, description = "Đang chạy một mô phỏng khác", body = ApiErrorBody),
    ))]
pub(crate) async fn sim(State(a): State<Admin>, Body(req): Body<SimReq>) -> ApiResult<SimOut> {
    let cat = a.shared.cat();
    let Some(mob) = cat.mob(req.mob).cloned() else {
        return Err(ApiError::invalid(AdminError::NoMob { id: req.mob.into() }));
    };
    if req.runs == 0 || req.runs > RUNS_MAX {
        return Err(ApiError::invalid(AdminError::RunsRange {
            max: RUNS_MAX as u64,
        }));
    }
    let Some(policy) = Policy::parse(&req.policy) else {
        return Err(ApiError::invalid(AdminError::BadPolicy));
    };
    let player = match (req.character_id, &req.player) {
        (Some(_), Some(_)) => return Err(ApiError::invalid(AdminError::CharacterOrPlayer)),
        (Some(id), None) => {
            a.shared
                .store
                .player(id)
                .await?
                .ok_or_else(|| ApiError::not_found(AdminError::NoCharacter { id }))?
                .1
        }
        (None, Some(s)) => spec_player(&cat, s)?,
        (None, None) => return Err(ApiError::invalid(AdminError::NeedCharacterOrPlayer)),
    };
    let Ok(permit) = a.sim.clone().try_acquire_owned() else {
        return Err(ApiError::new(ErrorCode::SimBusy, &AdminError::SimBusy));
    };
    let fighter = sim::fighter(&cat, &player);
    let skills = sim::player_skills(&cat, &player);
    let (runs, seed) = (req.runs, req.seed);
    let started = std::time::Instant::now();
    let job = {
        let cat = cat.clone();
        let mob = mob.clone();
        let deadline = started + SIM_TIMEOUT;
        tokio::task::spawn_blocking(move || {
            // Giữ chỗ tới khi việc thật sự xong: không có hai mô phỏng chạy cùng lúc.
            let _permit = permit;
            let stop = || std::time::Instant::now() >= deadline;
            sim::run(&cat, fighter, &skills, &mob, runs, seed, policy, &stop)
        })
    };
    let rep = job.await.map_err(ApiError::server)?;
    Ok(Json(SimOut {
        mob: mob.name.clone(),
        mob_level: mob.level,
        player_level: player.character.level,
        player_hp: fighter.max_hp,
        player_attack: fighter.attack,
        policy: match policy {
            Policy::Greedy => "greedy",
            Policy::GreedySkill => "greedy_skill",
        },
        seed,
        runs: rep.runs,
        asked: rep.asked,
        wins: rep.wins,
        losses: rep.losses,
        timeouts: rep.timeouts,
        win_rate: rep.wins as f64 / rep.runs.max(1) as f64,
        avg_player_turns: rep.avg_player_turns,
        avg_player_damage: rep.avg_player_damage,
        avg_mob_damage: rep.avg_mob_damage,
        crit_rate: rep.crit_rate,
        miss_rate: rep.miss_rate,
        mob_miss_rate: rep.mob_miss_rate,
        avg_hp_left_percent: rep.avg_hp_left_percent,
        casts_per_battle: rep.casts_per_battle,
        elapsed_ms: started.elapsed().as_millis() as u64,
    }))
}
