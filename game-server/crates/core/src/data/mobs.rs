//! Quái, chỗ đứng của quái, luật trận và AI quái theo cấp. Luật: docs/rules/battle.md

use serde::{Deserialize, Serialize};

use super::*;
use crate::match3::AiWeights;

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct MobDef {
    pub id: u32,
    pub name: String,
    pub level: u16,
    /// 1 Hỏa, 2 Lôi, 4 Thủy; 0 không hệ; chỉ để hiện.
    #[serde(default)]
    pub element: u8,
    /// Tấm hình của quái (mã tấm trong `mobs/` của game gốc: hình trận N, hình đi trên bản đồ N + 8) như `i32` sau cấp
    /// trong khối quái của `s2c/22` gốc; 0 là chưa biết (client vẽ quả cầu theo hệ).
    #[serde(default)]
    pub sprite: u32,
    pub hp: u32,
    pub attack: u32,
    #[serde(default)]
    pub defense: u32,
    /// Có thể âm.
    #[serde(default = "mob_accuracy")]
    pub accuracy: i32,
    #[serde(default = "mob_evasion")]
    pub evasion: i32,
    /// %.
    #[serde(default)]
    pub crit: u32,
    /// Mỗi viên: tim cho HP, âm dương cho nội lực, đào cho nộ.
    #[serde(default = "mob_heart")]
    pub heart: f64,
    #[serde(default = "mob_yin")]
    pub yin: f64,
    #[serde(default = "mob_peach")]
    pub peach: f64,
    /// Chọn nước theo `ai_boss`, thua không mất EXP.
    #[serde(default)]
    pub boss: bool,
    /// Không khai thì `round(mob_exp_mul × cấp^mob_exp_pow)` của `[battle]`.
    #[serde(default)]
    pub exp: Option<u64>,
    #[serde(default)]
    pub xu: u64,
    /// Không khai thì theo `[[ai_tier]]` hay `ai_boss`.
    #[serde(default)]
    pub ai: Option<AiWeights>,
    /// Không khai thì mọi kỹ năng cùng hệ (hệ 0: kỹ năng không hệ); `[]` là không dùng kỹ năng.
    #[serde(default)]
    pub skills: Option<Vec<u32>>,
    #[serde(default)]
    pub drops: Vec<Drop>,
    /// Rớt đúng một món của `drops`, bốc theo trọng số `chance` (boss lang thang: "rớt ngẫu nhiên 1 món"); không bốc
    /// thêm theo bậc cấp của `[[drop_band]]`.
    #[serde(default)]
    pub drop_one: bool,
    /// Chỉ với `drop_one`: trọng số của "không rơi gì", cùng đơn vị với `chance` của `drops` (0 là luôn rơi một món).
    /// docs/rules/drops.md#không-rơi-gì
    #[serde(default)]
    pub drop_none: f64,
}

/// `chance` là xác suất 0..1 (quái `drop_one`: trọng số).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Drop {
    pub item: u32,
    pub qty: u16,
    pub chance: f64,
    /// Phần 0..1 số lần dòng này ra mà món không khóa giao dịch; 0 là luôn khóa. Không dùng cho tiền
    /// (docs/rules/drops.md#không-khóa).
    #[serde(default, skip_serializing_if = "crate::ground::is_zero")]
    pub unlocked: f64,
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct SpawnDef {
    pub id: u32,
    pub mob: u32,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    #[serde(default = "default_respawn")]
    pub respawn_secs: u32,
}

fn default_respawn() -> u32 {
    10
}

fn mob_accuracy() -> i32 {
    250
}

fn mob_evasion() -> i32 {
    -250
}

pub(crate) fn mob_heart() -> f64 {
    5.0
}

pub(crate) fn mob_yin() -> f64 {
    2.5
}

pub(crate) fn mob_peach() -> f64 {
    4.5
}

/// Ô đã bỏ của một mục cấu hình: đọc được mọi giá trị rồi bỏ đi, không ghi ra (`skip_serializing` ở trường dùng nó).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Dropped;

impl<'de> Deserialize<'de> for Dropped {
    fn deserialize<D: serde::Deserializer<'de>>(d: D) -> Result<Self, D::Error> {
        serde::de::IgnoredAny::deserialize(d).map(|_| Dropped)
    }
}

/// Công thức tỉ lệ hụt của `[battle]` (`miss_mode`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default, Deserialize, Serialize)]
#[serde(rename_all = "lowercase")]
pub enum MissMode {
    /// 1 / (1 + e^(−(Né tránh − Chính xác) / `miss_scale`)): game gốc [Đo].
    #[default]
    Logistic,
    /// `miss_max` × Né tránh / (Né tránh + `miss_k` × Chính xác), số âm tính 0.
    Ratio,
}

