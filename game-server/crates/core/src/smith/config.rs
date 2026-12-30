//! Bảng `[smith]` của `data/world.toml` và chỗ sai của bùa, Chuyển hoá trong vật phẩm. Luật: docs/rules/smith.md#dữ-liệu
//!
//! Mọi số của Nâng cấp, Luyện đá, Tách đá có mặc định trong code (`Default`, đúng số đo của game gốc), chép ra `[smith]`
//! của `world.toml` bằng `tools/smith-to-toml.py`. Từ 12/12 `[smith]` là số của chủ game (admin production), khác mặc định
//! ở Ghép nhẫn 70% và lần nâng +3…+5 `typed` (test `the_world_smith_table_equals_the_code_defaults`); `serde(default)`
//! giữ nên file chỉ có `npc` vẫn chạy y nguyên. Quản trị viên sửa cả bảng lúc chạy (khoá `smith`,
//! docs/rules/admin.md#cấu-hình).

use serde::{Deserialize, Deserializer, Serialize};

use super::{GEAR_PLUS_MAX, PLUS_MAX};
use crate::data::Catalog;

/// Một lần nâng +N→+N+1.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Step {
    /// R: giá trị đá (tính bằng Đá cấp 1) cho 100% trước khi chặn trần, của nhẫn, dây chuyền (`need_for` theo loại món).
    pub need: u64,
    /// R của nón, áo, giày và vũ khí nhân theo `typed_armor`, `typed_weapon` ([Đo MN1] ở +6→+7; cấp trên [Đoán] cùng
    /// tỉ lệ). `false`: mọi loại cùng R (dưới +6, chưa đo theo loại).
    #[serde(default)]
    pub typed: bool,
    /// R riêng của nón, áo, giày (0: theo `need` / `typed`). Đo được ở +3→+4, +4→+5 (log app, xem `DEFAULT_STEPS`).
    #[serde(default)]
    pub need_armor: u64,
    /// R riêng của vũ khí (0: theo `need` / `typed`). Đo được ở +3→+4 … +5→+6.
    #[serde(default)]
    pub need_weapon: u64,
    /// R riêng của cánh (0: như nón, áo, giày). Project đặt, game gốc không có cánh.
    #[serde(default, skip_serializing_if = "is_zero")]
    pub need_wing: u64,
    /// R riêng của cải trang (0: như cánh).
    #[serde(default, skip_serializing_if = "is_zero")]
    pub need_costume: u64,
    /// Trần %.
    pub cap: u32,
    /// Phí Xu theo loại món (open beta từ 21/11: món cấp 21, 51, 101 cùng phí): nhẫn, dây chuyền.
    pub fee_ring: u64,
    /// Áo, nón, giày.
    pub fee_armor: u64,
    /// Vũ khí.
    pub fee_weapon: u64,
    /// Cánh (0: như `fee_armor`).
    #[serde(default, skip_serializing_if = "is_zero")]
    pub fee_wing: u64,
    /// Cải trang (0: như cánh).
    #[serde(default, skip_serializing_if = "is_zero")]
    pub fee_costume: u64,
    /// Kim tốn thêm của [Cẩn thận].
    pub kim: u64,
}

const fn step(
    need: u64,
    cap: u32,
    fee_ring: u64,
    fee_armor: u64,
    fee_weapon: u64,
    kim: u64,
) -> Step {
    Step {
        need,
        typed: false,
        need_armor: 0,
        need_weapon: 0,
        need_wing: 0,
        need_costume: 0,
        cap,
        fee_ring,
        fee_armor,
        fee_weapon,
        fee_wing: 0,
        fee_costume: 0,
        kim,
    }
}

fn is_zero(v: &u64) -> bool {
    *v == 0
}

const fn typed(s: Step) -> Step {
    Step { typed: true, ..s }
}

/// R riêng của nón, áo, giày và vũ khí.
const fn kinds(s: Step, need_armor: u64, need_weapon: u64) -> Step {
    Step {
        need_armor,
        need_weapon,
        ..s
    }
}

