//! Ô chỉ sửa được trong `world.toml` của các mục thêm 08/12 (docs/rules/admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân):
//! mã bản đồ, NPC, quái, chỗ đứng, chữ dòng menu NPC (server so dòng người chơi chọn với chữ này), số mà client Unity cũng
//! giữ (`RemoteBattleSpec.RageFull`, `MobSkillLevel`, `ArenaSpec.DuelLevel`, `InviteSeconds`), mã và số cấp của Binh pháp,
//! mã và món của Quân nhu, số ải Tiễu phỉ, `xu_percent` của `[ground]` (mức gốc % Xu do trang Sự kiện giữ), tên hệ
//! (`[[element]] name`: client Unity tự vẽ tên hệ, server chỉ dùng trong lời Pháp sư). Bản sửa luôn lấy các ô này của `world.toml` (`Patch::apply`), nên bản đã lưu vẫn
//! áp dụng được khi world.toml đổi các ô đó; `PUT /config/{key}` gửi ô khác world.toml thì bị từ chối (`locked`).

use super::{diff, Patch};
use crate::activity::ActivityRules;
use crate::arena::ArenaRules;
use crate::clan::{CampRules, ChauDef, RaidRules, SiegeRules};
use crate::data::{BattleRules, Catalog, ElementDef};
use crate::ground::GroundRules;
use crate::luyen_nguc::LuyenNgucRules;

/// Số chấm "Hôm nay" tối đa client Unity vẽ (`ArenaRankedSpec.MaxPips`).
const CLIENT_PIPS_MAX: u16 = 5;

pub(super) fn battle(v: &BattleRules, d: &BattleRules) -> BattleRules {
    BattleRules {
        rage_full: d.rage_full,
        mob_skill_level: d.mob_skill_level,
        ..v.clone()
    }
}

pub(super) fn activity(v: &ActivityRules, d: &ActivityRules) -> ActivityRules {
    ActivityRules {
        npc: d.npc,
        label: d.label.clone(),
        ..v.clone()
    }
}

/// `activity` rồi lấy `items` theo world.toml khi bản sửa không có (lưu trước khi có Đổi vật phẩm, `missing_items`): luật đang chạy.
/// `pin` / `locked` dùng `activity` (giữ `missing_items`), nên bản lưu cũ không bị báo khác world.toml. Có `items` mà rỗng
/// là admin bỏ hết dòng, giữ nguyên.
pub(super) fn activity_applied(v: &ActivityRules, d: &ActivityRules) -> ActivityRules {
    let mut out = activity(v, d);
    if std::mem::take(&mut out.missing_items) {
        out.items = d.items.clone();
    }
    out
}

pub(super) fn arena(v: &ArenaRules, d: &ArenaRules) -> ArenaRules {
    let mut out = ArenaRules {
        map: d.map,
        enter_x: d.enter_x,
        enter_y: d.enter_y,
        enter_npc: d.enter_npc,
        enter_label: d.enter_label.clone(),
        leave_npc: d.leave_npc,
        leave_label: d.leave_label.clone(),
        leave_map: d.leave_map,
        leave_x: d.leave_x,
        leave_y: d.leave_y,
        judge_npc: d.judge_npc,
        rules_label: d.rules_label.clone(),
        reward_label: d.reward_label.clone(),
        matches_label: d.matches_label.clone(),
        duel_level: d.duel_level,
        invite_secs: d.invite_secs,
        ..v.clone()
    };
    let (k, dk) = (&mut out.ranked, &d.ranked);
    k.signup_label = dk.signup_label.clone();
    k.leave_label = dk.leave_label.clone();
    k.points_label = dk.points_label.clone();
    k.board_label = dk.board_label.clone();
    out
}

/// `arena` rồi lấy theo world.toml các khoá mới bản sửa không có (`fill_missing`): luật đang chạy. `pin` / `locked` dùng
/// `arena` (giữ `missing`), nên bản lưu cũ không bị báo khác world.toml ở các khoá nó không có.
pub(super) fn arena_applied(v: &ArenaRules, d: &ArenaRules) -> ArenaRules {
    let mut out = arena(v, d);
    fill_missing(&mut out, d);
    out
}