/// Công thức tỉ lệ chí mạng của `[battle]` (`crit_mode`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default, Deserialize, Serialize)]
#[serde(rename_all = "lowercase")]
pub enum CritMode {
    /// Chí mạng của bên đánh, không nhìn bên bị đánh: game gốc [Đo].
    #[default]
    Flat,
    /// Chí mạng bên đánh × `crit_k` / (`crit_k` + Chí mạng bên bị đánh): hai bên cùng cao thì giảm bớt, không về 0.
    Ratio,
}

/// `[battle]`. Sửa lúc chạy bằng khoá `battle` của trang quản trị (`tuning::BATTLE`): server đọc mỗi lượt nên trận
/// đang đánh theo bản mới từ lượt sau, trừ `turn_secs` (client nhận lúc bắt đầu trận nên mỗi trận giữ số lúc vào
/// trận: `Fight::turn`, `Live::turn_secs` của Khiêu chiến); `rage_full`,
/// `mob_skill_level` chỉ sửa trong world.toml (client Unity giữ cùng số, `RemoteBattleSpec`).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct BattleRules {
    pub turn_secs: u8,
    pub rage_full: u32,
    pub level_gap: f64,
    pub defense_k: f64,
    pub miss_scale: f64,
    /// Công thức hụt (`battle::miss_chance`, docs/rules/battle.md#công-thức-hụt): `logistic` như game gốc (theo hiệu Né
    /// tránh − Chính xác và `miss_scale`), `ratio` theo tỉ lệ Né tránh / (Né tránh + `miss_k` × Chính xác) nhân
    /// `miss_max`. Project đặt 11/12 theo chủ game.
    pub miss_mode: MissMode,
    /// `ratio`: Chính xác nặng gấp bấy nhiêu Né tránh (3 = hai số bằng nhau hụt ¼ `miss_max`).
    pub miss_k: f64,
    /// % hụt tối thiểu và tối đa của mọi đòn (cả hai công thức); 0 và 100 = không chặn, như game gốc.
    pub miss_min: u32,
    pub miss_max: u32,
    /// % tỉ lệ hụt của đòn kiếm (`battle::miss_chance`) áp cho đòn kỹ năng có K: 0 = kỹ năng luôn trúng (game gốc [Đo]),
    /// 100 = né như đòn kiếm, 50 = nửa. Project đặt 11/12 theo chủ game, docs/rules/battle.md#né-kỹ-năng.
    pub skill_miss_rate: u32,
    pub crit_multiplier: f64,
    /// Trần % chí mạng của mọi đòn (kiếm và kỹ năng): Chí mạng của bên đánh lớn hơn thì tính bằng số này. 100 = không trần.
    pub crit_cap: u32,
    /// Công thức chí mạng (`battle::crit_chance`, docs/rules/battle.md#công-thức-chí-mạng): `flat` như game gốc (Chí mạng
    /// bên đánh), `ratio` nhân thêm `crit_k` / (`crit_k` + Chí mạng bên bị đánh). Project đặt 11/12 theo chủ game.
    pub crit_mode: CritMode,
    /// `ratio`: Chí mạng bên bị đánh bằng số này thì Chí mạng bên đánh còn một nửa.
    pub crit_k: f64,
    /// % Chí mạng của bên đánh áp cho đòn kỹ năng có K: 0 = kỹ năng không chí mạng (game gốc [Đo]), 100 = cùng tỉ lệ đòn
    /// kiếm, 200 = gấp đôi (vẫn không quá `crit_cap`). Project đặt 11/12 theo chủ game, docs/rules/battle.md#chí-mạng-kỹ-năng.
    pub skill_crit_rate: u32,
    /// Sát thương kỹ năng chí mạng nhân số này.
    pub skill_crit_multiplier: f64,
    /// Kỹ năng chí mạng nhân cả K (`true`) hay chỉ phần kiếm `W × (3 + số kiếm)`.
    pub skill_crit_on_k: bool,
    pub exp_per_drop: u64,
    pub exp_per_star: u64,
    /// Ô đã bỏ (thỏi vàng nay cộng điểm thanh vàng: `[gold_bar] points_per_gold`): còn đọc để bản sửa `battle` lưu
    /// trước đó vẫn áp dụng được, không ghi ra.
    #[serde(skip_serializing)]
    pub xu_per_gold: Dropped,
    pub mob_exp_mul: f64,
    pub mob_exp_pow: f64,
    /// Theo `d = cấp mình − cấp quái`: `d > 0` giảm mỗi cấp; `d < 0` thêm, tối đa `exp_bonus_levels` cấp.
    pub exp_gap_penalty: f64,
    pub exp_gap_bonus: f64,
    pub exp_bonus_levels: u16,
    pub reward_max_gap: u16,
    /// %; thua còn mất `round(lose_exp_mul × cấp^lose_exp_pow)` EXP (không xuống cấp).
    pub lose_hp_percent: u32,
    pub lose_exp_mul: f64,
    pub lose_exp_pow: f64,
    pub mob_skill_chance: f64,
    pub mob_skill_level: u8,
    /// Mỗi lần dùng kỹ năng (vũ khí), mỗi lượt quái (món khác): docs/rules/items.md#độ-bền
    pub wear_skill_chance: f64,
    pub wear_hit_chance: f64,
    /// Trận tính giờ: giây giữa hai đòn của quái, bốc đều từ số đầu tới số sau (game gốc: Sơn Tặc 25–31 s, Bạch Hổ
    /// 30–31 s; docs/rules/battle.md#trận-tính-giờ).
    pub timed_blow_secs: (u8, u8),
    /// % HP tối đa khi hồi sinh (dòng hồi sinh của cánh): docs/rules/battle.md#hồi-sinh
    pub revive_hp_percent: u32,
}