/// Số đo và phần đoán: docs/rules/smith.md#nâng-cấp. Phí +0→+1 … +5→+6 đo trên open beta (log app 21–27/11), +6→+7
/// đo 30/11 (MN1); từ +7→+8 lấy phí +6→+7 nhân theo bước của bảng phí bản alpha (22.400 / 9.440, …) [Đoán].
///
/// R từ +3→+4 tới +5→+6 theo loại món: tỉ lệ game gốc hiện khi app đặt 18 viên cùng cấp (log app 02–27/11, món bậc 51;
/// docs/rules/smith.md#nâng-cấp). Mỗi số đo cho một khoảng (100·V/(tỉ lệ+1), 100·V/tỉ lệ], số chọn nằm trong mọi khoảng:
/// nhẫn, dây chuyền +3 (248, 257] → 256, +4 (313, 327] → 320; nón, áo +3 (130, 133] → 132, +4 (175, 180] → 180;
/// vũ khí +3 (626, 640] → 640, +4 (847, 872] → 864, +5 (1.309, 1.371] → 1.344. Nón, áo, giày +5 và mọi loại +2 khác
/// nhẫn chưa đo: theo R của nhẫn [Đoán].
pub const DEFAULT_STEPS: [Step; PLUS_MAX as usize] = [
    step(6, 80, 10, 8, 30, 5),
    step(9, 75, 23, 18, 70, 5),
    step(50, 70, 83, 50, 205, 5),
    kinds(step(256, 65, 395, 210, 975, 5), 132, 640),
    kinds(step(320, 60, 500, 290, 1_350, 5), 180, 864),
    kinds(step(512, 55, 800, 405, 2_100, 10), 0, 1_344),
    typed(step(1_024, 50, 1_625, 1_300, 4_300, 15)),
    typed(step(5_120, 45, 3_856, 3_085, 10_204, 20)),
    typed(step(10_240, 40, 8_608, 6_885, 22_776, 25)),
    typed(step(20_480, 35, 17_215, 13_770, 45_553, 30)),
    typed(step(40_960, 30, 30_988, 24_785, 81_996, 35)),
    typed(step(81_920, 25, 51_646, 41_308, 136_660, 40)),
    typed(step(163_840, 20, 82_633, 66_092, 218_656, 45)),
    typed(step(327_680, 15, 123_950, 99_138, 327_984, 50)),
    typed(step(655_360, 10, 172_152, 137_692, 455_533, 55)),
    typed(step(1_310_720, 10, 258_228, 206_539, 683_300, 60)),
    // +16→+17 … +19→+20: project đặt 17/12 (game gốc dừng ở +16), chỉ trang bị cấp 151 tới được (`plus_cap`,
    // `weapon_plus_cap`). R nhân đôi như các dòng trên, phí × 1,5, Kim +5; docs/rules/smith.md#vũ-khí-17-20
    typed(step(2_621_440, 8, 387_300, 309_800, 1_025_000, 65)),
    typed(step(5_242_880, 6, 581_000, 464_700, 1_537_000, 70)),
    typed(step(10_485_760, 5, 871_500, 697_000, 2_306_000, 75)),
    typed(step(20_971_520, 4, 1_307_300, 1_045_600, 3_459_000, 80)),
];

/// Bảng lưu trước 17/12 chỉ có 16 lần nâng (tới +16): nối thêm các dòng mặc định phía trên, trần không cao hơn dòng cuối đã
/// lưu, để bản admin đã sửa vẫn đọc được. Số dòng khác thì giữ nguyên cho `rule_problems` báo.
fn steps_to_max<'de, D: Deserializer<'de>>(d: D) -> Result<Vec<Step>, D::Error> {
    let mut steps = Vec::<Step>::deserialize(d)?;
    if steps.len() == GEAR_PLUS_MAX as usize {
        let top = steps.last().map_or(100, |s| s.cap);
        steps.extend(DEFAULT_STEPS[steps.len()..].iter().map(|s| Step {
            cap: s.cap.min(top),
            ..*s
        }));
    }
    Ok(steps)
}