/// Bản sửa lưu trước khi có danh hiệu, danh vọng (08/12) không có `titles`, `fame` của mốc tuần: lấy theo world.toml thay vì
/// rỗng / 0 (không thì thẻ 726 đã bán không dùng được, thưởng tuần không có danh vọng, thẻ). Mốc thiếu `fame` lấy `fame` của
/// mốc cùng `to` (không có thì cùng vị trí) của world.toml và thêm thẻ danh hiệu của mốc đó vào món từng bậc nếu chưa có.
/// Bản lưu trước 12/12 không có `first` (ai đi trước): lấy theo world.toml; bản lưu trước 19/12 không có `prize` cũng vậy. Khoá có mà rỗng / 0 thì giữ (admin chọn).
fn fill_missing(out: &mut ArenaRules, d: &ArenaRules) {
    let missing = std::mem::take(&mut out.missing);
    if missing.titles {
        out.titles = d.titles.clone();
    }
    if missing.first {
        out.first = d.first;
    }
    if missing.prize {
        out.prize = d.prize;
    }
    let dt = &d.ranked.weekly_rewards;
    for i in missing.tier_fame {
        let Some(t) = out.ranked.weekly_rewards.get_mut(i) else {
            continue;
        };
        let Some(src) = dt.iter().find(|x| x.to == t.to).or_else(|| dt.get(i)) else {
            continue;
        };
        t.fame = src.fame;
        for (b, items) in t.items.iter_mut().enumerate() {
            let Some(from) = src.items.get(b) else {
                continue;
            };
            for r in from {
                let card = d.titles.iter().any(|c| c.item == r.item);
                if card && !items.iter().any(|x| x.item == r.item) {
                    items.push(*r);
                }
            }
        }
    }
}

/// Binh pháp, Quân nhu theo đúng danh sách của world.toml (mã, tên, hiệu ứng, số cấp; mục, món): chỉ lấy của bản sửa mô
/// tả, chữ hiệu ứng, cấp sứ quân cần, giá từng cấp, % và lượt Phỉ tướng thêm từng cấp (đủ số cấp), và giá, giới hạn tuần, cấp cần của Quân nhu.
pub(super) fn camp(v: &CampRules, d: &CampRules) -> CampRules {
    let mut out = d.clone();
    out.stay_days = v.stay_days;
    for t in &mut out.tactics {
        let Some(x) = v.tactics.iter().find(|x| x.id == t.id) else {
            continue;
        };
        t.desc = x.desc.clone();
        t.clan_level = x.clan_level;
        if x.costs.len() == t.costs.len() {
            t.costs = x.costs.clone();
        }
        if x.effects.len() == t.effects.len() {
            t.effects = x.effects.clone();
        }
        if x.bonus.len() == t.bonus.len() {
            t.bonus = x.bonus.clone();
        }
        if x.warlord_turns.len() == t.warlord_turns.len() {
            t.warlord_turns = x.warlord_turns.clone();
        }
    }
    for s in &mut out.supplies {
        if let Some(x) = v.supplies.iter().find(|x| x.row == s.row) {
            s.price = x.price;
            s.week = x.week;
            s.clan_level = x.clan_level;
        }
    }
    out
}

pub(super) fn raid(v: &RaidRules, d: &RaidRules) -> RaidRules {
    RaidRules {
        map: d.map,
        enter_x: d.enter_x,
        enter_y: d.enter_y,
        start_npc: d.start_npc,
        start_label: d.start_label.clone(),
        gate_npc: d.gate_npc,
        gate_label: d.gate_label.clone(),
        mob: d.mob,
        chief: d.chief,
        warlord: d.warlord,
        warlord_label: d.warlord_label.clone(),
        stages: if v.stages.len() == d.stages.len() {
            v.stages.clone()
        } else {
            d.stages.clone()
        },
        ..v.clone()
    }
}

