//! Tính trước một trận hai người chơi (Khiêu chiến): `POST /sim/pvp`. Mọi số theo công thức của trận
//! (`game_core::battle::pvp`), trang quản trị chỉ hiện (docs/rules/admin.md#trước-khi-pk).

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::ToSchema;

use game_core::admin::AdminError;
use game_core::battle::pvp::{self, PVP_DEFENSE_K, PVP_LEVEL_GAP};
use game_core::battle::Fighter;
use game_core::data::{Catalog, CharacterRules, CritMode, ElementDef, MissMode};
use game_core::model::Player;
use game_core::sim;

use super::api::{ApiErrorBody, ApiResponse};
use super::error::{ApiError, ApiResult, Body};
use super::events::{spec_player, PlayerSpec};
use super::Admin;

/// Một bên: đúng một trong `characterId` (nhân vật thật, gồm đồ đang mặc) hay `player` (nhân vật giả).
#[derive(Debug, Deserialize, ToSchema)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub(crate) struct PvpSideReq {
    character_id: Option<i64>,
    player: Option<PlayerSpec>,
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct PvpReq {
    a: PvpSideReq,
    b: PvpSideReq,
    /// Bản nháp khoá `character` (trang Chỉ số nhân vật) dùng thay bản đang chạy; không lưu.
    #[schema(value_type = Option<Object>)]
    character: Option<CharacterRules>,
    /// Bản nháp khoá `elements` (hệ số theo hệ, cùng trang) dùng thay bản đang chạy; không lưu. Chỉ lấy số của hệ đã có
    /// (theo `id`), tên hệ giữ như đang chạy.
    #[schema(value_type = Option<Vec<Object>>)]
    elements: Option<Vec<ElementDef>>,
}

/// Luật trận dùng để tính.
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PvpRulesOut {
    /// Thanh nội lực đầy (vào trận là 0).
    pub mp_max: u32,
    /// Thanh nộ đầy (vào trận là 0); đầy thì đòn kiếm hay kỹ năng kế tiếp gấp đôi rồi về 0.
    pub rage_full: u32,
    pub crit_multiplier: f64,
    /// Trần % chí mạng (`[battle] crit_cap`).
    pub crit_cap: u32,
    /// Công thức chí mạng (`[battle] crit_mode`): `flat` = Chí mạng bên đánh; `ratio` = Chí mạng bên đánh × `crit_k` /
    /// (`crit_k` + Chí mạng bên bị đánh). Rồi chặn ở `crit_cap`.
    /// `flat` hay `ratio`.
    pub crit_mode: String,
    pub crit_k: f64,
    /// Công thức hụt (`[battle] miss_mode`): `logistic` = 1 / (1 + e^(−(Né tránh bên bị đánh − Chính xác bên đánh) /
    /// `miss_scale`)); `ratio` = `miss_max`% × Né tránh / (Né tránh + `miss_k` × Chính xác). Rồi chặn trong
    /// `miss_min`..`miss_max`%.
    /// `logistic` hay `ratio`.
    pub miss_mode: String,
    pub miss_scale: f64,
    pub miss_k: f64,
    pub miss_min: u32,
    pub miss_max: u32,
    /// Đòn 3 kiếm = Tấn công × (1 + `level_gap` × chênh cấp) × `defense_k` / (`defense_k` + P.Thủ bên bị đánh).
    pub defense_k: f64,
    pub level_gap: f64,
    pub revive_hp_percent: u32,
}