/// Giá trị Tách đá (tính bằng Đá cấp 1) của món +1 … +N theo loại, đọc ở câu "Nhận được: …" của cửa sổ Tách đá trên game
/// gốc (SP1 01/12, món bậc 51; docs/rules/smith.md#tách-đá). Không ngẫu nhiên, không tính lần thất bại. Quá +N thì mỗi
/// cấp cộng ⌈R/2⌉ của lần nâng đó [Suy luận: bước +6→+7 của cả ba loại tăng đúng ⌈R/2⌉ (512, 328, 1.408)].
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SplitRules {
    /// Nhẫn, dây chuyền.
    pub ring: Vec<u64>,
    /// Áo, nón, giày.
    pub armor: Vec<u64>,
    pub weapon: Vec<u64>,
    /// Cánh; trống thì như `armor` (cả phần quá bảng tính theo R của cánh).
    #[serde(skip_serializing_if = "Vec::is_empty")]
    pub wing: Vec<u64>,
    /// Cải trang; trống thì như cánh (cả phần quá bảng tính theo R của cải trang).
    #[serde(skip_serializing_if = "Vec::is_empty")]
    pub costume: Vec<u64>,
}

impl Default for SplitRules {
    fn default() -> Self {
        Self {
            ring: vec![3, 10, 35, 163, 323, 579, 1_091],
            armor: vec![2, 6, 23, 89, 177, 305, 633],
            weapon: vec![9, 30, 96, 409, 841, 1_521, 2_929],
            wing: Vec::new(),
            costume: Vec::new(),
        }
    }
}

/// Cấp + tối đa theo cấp mặc của món: món cấp ≤ `max_level` chỉ nâng tới +`plus`. Dòng cuối áp cho mọi cấp cao hơn.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct PlusCap {
    pub max_level: u16,
    pub plus: u8,
}

const fn cap(max_level: u16, plus: u8) -> PlusCap {
    PlusCap { max_level, plus }
}

/// Trần mặc định của mọi trang bị, vũ khí: như Cẩm nang game gốc tới cấp 150, cấp 151 tới +20 (project đặt).
pub const DEFAULT_PLUS_CAP: [PlusCap; 5] = [
    cap(20, 4),
    cap(50, 8),
    cap(100, 12),
    cap(150, GEAR_PLUS_MAX),
    cap(u16::MAX, PLUS_MAX),
];

/// Đổi hệ trang bị: món có cấp mặc từ `min_level` trở lên cần `stones` Linh Châu (dòng cuối có `min_level` ≤ cấp món).
/// Game gốc "Bậc 1, 21: 1 viên · bậc 51: 3 viên · bậc 101: 10 viên" [Đo CR1 lời cửa sổ].
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ReelementCost {
    pub min_level: u16,
    pub stones: u16,
}

/// Một loại Linh Châu và hệ nó đổi ra (1 Hỏa, 2 Lôi, 4 Thủy).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct LinhChau {
    pub item: u32,
    pub element: u8,
}