/// Tranh Bá: bản đồ, NPC vào / rời và chữ dòng của chúng, chỗ về, spawn của Đại Thú Vương theo world.toml (client vẽ theo
/// các mã này); còn lại admin sửa.
pub(super) fn war(v: &crate::clan::WarRules, d: &crate::clan::WarRules) -> crate::clan::WarRules {
    crate::clan::WarRules {
        map: d.map,
        enter_npc: d.enter_npc,
        enter_label: d.enter_label.clone(),
        leave_npc: d.leave_npc,
        leave_label: d.leave_label.clone(),
        leave_map: d.leave_map,
        leave_x: d.leave_x,
        leave_y: d.leave_y,
        boss_spawn: d.boss_spawn,
        ..v.clone()
    }
}

/// Thập Nhị Ải: NPC và chữ dòng của nó theo world.toml (dòng nằm trong menu của NPC đó); còn lại admin sửa.
pub(super) fn trials(
    v: &crate::trials::TrialRules,
    d: &crate::trials::TrialRules,
) -> crate::trials::TrialRules {
    crate::trials::TrialRules {
        npc: d.npc,
        label: d.label.clone(),
        ..v.clone()
    }
}

/// 12 châu: chữ hai dòng NPC châu, quái Lính / Tướng (có `[[spawn]]` ở bản đồ châu) và mã, tên, bản đồ, NPC của từng châu
/// theo world.toml; bảng châu sửa được số (cấp, quyền lợi) của châu đã có, không thêm, bớt châu.
pub(super) fn siege(v: &SiegeRules, d: &SiegeRules) -> SiegeRules {
    let chaus = d
        .chaus
        .iter()
        .map(|c| match v.chaus.iter().find(|x| x.id == c.id) {
            Some(x) => ChauDef {
                id: c.id,
                name: c.name.clone(),
                map: c.map,
                npc: c.npc,
                ..x.clone()
            },
            None => c.clone(),
        })
        .collect();
    SiegeRules {
        enter_label: d.enter_label.clone(),
        leave_label: d.leave_label.clone(),
        soldier: d.soldier,
        general: d.general,
        chaus,
        ..v.clone()
    }
}

/// `xu_percent` chỉ là mức gốc lúc server chưa lưu cấu hình sự kiện (`server::events::Events::new`); mức đang chạy do
/// trang Sự kiện sửa (`PUT /events`, lưu ở `config_versions` khoá `events`), nên bản sửa `ground` không đổi số này.
pub(super) fn ground(v: &GroundRules, d: &GroundRules) -> GroundRules {
    GroundRules {
        xu_percent: d.xu_percent,
        ..*v
    }
}

/// Tầng (bản đồ nào cần nhẫn nào) theo world.toml: đi cùng bản đồ, nhẫn của Ghép Nhẫn.
pub(super) fn luyen_nguc(v: &LuyenNgucRules, d: &LuyenNgucRules) -> LuyenNgucRules {
    LuyenNgucRules {
        floors: d.floors.clone(),
        ..v.clone()
    }
}

/// Như [`luyen_nguc`], thêm: bản sửa không có bảng rơi riêng (lưu trước khi Luyện Ngục có bảng riêng trong world.toml,
/// hay admin xoá hết nhóm) chạy bảng của world.toml. Quái Luyện Ngục không bao giờ bốc bảng chung, nên bảng rỗng là không
/// rơi gì; muốn tắt thì đặt `band_drop_percent` 0. Không báo `locked`: gửi thiếu bảng là ý "dùng bảng mặc định".
pub(super) fn luyen_nguc_applied(v: &LuyenNgucRules, d: &LuyenNgucRules) -> LuyenNgucRules {
    let mut r = luyen_nguc(v, d);
    if r.drop_bands.is_empty() {
        r.drop_bands = d.drop_bands.clone();
    }
    r
}