/// Bên này đánh bên kia (`game_core::battle::pvp::Preview`).
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PvpVsOut {
    /// 0..1.
    pub miss: f64,
    /// Bên kia cản hết đòn (0..1).
    pub blocked: f64,
    /// 0..1.
    pub crit: f64,
    pub hit3: u32,
    pub crit3: u32,
    pub expected3: f64,
    /// Số lần ăn 3 kiếm để hạ bên kia từ máu đầy; không có khi không gây được sát thương.
    pub strikes: Option<u32>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PvpSideOut {
    /// Tên nhân vật thật; nhân vật giả để trống.
    pub name: String,
    pub character_id: Option<i64>,
    pub level: u16,
    pub element: u8,
    pub element_name: String,
    /// Đã gồm đồ, theo thứ tự Cường Lực, Thân Pháp, Nội Lực, Thể Lực.
    pub potentials: [u32; 4],
    pub max_hp: u32,
    pub attack: u32,
    pub defense: u32,
    pub accuracy: i32,
    pub evasion: i32,
    /// %.
    pub crit: u32,
    /// Mỗi viên: tim hồi HP, âm dương thêm nội lực, đào thêm nộ.
    pub heart: f64,
    pub yin: f64,
    pub peach: f64,
    /// Một hàng 3 viên (trận làm tròn theo cả nước đi).
    pub heart_row: u32,
    pub yin_row: u32,
    pub peach_row: u32,
    /// Số hàng 3 viên để thanh từ 0 tới đầy; không có khi một hàng không thêm gì.
    pub mp_rows: Option<u32>,
    pub rage_rows: Option<u32>,
    /// % từ thú cưng, cánh.
    pub absorb: u32,
    pub pierce: u32,
    pub block: u32,
    pub revive: u32,
    pub vs: PvpVsOut,
}

#[derive(Serialize, ToSchema)]
pub struct PvpOut {
    pub rules: PvpRulesOut,
    pub a: PvpSideOut,
    pub b: PvpSideOut,
}

async fn side(a: &Admin, cat: &Catalog, s: &PvpSideReq) -> Result<(Option<i64>, Player), ApiError> {
    match (s.character_id, &s.player) {
        (Some(_), Some(_)) => Err(ApiError::invalid(AdminError::CharacterOrPlayer)),
        (Some(id), None) => Ok((
            Some(id),
            a.shared
                .store
                .player(id)
                .await?
                .ok_or_else(|| ApiError::not_found(AdminError::NoCharacter { id }))?
                .1,
        )),
        (None, Some(spec)) => Ok((None, spec_player(cat, spec)?)),
        (None, None) => Err(ApiError::invalid(AdminError::NeedCharacterOrPlayer)),
    }
}

fn side_out(cat: &Catalog, id: Option<i64>, p: &Player, me: &Fighter, foe: &Fighter) -> PvpSideOut {
    let st = game_core::stats::of(cat, p);
    let (mp_max, rage_full) = (cat.character.mp_max, cat.battle.rage_full);
    let row = |v: f64| (3.0 * v).round().max(0.0) as u32;
    let v = pvp::preview(me, foe, &cat.battle);
    let c = &p.character;
    PvpSideOut {
        name: if id.is_some() {
            c.name.clone()
        } else {
            String::new()
        },
        character_id: id,
        level: c.level,
        element: c.element,
        element_name: cat.element_name(c.element).unwrap_or_default().to_string(),
        potentials: st.potentials,
        max_hp: me.max_hp,
        attack: me.attack,
        defense: me.defense,
        accuracy: me.accuracy,
        evasion: me.evasion,
        crit: me.crit,
        heart: me.heart,
        yin: me.yin,
        peach: me.peach,
        heart_row: row(me.heart),
        yin_row: row(me.yin),
        peach_row: row(me.peach),
        mp_rows: pvp::rows_to_fill(me.yin, mp_max),
        rage_rows: pvp::rows_to_fill(me.peach, rage_full),
        absorb: me.absorb,
        pierce: me.pierce,
        block: me.block,
        revive: me.revive,
        vs: PvpVsOut {
            miss: v.miss,
            blocked: v.blocked,
            crit: v.crit,
            hit3: v.hit3,
            crit3: v.crit3,
            expected3: v.expected3,
            strikes: v.strikes,
        },
    }
}

/// Tính trước trận Khiêu chiến giữa hai nhân vật (thật hay giả): tỉ lệ hụt, chí mạng, đòn 3 kiếm, số đòn để hạ, số hàng
/// âm dương, đào để đầy thanh nội lực, nộ.
#[utoipa::path(post, path = "/sim/pvp", tag = "Dữ liệu", request_body = PvpReq,
    responses(
        (status = 200, body = ApiResponse<PvpOut>),
        (status = 400, description = "Thiếu hay thừa nhân vật, nhân vật giả sai", body = ApiErrorBody),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn preview(State(a): State<Admin>, Body(req): Body<PvpReq>) -> ApiResult<PvpOut> {
    let shared = a.shared.cat();
    let draft;
    let cat: &Catalog = match (req.character, req.elements) {
        (None, None) => &shared,
        (rules, elements) => {
            let mut c = (*shared).clone();
            if let Some(rules) = rules {
                c.character = rules;
            }
            for e in elements.into_iter().flatten() {
                if let Some(cur) = c.elements.iter_mut().find(|x| x.id == e.id) {
                    *cur = ElementDef {
                        name: cur.name.clone(),
                        ..e
                    };
                }
            }
            draft = c;
            &draft
        }
    };
    let (ia, pa) = side(&a, cat, &req.a).await?;
    let (ib, pb) = side(&a, cat, &req.b).await?;
    let (fa, fb) = (sim::fighter(cat, &pa), sim::fighter(cat, &pb));
    let r = &cat.battle;
    Ok(Json(PvpOut {
        rules: PvpRulesOut {
            mp_max: cat.character.mp_max,
            rage_full: r.rage_full,
            crit_multiplier: r.crit_multiplier,
            crit_cap: r.crit_cap,
            crit_mode: match r.crit_mode {
                CritMode::Flat => "flat",
                CritMode::Ratio => "ratio",
            }
            .into(),
            crit_k: r.crit_k,
            miss_mode: match r.miss_mode {
                MissMode::Logistic => "logistic",
                MissMode::Ratio => "ratio",
            }
            .into(),
            miss_scale: r.miss_scale,
            miss_k: r.miss_k,
            miss_min: r.miss_min,
            miss_max: r.miss_max,
            defense_k: PVP_DEFENSE_K,
            level_gap: PVP_LEVEL_GAP,
            revive_hp_percent: r.revive_hp_percent,
        },
        a: side_out(cat, ia, &pa, &fa, &fb),
        b: side_out(cat, ib, &pb, &fb, &fa),
    }))
}