/// `npc` 0 thì không có Pháp sư.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SmithRules {
    pub npc: u32,
    /// Đúng `PLUS_MAX` dòng: dòng N là lần nâng +N→+N+1.
    #[serde(deserialize_with = "steps_to_max")]
    pub steps: Vec<Step>,
    /// R của vũ khí ở dòng `typed` = R × tử / mẫu (11/4).
    pub typed_weapon: (u32, u32),
    /// R của nón, áo, giày ở dòng `typed` (16/25).
    pub typed_armor: (u32, u32),
    /// [Cẩn thận] nhân tỉ lệ × tử / mẫu (3/2), tối đa 100%.
    pub careful: (u32, u32),
    /// Số viên đá tối đa mỗi lần nâng.
    pub upgrade_stones: u32,
    /// Số viên đá mỗi lần luyện: từ `fuse_min` tới `fuse_max`.
    pub fuse_min: u32,
    pub fuse_max: u32,
    /// Luyện đá cần tỉ lệ **trên** bấy nhiêu %.
    pub fuse_min_rate: u32,
    pub plus_cap: Vec<PlusCap>,
    /// Trần riêng của vũ khí, cũng theo cấp mặc. Trống thì theo `plus_cap`. Mặc định hai bảng như nhau: cấp 151 tới +20 (chủ
    /// game đặt 17/12 cho vũ khí, 20/12 cho mọi trang bị).
    pub weapon_plus_cap: Vec<PlusCap>,
    pub split: SplitRules,
    /// Đổi hệ trang bị (Trang bị → Đổi hệ trang bị): số Linh Châu theo cấp món, `min_level` tăng dần.
    pub reelement: Vec<ReelementCost>,
    /// Các loại Linh Châu dùng được để Đổi hệ.
    pub linh_chau: Vec<LinhChau>,
    /// Ghép Nhẫn Luyện Ngục: các tầng theo thứ tự (2 nhẫn tầng N ghép ra 1 nhẫn tầng N + 1).
    pub ring_tiers: Vec<u32>,
    /// % thành công của một lần Ghép Nhẫn Luyện Ngục.
    pub ring_rate: u8,
    /// Ghép bùa: mỗi dòng một bậc (`charm.rs`, project đặt).
    pub charm_steps: Vec<super::CharmStep>,
    /// Linh thú (Khai Linh, Tẩy Linh, Phóng sinh): project đặt.
    pub spirit: super::SpiritRules,
    /// Tẩy cánh, cải trang (Chế tạo): phù của từng loại và số phù mỗi lần. Project đặt.
    pub gear_wash: super::GearWashRules,
    /// `[smith.gem]` Bảo thạch (thêm 25/12, `gem.rs`). Bản sửa admin lưu trước đó không có trường này: giữ bảng của
    /// `world.toml` (`tuning::Patch::apply`). Trống (thế giới thử) thì theo mặc định trong code (`SmithRules::gem`).
    #[serde(skip_serializing_if = "Option::is_none")]
    pub gem: Option<super::GemRules>,
}

impl Default for SmithRules {
    fn default() -> Self {
        Self {
            npc: 0,
            steps: DEFAULT_STEPS.to_vec(),
            typed_weapon: (11, 4),
            typed_armor: (16, 25),
            careful: (3, 2),
            upgrade_stones: 18,
            fuse_min: 2,
            fuse_max: 24,
            fuse_min_rate: 40,
            plus_cap: DEFAULT_PLUS_CAP.to_vec(),
            weapon_plus_cap: DEFAULT_PLUS_CAP.to_vec(),
            split: SplitRules::default(),
            reelement: vec![
                ReelementCost {
                    min_level: 0,
                    stones: 1,
                },
                ReelementCost {
                    min_level: 51,
                    stones: 3,
                },
                ReelementCost {
                    min_level: 101,
                    stones: 10,
                },
            ],
            linh_chau: vec![
                LinhChau {
                    item: 18,
                    element: 1,
                },
                LinhChau {
                    item: 19,
                    element: 2,
                },
                LinhChau {
                    item: 20,
                    element: 4,
                },
            ],
            // 748, 749: tầng 5, 6 của bản làm lại (12/12, docs/rules/luyen-nguc.md#tầng-5-6); game gốc có 4 tầng.
            ring_tiers: vec![375, 402, 405, 408, 748, 749],
            ring_rate: 50,
            charm_steps: super::default_charm_steps(),
            spirit: super::SpiritRules::default(),
            gear_wash: super::GearWashRules::default(),
            gem: None,
        }
    }
}