/// Hệ theo thứ tự và danh sách của world.toml, tên hệ theo world.toml; số lấy của bản sửa (cùng `id`), hệ bản sửa không có
/// giữ số world.toml.
pub(super) fn elements(v: &[ElementDef], d: &[ElementDef]) -> Vec<ElementDef> {
    d.iter()
        .map(|de| match v.iter().find(|e| e.id == de.id) {
            Some(e) => ElementDef {
                name: de.name.clone(),
                ..e.clone()
            },
            None => de.clone(),
        })
        .collect()
}

/// Bản sửa `p` đã thay các ô chỉ sửa trong world.toml bằng số của `default`; mục khác giữ nguyên.
fn pin(p: &Patch, default: &Catalog) -> Option<Patch> {
    Some(match p {
        Patch::Battle(x) => Patch::Battle(Box::new(battle(x, &default.battle))),
        Patch::Activity(x) => Patch::Activity(activity(x, &default.activity)),
        Patch::Arena(x) => Patch::Arena(Box::new(arena(x, &default.arena))),
        Patch::ClanCamp(x) => Patch::ClanCamp(Box::new(camp(x, &default.clan_camp))),
        Patch::ClanRaid(x) => Patch::ClanRaid(Box::new(raid(x, &default.clan_raid))),
        Patch::ClanSiege(x) => Patch::ClanSiege(Box::new(siege(x, &default.clan_siege))),
        Patch::ClanWar(x) => Patch::ClanWar(Box::new(war(x, &default.clan_war))),
        Patch::Trials(x) => Patch::Trials(Box::new(trials(x, &default.trials))),
        Patch::Ground(x) => Patch::Ground(ground(x, &default.ground)),
        Patch::LuyenNguc(x) => Patch::LuyenNguc(luyen_nguc(x, &default.luyen_nguc)),
        // Chỉ thay tên, giữ thứ tự và các hệ bản sửa gửi (hệ lạ, thiếu hệ do `Patch::apply` báo).
        Patch::Elements(x) => Patch::Elements(
            x.iter()
                .map(|e| ElementDef {
                    name: default
                        .element(e.id)
                        .map_or_else(|| e.name.clone(), |d| d.name.clone()),
                    ..e.clone()
                })
                .collect(),
        ),
        _ => return None,
    })
}

/// Lỗi cho bản sửa gửi lên (`PUT /config/{key}`) có ô chỉ sửa được trong world.toml khác world.toml. Lúc khởi động hay
/// quay lại bản cũ không gọi hàm này: các ô đó tự lấy theo world.toml (`Patch::apply`).
pub fn locked(p: &Patch, default: &Catalog) -> Vec<String> {
    let Some(pinned) = pin(p, default) else {
        return Vec::new();
    };
    diff(&p.to_json(), &pinned.to_json())
        .into_iter()
        .map(|c| {
            let want = c
                .after
                .map_or_else(|| "không có".to_string(), |v| v.to_string());
            format!(
                "{}: {} chỉ sửa được trong world.toml (world.toml: {want})",
                p.key(),
                c.path
            )
        })
        .collect()
}

/// `character`: điểm mỗi cấp chỉ tính cho lần lên cấp sau; kỹ năng cần nội lực hơn thanh nội lực thì không dùng được.
pub(super) fn character_warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    let (r, d) = (&next.character, &default.character);
    let mut out = Vec::new();
    if (r.points_per_level, r.skill_points_per_level)
        != (d.points_per_level, d.skill_points_per_level)
    {
        out.push(
            "character: điểm tiềm năng, điểm kỹ năng mỗi cấp chỉ cộng cho lần lên cấp sau khi lưu; nhân vật đã lên cấp giữ số \
             điểm cũ (kể cả khi Tẩy điểm)"
                .to_string(),
        );
    }
    let over: Vec<String> = next
        .skills
        .iter()
        .filter(|k| k.mp.values().into_iter().max().unwrap_or(0) > r.mp_max)
        .map(|k| format!("{} {}", k.id, k.name))
        .collect();
    if !over.is_empty() {
        out.push(format!(
            "character: thanh nội lực {} nhỏ hơn nội lực cần của kỹ năng {}: cấp đó không dùng được trong trận",
            r.mp_max,
            over.join(", ")
        ));
    }
    out
}