impl Default for BattleRules {
    fn default() -> Self {
        BattleRules {
            turn_secs: 30,
            rage_full: 100,
            level_gap: 0.0175,
            defense_k: 200.0,
            miss_scale: 130.0,
            miss_mode: MissMode::Logistic,
            miss_k: 3.0,
            miss_min: 0,
            miss_max: 100,
            skill_miss_rate: 0,
            crit_multiplier: 1.5,
            crit_cap: 100,
            crit_mode: CritMode::Flat,
            crit_k: 100.0,
            skill_crit_rate: 0,
            skill_crit_multiplier: 1.5,
            skill_crit_on_k: true,
            exp_per_drop: 2,
            exp_per_star: 4,
            xu_per_gold: Dropped,
            mob_exp_mul: 1.113,
            mob_exp_pow: 1.522,
            exp_gap_penalty: 0.01,
            exp_gap_bonus: 0.025,
            exp_bonus_levels: 8,
            reward_max_gap: 20,
            lose_hp_percent: 100,
            lose_exp_mul: 0.615,
            lose_exp_pow: 1.36,
            mob_skill_chance: 0.5,
            mob_skill_level: 1,
            wear_skill_chance: 0.1,
            wear_hit_chance: 0.04,
            timed_blow_secs: (25, 31),
            revive_hp_percent: 30,
        }
    }
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct AiTier {
    pub max_level: u16,
    pub ai: AiWeights,
}

pub(crate) fn ai(piece: [f64; 7], cascade: f64, extra_turn: f64, first_found: f64) -> AiWeights {
    AiWeights {
        piece,
        cascade,
        extra_turn,
        first_found,
    }
}

/// Mục cấu hình `mob_ai` (trang quản trị › Độ khôn quái): các bậc cấp `[[ai_tier]]` và boss `[ai_boss]` của world.toml.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct MobAiRules {
    pub tiers: Vec<AiTier>,
    pub boss: AiWeights,
}

/// Bậc 1–9 (chủ game chọn 09/12, khác game gốc): tính cách bậc ≤ 29 nhân nhỏ lại cho độ khôn 20%
/// ([`crate::match3::with_smartness`]), cho người mới. Bốn bậc sau fit trên quái game gốc.
pub(crate) fn default_ai_tiers() -> Vec<AiTier> {
    let t = |max_level, a| AiTier { max_level, ai: a };
    vec![
        t(
            9,
            ai(
                [0.262, 0.209, 0.161, 0.114, 0.027, 0.016, 0.012],
                -0.023,
                0.714,
                0.508,
            ),
        ),
        t(
            29,
            ai(
                [0.539, 0.429, 0.331, 0.234, 0.055, 0.033, 0.024],
                -0.048,
                1.47,
                1.045,
            ),
        ),
        t(
            46,
            ai(
                [0.582, 0.446, 0.282, 0.217, -0.055, -0.024, -0.053],
                -0.073,
                1.856,
                0.754,
            ),
        ),
        t(
            83,
            ai(
                [0.827, 0.641, 0.496, 0.362, 0.005, 0.002, 0.008],
                -0.085,
                2.385,
                0.965,
            ),
        ),
        t(
            u16::MAX,
            ai(
                [1.3, 0.988, 0.666, 0.497, 0.084, 0.103, 0.065],
                -0.104,
                3.695,
                1.211,
            ),
        ),
    ]
}