/// Giới hạn ô đá của cửa sổ Luyện đá trên client.
pub const FUSE_SLOTS: u32 = 24;
/// Ô đá của cửa sổ Nâng cấp trên client (`SmithSpec.UpgradeSlots`).
pub const UPGRADE_SLOTS: u32 = 18;
pub(super) const FEE_MAX: u64 = 1_000_000_000;
const NEED_MAX: u64 = 1 << 40;

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let s = &cat.smith;
    if s.npc != 0 && cat.npc(s.npc).is_none() {
        out.push(format!("smith: NPC {} không có", s.npc));
    }
    rule_problems(s, out);
    super::spirit::spirit_rule_problems(&s.spirit, out);
    super::charm::charm_rule_problems(&s.charm_steps, out);
    super::wash::wash_rule_problems(&s.gear_wash, out);
    super::gem::gem_rule_problems(s.gem(), out);
    // Không có Pháp sư (thế giới thử nhỏ) thì không cần các món của Đổi hệ, Ghép Nhẫn.
    if s.npc != 0 {
        for l in &s.linh_chau {
            if cat.item(l.item).is_none_or(|d| d.equip.is_some()) {
                out.push(format!(
                    "smith: linh_chau {} không có hay là trang bị",
                    l.item
                ));
            }
        }
        for &r in &s.ring_tiers {
            let ring = cat
                .item(r)
                .and_then(|d| d.equip.as_ref())
                .is_some_and(|e| e.slot == crate::data::EquipSlot::Ring);
            if !ring {
                out.push(format!("smith: ring_tiers {r} không phải nhẫn"));
            }
        }
        super::spirit::spirit_problems(cat, out);
        super::charm::charm_problems(cat, out);
        super::wash::wash_problems(cat, out);
        super::gem::gem_problems(cat, out);
    }
    for it in &cat.items {
        let at = format!("vật phẩm {}", it.id);
        for (what, v) in [("charm", it.charm), ("transmute", it.transmute)] {
            if v > PLUS_MAX {
                out.push(format!("{at}: {what} phải trong 0..={PLUS_MAX}"));
            }
            if v > 0 && (it.equip.is_some() || it.use_effect.is_some() || it.stone > 0) {
                out.push(format!("{at}: {what} không đi cùng equip, use, stone"));
            }
        }
        if it.charm > 0 && it.transmute > 0 {
            out.push(format!("{at}: không thể vừa là bùa vừa là Chuyển hoá"));
        }
    }
}