/// `elements`: tiềm năng của nhân vật tính mỗi lần đọc = `start` của hệ + điểm đã cộng, nên đổi `start` là đổi cả nhân vật đã
/// tạo (không chỉ nhân vật mới).
pub(super) fn element_warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    next.elements
        .iter()
        .filter(|e| default.element(e.id).is_some_and(|d| d.start != e.start))
        .map(|e| {
            format!(
                "elements: start của hệ {} {} đổi thành {:?}: tiềm năng gốc của mọi nhân vật hệ này (cả nhân vật đã tạo) \
                 đổi theo ngay, vì tiềm năng = start + điểm đã cộng",
                e.id, e.name, e.start
            )
        })
        .collect()
}

/// `arena`: lời Luật, Thưởng là chữ viết tay (không tự theo số); client chỉ vẽ tối đa 5 chấm "Hôm nay".
pub(super) fn arena_warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    let (r, d) = (&next.arena, &default.arena);
    let (k, dk) = (&r.ranked, &d.ranked);
    let mut out = Vec::new();
    let numbers = (
        &k.days,
        &k.start,
        k.minutes,
        k.daily_matches,
        k.week_matches,
        k.week_opponents,
        &k.daily_rewards,
        &k.weekly_rewards,
        r.cooldown_secs,
    ) != (
        &dk.days,
        &dk.start,
        dk.minutes,
        dk.daily_matches,
        dk.week_matches,
        dk.week_opponents,
        &dk.daily_rewards,
        &dk.weekly_rewards,
        d.cooldown_secs,
    );
    if numbers && r.rules_text == d.rules_text && r.reward_text == d.reward_text {
        out.push(
            "arena: lịch, số trận hay phần thưởng đã đổi mà lời Luật, Thưởng của Lôi Đài Quan vẫn như world.toml: người \
             chơi đọc số cũ"
                .to_string(),
        );
    }
    if k.daily_matches > CLIENT_PIPS_MAX {
        out.push(format!(
            "arena.ranked: daily_matches {} lớn hơn {CLIENT_PIPS_MAX}: client chỉ vẽ {CLIENT_PIPS_MAX} chấm \"Hôm nay\"",
            k.daily_matches
        ));
    }
    out
}

/// `ground`: hạn và thời gian giữ tính lại cho cả đồ **đang nằm trên đất** (từ lúc rơi); hạ số đống tối đa thì lần rơi sau
/// bỏ ngay các đống cũ nhất quá số mới.
pub(super) fn ground_warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    let (g, d) = (&next.ground, &default.ground);
    let mut out = Vec::new();
    if g.expire_secs < d.expire_secs {
        out.push(format!(
            "ground: expire_secs {} nhỏ hơn world.toml ({}): đồ đang nằm trên đất quá {} giây kể từ lúc rơi mất ngay sau khi lưu",
            g.expire_secs, d.expire_secs, g.expire_secs
        ));
    }
    if g.protect_secs != d.protect_secs {
        out.push(format!(
            "ground: protect_secs {} (world.toml {}): server theo số mới ngay, cả đống đang nằm trên đất; client nhận số giây \
             giữ của mỗi đống lúc thấy nó nên đống đang hiện có thể tự nhặt theo số cũ (nhặt sớm thì server báo chưa nhặt được)",
            g.protect_secs, d.protect_secs
        ));
    }
    if g.max_per_map < d.max_per_map {
        out.push(format!(
            "ground: max_per_map {} nhỏ hơn world.toml ({}): lần rơi sau ở bản đồ đang có nhiều đống hơn bỏ ngay các đống cũ nhất",
            g.max_per_map, d.max_per_map
        ));
    }
    out
}