pub(crate) fn default_ai_boss() -> AiWeights {
    ai(
        [1.558, 1.119, 0.766, 0.564, 0.028, 0.052, 0.045],
        -0.118,
        4.199,
        1.459,
    )
}

pub(crate) fn check_mobs(cat: &Catalog, out: &mut Vec<String>) {
    let max_level = cat.max_level();
    for m in &cat.mobs {
        let at = format!("quái {}", m.id);
        long(out, &at, "tên", &m.name, NAME_MAX);
        if m.level == 0 || m.level > max_level {
            out.push(format!("{at}: cấp {} ngoài 1..={max_level}", m.level));
        }
        if m.hp == 0 {
            out.push(format!("{at}: hp phải lớn hơn 0"));
        }
        if !element_ok(cat, m.element) {
            out.push(format!("{at}: hệ {} không có", m.element));
        }
        if m.drops.len() > REWARD_ITEMS_MAX {
            out.push(format!("{at}: quá {REWARD_ITEMS_MAX} loại đồ rơi"));
        }
        for &k in m.skills.iter().flatten() {
            if cat.skill(k).is_none() {
                out.push(format!("{at}: kỹ năng {k} không có"));
            }
        }
        if !(0.0..=1.0).contains(&m.drop_none) {
            out.push(format!("{at}: drop_none {} ngoài 0..1", m.drop_none));
        } else if m.drop_none > 0.0 && !m.drop_one {
            out.push(format!("{at}: drop_none chỉ dùng với drop_one = true"));
        }
        for d in &m.drops {
            let money = crate::wallet::Currency::of_item(d.item).is_some();
            // Tiền (Xu 40, Kim 42) không có trong bảng vật phẩm: nhặt lên là cộng vào ví, như bậc rớt.
            if cat.item(d.item).is_none() && !money {
                out.push(format!("{at}: đồ rơi vật phẩm {} không có", d.item));
            }
            crate::ground::check_unlocked(
                out,
                &format!("{at}: đồ rơi vật phẩm {}", d.item),
                d.unlocked,
                money,
            );
            if d.qty == 0 {
                out.push(format!("{at}: đồ rơi vật phẩm {} số lượng 0", d.item));
            }
            if !(0.0..=1.0).contains(&d.chance) {
                out.push(format!(
                    "{at}: đồ rơi vật phẩm {} chance {} ngoài 0..1",
                    d.item, d.chance
                ));
            }
        }
    }
    for sp in &cat.spawns {
        let at = format!("spawn {}", sp.id);
        if cat.mob(sp.mob).is_none() {
            out.push(format!("{at}: quái {} không có", sp.mob));
        }
        place(cat, out, &at, sp.map, sp.x, sp.y);
    }
}

/// Trị tuyệt đối lớn nhất của một trọng số chọn nước (bộ mạnh nhất thanh % tạo ra cỡ 640).
const AI_WEIGHT_MAX: f64 = 1000.0;