pub(super) fn rule_problems(s: &SmithRules, out: &mut Vec<String>) {
    if s.steps.len() != PLUS_MAX as usize {
        out.push(format!(
            "smith: steps cần đúng {PLUS_MAX} dòng (+0→+1 … +{}→+{PLUS_MAX}), đang có {}",
            PLUS_MAX - 1,
            s.steps.len()
        ));
    }
    for (i, st) in s.steps.iter().enumerate() {
        let at = format!("smith: lần nâng +{i}→+{}", i + 1);
        if !(1..=NEED_MAX).contains(&st.need) {
            out.push(format!("{at}: need cần từ 1 tới {NEED_MAX}"));
        }
        if [st.need_armor, st.need_weapon, st.need_wing, st.need_costume]
            .iter()
            .any(|&n| n > NEED_MAX)
        {
            out.push(format!(
                "{at}: need_armor, need_weapon, need_wing, need_costume tối đa {NEED_MAX} (0: theo need, cánh theo áo, cải trang theo cánh)"
            ));
        }
        if !(1..=100).contains(&st.cap) {
            out.push(format!("{at}: trần cap cần 1–100%"));
        }
        if [
            st.fee_ring,
            st.fee_armor,
            st.fee_weapon,
            st.fee_wing,
            st.fee_costume,
            st.kim,
        ]
        .iter()
        .any(|&f| f > FEE_MAX)
        {
            out.push(format!("{at}: phí, Kim tối đa {FEE_MAX}"));
        }
    }
    for w in s.steps.windows(2) {
        if w[1].cap > w[0].cap {
            out.push(format!(
                "smith: trần % không được tăng theo cấp + (một dòng {}% sau dòng {}%)",
                w[1].cap, w[0].cap
            ));
            break;
        }
    }
    for (what, (num, den)) in [
        ("typed_weapon", s.typed_weapon),
        ("typed_armor", s.typed_armor),
        ("careful", s.careful),
    ] {
        if num == 0 || den == 0 || num > 1000 || den > 1000 {
            out.push(format!("smith: {what} cần tử, mẫu từ 1 tới 1000"));
        }
    }
    if s.careful.0 < s.careful.1 {
        out.push("smith: careful phải tăng tỉ lệ (tử ≥ mẫu)".into());
    }
    if !(1..=UPGRADE_SLOTS).contains(&s.upgrade_stones) {
        out.push(format!(
            "smith: upgrade_stones cần 1–{UPGRADE_SLOTS} (ô đá của client)"
        ));
    }
    if !(2..=FUSE_SLOTS).contains(&s.fuse_min) || s.fuse_min > s.fuse_max || s.fuse_max > FUSE_SLOTS
    {
        out.push(format!(
            "smith: cần 2 ≤ fuse_min ≤ fuse_max ≤ {FUSE_SLOTS} (ô đá của client)"
        ));
    }
    if s.fuse_min_rate > 99 {
        out.push("smith: fuse_min_rate cần 0–99".into());
    }
    if s.plus_cap.is_empty() {
        out.push("smith: plus_cap cần ít nhất một dòng".into());
    }
    for (what, table) in [
        ("plus_cap", &s.plus_cap),
        ("weapon_plus_cap", &s.weapon_plus_cap),
    ] {
        if table
            .windows(2)
            .any(|w| w[1].max_level <= w[0].max_level || w[1].plus < w[0].plus)
        {
            out.push(format!(
                "smith: {what} cần max_level tăng dần, plus không giảm"
            ));
        }
        if table.iter().any(|c| c.plus > PLUS_MAX) {
            out.push(format!("smith: {what} tối đa +{PLUS_MAX}"));
        }
    }
    if s.reelement.first().is_none_or(|c| c.min_level > 1)
        || s.reelement
            .windows(2)
            .any(|w| w[1].min_level <= w[0].min_level)
        || s.reelement.iter().any(|c| !(1..=999).contains(&c.stones))
    {
        out.push(
            "smith: reelement cần dòng đầu min_level ≤ 1, min_level tăng dần, stones 1–999".into(),
        );
    }
    let l = &s.linh_chau;
    let dup = |i: usize| {
        l[..i]
            .iter()
            .any(|o| o.item == l[i].item || o.element == l[i].element)
    };
    if l.iter().any(|c| ![1, 2, 4].contains(&c.element)) || (0..l.len()).any(dup) {
        out.push("smith: linh_chau cần hệ 1, 2 hay 4, mỗi món và mỗi hệ một dòng".into());
    }
    if s.ring_tiers.len() == 1
        || (1..s.ring_tiers.len()).any(|i| s.ring_tiers[..i].contains(&s.ring_tiers[i]))
    {
        out.push("smith: ring_tiers cần 0 hay từ 2 tầng, không trùng".into());
    }
    if !(1..=100).contains(&s.ring_rate) {
        out.push("smith: ring_rate cần 1–100".into());
    }
    for (what, t) in [
        ("ring", &s.split.ring),
        ("armor", &s.split.armor),
        ("weapon", &s.split.weapon),
        ("wing", &s.split.wing),
        ("costume", &s.split.costume),
    ] {
        if t.len() > PLUS_MAX as usize {
            out.push(format!("smith: split.{what} tối đa {PLUS_MAX} số"));
        }
        if t.windows(2).any(|w| w[1] < w[0]) || t.iter().any(|&v| v > NEED_MAX) {
            out.push(format!(
                "smith: split.{what} cần không giảm, mỗi số ≤ {NEED_MAX}"
            ));
        }
    }
}
