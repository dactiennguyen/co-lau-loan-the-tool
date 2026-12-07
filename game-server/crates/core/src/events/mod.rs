//! Sự kiện trong game: nghiệp vụ làm ra việc (trận, túi, nhặt đồ, Pháp sư, bản đồ…) báo một [`GameEvent`] qua [`apply`],
//! không gọi thẳng các nghiệp vụ theo dõi việc đó (nhiệm vụ, nhiệm vụ ngày, điểm năng động). Thứ tự gọi chỉ nằm ở
//! `apply`. Luật: docs/rules/code.md#sự-kiện

use crate::action::Outcome;
use crate::common::Date;
use crate::data::{Catalog, MobDef, Panel};
use crate::model::Player;
use crate::{activity, daily, quests, welfare};

/// Một việc vừa xảy ra với nhân vật. Mang đủ dữ liệu cho mọi bên theo dõi; giờ (`now`, `today`) nằm trong sự kiện cần nó.
#[derive(Debug, Clone, Copy)]
pub enum GameEvent<'a> {
    /// Thắng trận. `dealt`: sát thương đã gây. `rewarded`: trận còn cho thưởng (không cao hơn quái quá `reward_max_gap`
    /// cấp; boss thế giới, boss bản đồ người khác hạ: `false`). `now`: ms Unix.
    BattleWon {
        mob: &'a MobDef,
        dealt: u64,
        rewarded: bool,
        now: u64,
    },
    /// Thua, bỏ chạy, đầu hàng hay bỏ dở trận.
    BattleLost { mob_id: u32, dealt: u64 },
    /// Dùng một bình trong trận.
    ItemUsed,
    /// Nhặt Xu khóa trên đất.
    XuKhoaPicked { amount: u64 },
    /// Nâng cấp trang bị thành công ở Pháp sư.
    Upgraded,
    /// Nhận thưởng nhiệm vụ ngày.
    DailyRewarded { today: Date },
    /// Vào trận boss thế giới (Bạch Hổ) ở cấp `level`.
    BossJoined { today: Date, level: u16 },
    /// Cộng điểm tiềm năng.
    PointsAdded,
    /// Học kỹ năng.
    SkillLearned,
    /// Client báo đã mở bảng `panel`.
    PanelOpened { panel: Panel },
    /// Tới bản đồ `map` ở `(x, y)` (qua cổng, Bản đồ thế giới). Bên nhiệm vụ ghi chỗ đứng rồi xét nhiệm vụ.
    MapEntered { map: u16, x: u16, y: u16 },
}

/// Gọi các bên theo dõi `event`, theo thứ tự ở đây. Lời, tin nhiệm vụ ngày… ghi vào `out` theo đúng thứ tự gọi.
pub fn apply(cat: &Catalog, p: &mut Player, event: &GameEvent, out: &mut Outcome) {
    use GameEvent::*;
    match *event {
        // Nhiệm vụ → nhiệm vụ ngày → điểm năng động (ngày theo phúc lợi: `welfare::day_of`).
        BattleWon {
            mob,
            dealt,
            rewarded,
            now,
        } => {
            quests::battle_over(cat, p, mob.id, dealt, true, out);
            daily::battle_won(cat, p, mob, rewarded, out);
            let today = welfare::day_of(now);
            out.activity +=
                activity::battle_won(&cat.activity, &mut p.welfare.activity, today, rewarded);
        }
        BattleLost { mob_id, dealt } => quests::battle_over(cat, p, mob_id, dealt, false, out),
        ItemUsed => daily::used_item(cat, p, out),
        XuKhoaPicked { amount } => daily::picked_xu_khoa(cat, p, amount, out),
        Upgraded => daily::upgraded(cat, p, out),
        DailyRewarded { today } => {
            out.activity += activity::quest_rewarded(&cat.activity, &mut p.welfare.activity, today);
        }
        BossJoined { today, level } => {
            out.activity +=
                activity::boss_joined(&cat.activity, &mut p.welfare.activity, today, level);
        }
        PointsAdded => quests::added_points(cat, p, out),
        SkillLearned => quests::learned_skill(cat, p, out),
        PanelOpened { panel } => quests::opened(cat, p, panel, out),
        MapEntered { map, x, y } => quests::entered_map(cat, p, map, x, y, out),
    }
}