pub(crate) fn check_battle(cat: &Catalog, out: &mut Vec<String>) {
    if cat.ai_tiers.is_empty()
        || cat
            .ai_tiers
            .windows(2)
            .any(|w| w[0].max_level >= w[1].max_level)
    {
        out.push("ai_tier: phải có ít nhất một bậc, max_level tăng dần".into());
    }
    // Có giới hạn để tổng điểm một nước không tràn ra vô hạn (softmax ra NaN).
    let ok = |v: &f64| v.is_finite() && v.abs() <= AI_WEIGHT_MAX;
    let finite = |a: &AiWeights| {
        a.piece.iter().all(ok) && [a.cascade, a.extra_turn, a.first_found].iter().all(ok)
    };
    if !cat.ai_tiers.iter().all(|t| finite(&t.ai))
        || !finite(&cat.ai_boss)
        || !cat.mobs.iter().all(|m| m.ai.as_ref().is_none_or(finite))
    {
        out.push(format!(
            "ai: trọng số phải là số hữu hạn, trong ±{AI_WEIGHT_MAX}"
        ));
    }
    let b = &cat.battle;
    if b.timed_blow_secs.0 == 0 || b.timed_blow_secs.0 > b.timed_blow_secs.1 {
        out.push("battle: timed_blow_secs cần [nhỏ, lớn] với 0 < nhỏ ≤ lớn".into());
    }
    if b.turn_secs == 0 {
        out.push("battle: turn_secs phải lớn hơn 0".into());
    }
    if b.rage_full == 0 {
        out.push("battle: rage_full phải lớn hơn 0".into());
    }
    if b.revive_hp_percent == 0 || b.revive_hp_percent > 100 {
        out.push("battle: revive_hp_percent phải trong 1..=100".into());
    }
    if b.lose_hp_percent == 0 || b.lose_hp_percent > 100 {
        out.push("battle: lose_hp_percent phải trong 1..=100".into());
    }
    if b.mob_skill_chance > 1.0 {
        out.push("battle: mob_skill_chance phải trong 0..=1".into());
    }
    if b.wear_skill_chance > 1.0 || b.wear_hit_chance > 1.0 {
        out.push("battle: wear_skill_chance, wear_hit_chance phải trong 0..=1".into());
    }
    if b.mob_skill_level == 0 {
        out.push("battle: mob_skill_level phải lớn hơn 0".into());
    }
    // Số mũ lớn làm EXP quái, EXP mất khi thua tràn (cấp tối đa tới 1.000): 1.000 × 1.000^3 = 10^12.
    if b.mob_exp_pow > POW_MAX || b.lose_exp_pow > POW_MAX {
        out.push(format!("battle: mob_exp_pow, lose_exp_pow cần 0–{POW_MAX}"));
    }
    if b.mob_exp_mul > MUL_MAX || b.lose_exp_mul > MUL_MAX {
        out.push(format!("battle: mob_exp_mul, lose_exp_mul cần 0–{MUL_MAX}"));
    }
    if b.crit_multiplier < 1.0 {
        out.push("battle: crit_multiplier phải ≥ 1 (đòn chí mạng không nhỏ hơn đòn thường)".into());
    }
    if b.skill_crit_multiplier < 1.0 {
        out.push(
            "battle: skill_crit_multiplier phải ≥ 1 (kỹ năng chí mạng không nhỏ hơn thường)".into(),
        );
    }
    if b.crit_multiplier > CRIT_MUL_MAX || b.skill_crit_multiplier > CRIT_MUL_MAX {
        out.push(format!(
            "battle: crit_multiplier, skill_crit_multiplier cần 1–{CRIT_MUL_MAX}"
        ));
    }
    if b.crit_cap > 100 {
        out.push("battle: crit_cap cần 0–100 (%)".into());
    }
    if b.miss_min > b.miss_max || b.miss_max > 100 {
        out.push("battle: miss_min, miss_max cần 0 ≤ miss_min ≤ miss_max ≤ 100 (%)".into());
    }
    if b.skill_miss_rate > 100 {
        out.push("battle: skill_miss_rate cần 0–100 (% tỉ lệ hụt của đòn kiếm)".into());
    }
    if b.skill_crit_rate > SKILL_CRIT_RATE_MAX {
        out.push(format!(
            "battle: skill_crit_rate cần 0–{SKILL_CRIT_RATE_MAX} (%)"
        ));
    }
    if b.level_gap > 1.0 || b.exp_gap_penalty > 1.0 || b.exp_gap_bonus > 1.0 {
        out.push(
            "battle: level_gap, exp_gap_penalty, exp_gap_bonus cần 0–1 (mỗi cấp tối đa 100%)"
                .into(),
        );
    }
    if b.exp_bonus_levels > LEVEL_GAP_MAX || b.reward_max_gap > LEVEL_GAP_MAX {
        out.push(format!(
            "battle: exp_bonus_levels, reward_max_gap tối đa {LEVEL_GAP_MAX}"
        ));
    }
}

/// Số mũ, hệ số tối đa của công thức EXP quái và EXP mất khi thua (`check_battle`).
const POW_MAX: f64 = 3.0;
const MUL_MAX: f64 = 1000.0;
/// Hệ số chí mạng tối đa (ô của trang quản trị cũng tới 100).
const CRIT_MUL_MAX: f64 = 100.0;
/// `skill_crit_rate` tối đa: kỹ năng chí mạng tới 5 lần tỉ lệ đòn kiếm (vẫn dưới `crit_cap`).
const SKILL_CRIT_RATE_MAX: u32 = 500;
/// Chênh cấp tối đa của `exp_bonus_levels`, `reward_max_gap` (cấp tối đa của bảng EXP là 1.000).
const LEVEL_GAP_MAX: u16 = 1000;
